import { closeMenu, useUi } from '../store/ui';
import { setPadActive, usePad } from '../store/pad';
import { closePadOverlay, isTextField, onPadOverlayClose, openPadKeyboard, openPadList, padOverlay, pressPadOverlay, writeValue } from './padInput';
import { uiSound } from './uiSounds';
import './pad.css';

/**
 * Pannelli col pad. I pulsanti arrivano dal client C# (NuiClient.Pad.cs) come parole: qui si sposta il riquadro sull'elemento
 * più vicino nella direzione scelta, senza che i pannelli debbano saperlo. Attributi facoltativi nel markup:
 *   data-pad-root     contenitore del menu aperto (App.tsx)
 *   data-pad-tabs     schede: LB / RB (vale anche role="tablist")
 *   data-pad-first    dove parte il riquadro   data-pad-back     pulsante premuto da B al posto di chiudere
 *   data-pad-subtabs  categorie dentro una scheda: LT / RT
 *   data-pad-list     qui dentro le frecce passano oltre i menu a tendina: A apre l'elenco
 * A su un campo di testo apre la tastiera a schermo (padInput.ts).
 */
type Direction = 'up' | 'down' | 'left' | 'right';
const FOCUSABLE = 'button:not(:disabled), input:not(:disabled), select:not(:disabled), textarea:not(:disabled), a[href]';
const TABS = '[data-pad-tabs], [role="tablist"]';
const SUBTABS = '[data-pad-subtabs]';
/** Da qui si esce solo scegliendo, come con ESC. */
const NO_EXIT = ['characters', 'creator', 'skin'];
const SCROLL_STEP = 60;
const MAX_SIDE = 120;

/** Schermata che usa i pulsanti a modo suo (mappa del telefono). true = pulsante gestito; B e Start restano sempre comuni. */
export interface PadScreen {
  press: (key: string) => boolean;
  stick: (x: number, y: number, zoom: number) => void;
}
let screen: PadScreen | null = null;
/** Restituisce la funzione per lasciare il controllo. */
export function takePad(owner: PadScreen): () => void {
  screen = owner;
  return () => {
    if (screen === owner) screen = null;
  };
}
/** Levetta sinistra e zoom (RT meno LT), da -1 a 1. */
export const padStick = (x: number, y: number, zoom: number): void => screen?.stick(x, y, zoom);

let current: HTMLElement | null = null;
let lastRect: DOMRect | null = null;
let cursor: HTMLElement | null = null;
let frame = 0;

const root = () => padOverlay() ?? document.querySelector<HTMLElement>('[data-pad-root]');

function targets(): HTMLElement[] {
  return [...(root()?.querySelectorAll<HTMLElement>(FOCUSABLE) ?? [])].filter((el) => {
    const r = el.getBoundingClientRect();
    return r.width > 1 && r.height > 1 && el.tabIndex !== -1 && getComputedStyle(el).visibility !== 'hidden';
  });
}

function setCurrent(el: HTMLElement | null, scroll = true): void {
  current = el;
  if (!el) return;
  el.focus({ preventScroll: true });
  if (scroll) el.scrollIntoView({ block: 'nearest', inline: 'nearest' });
  lastRect = el.getBoundingClientRect();
}

function firstTarget(): HTMLElement | null {
  const scope = root();
  if (!scope) return null;
  const all = targets();
  const marked = all.find((el) => el.hasAttribute('data-pad-first'));
  if (marked) return marked;
  const tabs = [...scope.querySelectorAll(`${TABS}, ${SUBTABS}`)].pop();
  const afterTabs = tabs && all.find((el) => !tabs.contains(el) && tabs.compareDocumentPosition(el) & Node.DOCUMENT_POSITION_FOLLOWING);
  // Categoria senza niente da scegliere (elenco dei tasti): il riquadro resta sulla categoria.
  const category = all.find((el) => el.matches(`${SUBTABS} [aria-current="true"]`));
  return afterTabs || category || all.find((el) => !/^(chiudi|close|✕)/i.test(el.getAttribute('aria-label') ?? el.textContent?.trim() ?? '')) || all[0] || null;
}

const center = (r: DOMRect) => ({ x: r.left + r.width / 2, y: r.top + r.height / 2 });
/** Distanza tra due intervalli, 0 se si sovrappongono. */
const gap = (a1: number, a2: number, b1: number, b2: number) => Math.max(0, b1 - a2, a1 - b2);

function nearest(from: DOMRect): HTMLElement | null {
  const c = center(from);
  let best: HTMLElement | null = null;
  let bestScore = Infinity;
  for (const el of targets()) {
    const p = center(el.getBoundingClientRect());
    const d = Math.hypot(p.x - c.x, p.y - c.y);
    if (d < bestScore) [best, bestScore] = [el, d];
  }
  return best;
}

