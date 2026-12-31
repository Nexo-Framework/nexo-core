/**
 * Scrivere e scegliere da un elenco col pad: tastiera a schermo per i campi di testo, elenco per i menu a tendina.
 * La tastiera a schermo di GTA su PC accetta solo tasti veri, quindi se ne disegna una. Le frecce le muove lib/pad.ts.
 */
import { tr } from './i18n';

type TextField = HTMLInputElement | HTMLTextAreaElement;
type Field = TextField | HTMLSelectElement;

interface Overlay {
  el: HTMLElement;
  field: Field;
  /** null = elenco */
  text: string | null;
  fresh: boolean;
  shift: boolean;
  draw: () => void;
}

const LETTERS = ['1234567890', 'qwertyuiop', "asdfghjkl'", 'zxcvbnm,.-', 'àèéìòù@/_:'];
const NOT_TEXT = ['range', 'checkbox', 'radio', 'button'];
let overlay: Overlay | null = null;
let onClose: (field: Field) => void = () => {};

export const padOverlay = (): HTMLElement | null => overlay?.el ?? null;
export const isTextField = (el: Element | null): el is TextField =>
  (el instanceof HTMLInputElement && !NOT_TEXT.includes(el.type)) || el instanceof HTMLTextAreaElement;
const isNumber = (el: Field) => el instanceof HTMLInputElement && (el.type === 'number' || el.inputMode === 'numeric');

/** React ascolta "input": il valore va scritto con il setter originale, altrimenti non si accorge del cambio. */
export function writeValue(el: Field, value: string): void {
  const proto = el instanceof HTMLSelectElement ? HTMLSelectElement.prototype : el instanceof HTMLTextAreaElement ? HTMLTextAreaElement.prototype : HTMLInputElement.prototype;
  Object.getOwnPropertyDescriptor(proto, 'value')!.set!.call(el, value);
  el.dispatchEvent(new Event('input', { bubbles: true }));
  el.dispatchEvent(new Event('change', { bubbles: true }));
}

/** Chi muove il riquadro lo riporta sul campo quando la finestra si chiude. */
export function onPadOverlayClose(handler: (field: Field) => void): void {
  onClose = handler;
}

export function closePadOverlay(): void {
  if (!overlay) return;
  const { el, field } = overlay;
  overlay = null;
  el.remove();
  onClose(field);
}

function button(text: string, run: () => void, className = ''): HTMLButtonElement {
  const b = document.createElement('button');
  b.type = 'button';
  b.textContent = text;
  b.className = className;
  b.onclick = run;
  return b;
}

function openBox(field: Field, text: string | null): HTMLElement {
  closePadOverlay();
  const el = document.createElement('div');
  el.className = 'pad-overlay';
  const box = document.createElement('div');
  box.className = 'pad-overlay__box';
  const title = document.createElement('div');
  title.className = 'pad-overlay__title';
  title.textContent = field.getAttribute('aria-label') || field.closest('label')?.querySelector('span')?.textContent || field.getAttribute('placeholder') || (text === null ? tr('Scegli') : tr('Scrivi'));
  box.append(title);
  el.append(box);
  document.body.append(el);
  overlay = { el, field, text, fresh: isNumber(field), shift: false, draw: () => {} };
  return box;
}

function type(char: string): void {
  if (!overlay || overlay.text === null || overlay.field instanceof HTMLSelectElement) return;
  if (overlay.fresh) overlay.text = ''; // la prima cifra sostituisce il numero vecchio
  overlay.fresh = false;
  const max = overlay.field.maxLength > 0 ? overlay.field.maxLength : 120;
  if (overlay.text.length < max) overlay.text += char;
  overlay.draw();
}
function erase(): void {
  if (!overlay || overlay.text === null) return;
  overlay.fresh = false;
  overlay.text = overlay.text.slice(0, -1);
  overlay.draw();
}
function confirm(): void {
  if (!overlay || overlay.text === null) return;
  const { field, text } = overlay;
  closePadOverlay();
  writeValue(field, text);
}

export function openPadKeyboard(field: TextField): void {
  const box = openBox(field, field.value);
  const preview = document.createElement('div');
  preview.className = 'pad-overlay__text';
  const keys = document.createElement('div');
  keys.className = 'pad-overlay__keys';
  box.append(preview, keys);
  const number = isNumber(field);
  const row = (...items: HTMLElement[]) => {
    const r = document.createElement('div');
    r.className = 'pad-overlay__row';
    r.append(...items);
    return r;
  };
  const build = () => {
    const cap = (c: string) => (overlay?.shift ? c.toUpperCase() : c);
    const rows = (number ? ['123', '456', '789', '0'] : LETTERS).map((line) => row(...[...line].map((c) => button(cap(c), () => type(cap(c))))));
    const tools = [button('⌫', erase), button('OK', confirm, 'is-ok')];
    if (!number) tools.unshift(button(tr('Maiuscole'), () => shift(build), overlay?.shift ? 'is-on' : ''), button(tr('Spazio'), () => type(' ')));
    keys.replaceChildren(...rows, row(...tools));
  };
  overlay!.draw = () => {
    preview.textContent = overlay?.text ?? '';
  };
  rebuild = build;
  build();
  overlay!.draw();
}
let rebuild = () => {};
function shift(build: () => void): void {
  if (!overlay) return;
  overlay.shift = !overlay.shift;
  build();
}

export function openPadList(select: HTMLSelectElement): void {
  const box = openBox(select, null);
  const list = document.createElement('div');
  list.className = 'pad-overlay__list';
  for (const o of select.options) {
    const b = button(o.textContent ?? o.value, () => {
      closePadOverlay();
      writeValue(select, o.value);
    }, o.selected ? 'is-on' : '');
    b.disabled = o.disabled;
    if (o.selected) b.setAttribute('data-pad-first', '');
    list.append(b);
  }
  box.append(list);
}

/** true = pulsante già usato dalla finestra. */
export function pressPadOverlay(key: string): boolean {
  if (!overlay) return false;
  if (key === 'b') {
    closePadOverlay();
    return true;
  }
  if (overlay.text === null) return !['up', 'down', 'left', 'right', 'a', 'scrollup', 'scrolldown'].includes(key);
  const number = isNumber(overlay.field);
  switch (key) {
    case 'x':
      erase();
      return true;
    case 'y':
      if (!number) type(' ');
      return true;
    case 'start':
      confirm();
      return true;
    case 'lb':
    case 'rb':
      if (!number) shift(rebuild);
      return true;
    default:
      return false;
  }
}

// Tastiera vera con la finestra aperta: ESC annulla, INVIO conferma, le lettere si scrivono.
window.addEventListener(
  'keydown',
  (e) => {
    if (!overlay || !e.isTrusted) return;
    e.stopPropagation();
    if (e.key === 'Escape') closePadOverlay();
    else if (overlay.text === null) return;
    else if (e.key === 'Enter') confirm();
    else if (e.key === 'Backspace') erase();
    else if (e.key.length === 1 && !e.ctrlKey && (!isNumber(overlay.field) || /\d/.test(e.key))) type(e.key);
    else return;
    e.preventDefault();
  },
  true,
);