/** Fuori dalla parte visibile di un elenco che scorre: ci si arriva solo da dentro quell'elenco. */
function clipped(el: HTMLElement, home: HTMLElement | null): boolean {
  const r = el.getBoundingClientRect();
  for (let p = el.parentElement; p && p !== home; p = p.parentElement) {
    if (!canScroll(p)) continue;
    const b = p.getBoundingClientRect();
    if (r.bottom <= b.top || r.top >= b.bottom) return true;
  }
  return false;
}

/** In su e in giù prima si finisce l'elenco, poi si esce verso il resto del pannello. */
function step(from: DOMRect, dir: Direction): HTMLElement | null {
  const home = scrollParent(current);
  const all = targets().filter((el) => el !== current && !clipped(el, home));
  const inside = home && (dir === 'up' || dir === 'down') ? all.filter((el) => home.contains(el)) : [];
  const near = neighbour(inside, from, dir) ?? neighbour(all, from, dir);
  if (near || dir === 'left' || dir === 'right' || scroller(current)) return near;
  return neighbour(all, from, dir, Infinity); // niente da scorrere: vale anche una riga spostata di lato
}

function neighbour(list: HTMLElement[], from: DOMRect, dir: Direction, maxSide = MAX_SIDE): HTMLElement | null {
  const c = center(from);
  const vertical = dir === 'up' || dir === 'down';
  const sign = dir === 'down' || dir === 'right' ? 1 : -1;
  let best: HTMLElement | null = null;
  let bestScore = Infinity;
  for (const el of list) {
    const r = el.getBoundingClientRect();
    const p = center(r);
    const ahead = sign * (vertical ? p.y - c.y : p.x - c.x);
    // Deve stare davvero in quella direzione, non solo avere il centro un po' spostato.
    const edge = vertical ? (sign > 0 ? r.top - from.bottom : from.top - r.bottom) : sign > 0 ? r.left - from.right : from.left - r.right;
    if (ahead <= 1 || edge < -Math.min(from.height, r.height, 14)) continue;
    const side = vertical ? gap(from.left, from.right, r.left, r.right) : gap(from.top, from.bottom, r.top, r.bottom);
    if (side > maxSide) continue; // un'altra colonna: ci si va di lato, non scendendo
    const drift = vertical ? Math.min(Math.abs(p.x - c.x), Math.abs(r.left - from.left)) : Math.min(Math.abs(p.y - c.y), Math.abs(r.top - from.top));
    const score = Math.max(0, edge) + side * 3 + drift * 0.15;
    if (score < bestScore) [best, bestScore] = [el, score];
  }
  return best;
}

const canScroll = (e: HTMLElement) => e.scrollHeight > e.clientHeight + 4 && /(auto|scroll)/.test(getComputedStyle(e).overflowY);

function scrollParent(el: HTMLElement | null): HTMLElement | null {
  for (let e = el; e; e = e.parentElement) if (canScroll(e)) return e;
  return null;
}

function scroller(el: HTMLElement | null): HTMLElement | null {
  return scrollParent(el) ?? [...(root()?.querySelectorAll<HTMLElement>('*') ?? [])].find(canScroll) ?? null;
}

function adjust(el: HTMLElement | null, dir: Direction): boolean {
  if (dir !== 'left' && dir !== 'right') return false;
  const sign = dir === 'right' ? 1 : -1;
  if (el instanceof HTMLInputElement && el.type === 'range') {
    const min = Number(el.min || 0);
    const max = Number(el.max || 100);
    const step = Number(el.step) || 1;
    const jump = Math.max(step, Math.round((max - min) / 20 / step) * step);
    writeValue(el, String(Math.min(max, Math.max(min, Number(el.value) + sign * jump))));
    return true;
  }
  if (el instanceof HTMLSelectElement && !el.closest('[data-pad-list]')) {
    const next = el.options[el.selectedIndex + sign];
    if (next) writeValue(el, next.value);
    return true;
  }
  return false;
}

function switchTab(sign: number, bar = TABS): void {
  const tabs = [...(root()?.querySelector(bar)?.querySelectorAll<HTMLElement>('button:not(:disabled)') ?? [])];
  if (tabs.length === 0) return;
  const on = tabs.findIndex((t) => t.matches('.is-on, [aria-selected="true"], [aria-current="true"]'));
  tabs[(Math.max(0, on) + sign + tabs.length) % tabs.length].click();
  // Il contenuto cambia: il riquadro riparte dalla prima voce della scheda nuova.
  current = null;
  lastRect = null;
}

function leave(): void {
  if (!NO_EXIT.includes(useUi.getState().menu ?? '')) closeMenu();
}

export function padPress(key: string): void {
  setPadActive(true);
  if (!root()) {
    if (key === 'b' || key === 'start') leave(); // la chat: non ha un pannello da percorrere
    return;
  }
  if (padOverlay()) {
    if (pressPadOverlay(key)) return;
    if (!current || !padOverlay()?.contains(current)) restart();
  } else if (key !== 'b' && key !== 'start' && screen?.press(key)) return;
  if (!current?.isConnected) recover();
  switch (key) {
    case 'up':
    case 'down':
    case 'left':
    case 'right': {
      if (adjust(current, key)) return;
      const next = lastRect && step(current?.getBoundingClientRect() ?? lastRect, key);
      if (next) {
        setCurrent(next);
        uiSound.hover();
      } else if (key === 'up' || key === 'down') {
        scroller(current)?.scrollBy({ top: key === 'down' ? SCROLL_STEP : -SCROLL_STEP });
      }
      return;
    }
    case 'a':
      if (isTextField(current)) {
        if (!current.readOnly) openPadKeyboard(current);
      } else if (current instanceof HTMLSelectElement) openPadList(current);
      else current?.click();
      return;
    case 'b': {
      const back = root()?.querySelector<HTMLElement>('[data-pad-back]:not(:disabled)');
      if (back) back.click();
      else leave();
      return;
    }
    case 'start':
      leave();
      return;
    case 'lb':
    case 'rb':
      switchTab(key === 'rb' ? 1 : -1);
      return;
    case 'lt':
    case 'rt':
      switchTab(key === 'rt' ? 1 : -1, SUBTABS);
      return;
    case 'scrollup':
    case 'scrolldown':
      scroller(current)?.scrollBy({ top: key === 'scrolldown' ? SCROLL_STEP : -SCROLL_STEP });
  }
}

/** Dalla prima voce: la zona è cambiata (tastiera a schermo, elenco). */
function restart(): void {
  lastRect = null;
  recover();
}

function recover(): void {
  setCurrent(lastRect ? nearest(lastRect) : firstTarget());
}

/** Riquadro disegnato sopra: il contorno del browser verrebbe tagliato dagli angoli smussati (clip-path). */
function draw(): void {
  frame = requestAnimationFrame(draw);
  if (padOverlay() && !padOverlay()?.contains(current)) restart();
  else if (!current?.isConnected || !root()?.contains(current)) recover();
  if (!cursor) {
    cursor = document.createElement('div');
    cursor.className = 'pad-cursor';
    cursor.setAttribute('aria-hidden', 'true');
    document.body.append(cursor);
  }
  if (!current || (screen && !padOverlay())) {
    cursor.style.opacity = '0';
    return;
  }
  const r = current.getBoundingClientRect();
  if (r.width > 1) lastRect = r;
  cursor.style.opacity = '1';
  cursor.style.transform = `translate(${r.left - 5}px, ${r.top - 5}px)`;
  cursor.style.width = `${r.width + 10}px`;
  cursor.style.height = `${r.height + 10}px`;
}

function refresh(): void {
  const wanted = usePad.getState().active && useUi.getState().menu !== null;
  if (wanted && !frame) frame = requestAnimationFrame(draw);
  if (wanted || !frame) return;
  cancelAnimationFrame(frame);
  frame = 0;
  cursor?.remove();
  cursor = null;
}

export function startPad(): void {
  usePad.subscribe(refresh);
  onPadOverlayClose((field) => setCurrent(field.isConnected ? field : null));
  useUi.subscribe((s, prev) => {
    if (s.menu === prev.menu) return;
    closePadOverlay();
    current = null;
    lastRect = null;
    refresh();
  });
  // Mouse o tastiera di nuovo in uso: spariscono riquadro e scritte del pad.
  // Muovendo il mouse il cursore torna comunque visibile per un attimo: chi resta senza pad non e' bloccato.
  let mouseTimer = 0;
  window.addEventListener('mousemove', (e) => {
    if (Math.abs(e.movementX) + Math.abs(e.movementY) <= 3) return;
    setPadActive(false);
    document.documentElement.classList.add('is-mouse');
    clearTimeout(mouseTimer);
    mouseTimer = window.setTimeout(() => document.documentElement.classList.remove('is-mouse'), 2000);
  });
  window.addEventListener('keydown', (e) => {
    if (e.isTrusted) setPadActive(false);
  });
}
