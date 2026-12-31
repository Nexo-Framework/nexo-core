import { create } from 'zustand';
import { tr } from '../lib/i18n';
import { toMod } from '../lib/nui';
import { useUi } from './ui';

/** Spostamento dal posto di fabbrica in millesimi dello schermo, grandezza in percento, rotazione in gradi. */
export interface HudPlace { x: number; y: number; s: number; r: number; off?: boolean }
export const FACTORY: HudPlace = { x: 0, y: 0, s: 100, r: 0 };
export const SIZE = [40, 250] as const;
const KEY = 'nexo-hud', ALL = '*';
type Layouts = Record<string, Record<string, HudPlace>>;

const clamp = (v: unknown, lo: number, hi: number, or: number) => (typeof v === 'number' && Number.isFinite(v) ? Math.round(Math.min(hi, Math.max(lo, v))) : or);
export const clean = (p: Partial<HudPlace>): HudPlace => ({ x: clamp(p.x, -1000, 1000, 0), y: clamp(p.y, -1000, 1000, 0), s: clamp(p.s, SIZE[0], SIZE[1], 100), r: clamp(p.r, -180, 180, 0), ...(p.off === true && { off: true }) });

function saved(): Layouts {
  const out: Layouts = {};
  try {
    for (const [mode, items] of Object.entries((JSON.parse(localStorage.getItem(KEY) ?? '{}') ?? {}) as Layouts)) {
      out[mode] = Object.fromEntries(Object.entries(items ?? {}).map(([id, p]) => [id, clean(p ?? {})]));
    }
  } catch { /* dati storti: si riparte dal posto di fabbrica */ }
  return out;
}

/** all = le modifiche valgono in tutte le modalità; pick = pezzo scelto nella schermata F7. */
export const useHudLayout = create<{ layouts: Layouts; edit: boolean; pick: string; all: boolean }>(() => ({ layouts: saved(), edit: false, pick: '', all: false }));

const same = (a: HudPlace, b: HudPlace) => a.x === b.x && a.y === b.y && a.s === b.s && a.r === b.r && !a.off === !b.off;
/** Prima la scelta fatta per questa modalità, poi quella per tutte. */
export const placeIn = (l: Layouts, mode: string, id: string): HudPlace => l[mode]?.[id] ?? l[ALL]?.[id] ?? FACTORY;

function write(layouts: Layouts): void {
  useHudLayout.setState({ layouts });
  try { localStorage.setItem(KEY, JSON.stringify(layouts)); } catch { /* solo per questa sessione */ }
}

export function setHud(mode: string, id: string, change: Partial<HudPlace>): void {
  const { all } = useHudLayout.getState(), layouts = { ...useHudLayout.getState().layouts };
  const next = clean({ ...placeIn(layouts, mode, id), ...change });
  const own = { ...layouts[mode] }, common = { ...layouts[ALL] };
  delete own[id];
  if (all) {
    if (same(next, FACTORY)) delete common[id]; else common[id] = next;
    for (const [m, items] of Object.entries(layouts)) if (m !== ALL && items[id]) { layouts[m] = { ...items }; delete layouts[m][id]; } // vale davvero ovunque
  }
  else if (!same(next, common[id] ?? FACTORY)) own[id] = next;
  write({ ...layouts, [mode]: own, [ALL]: common });
}
/** Tutti i pezzi al posto di fabbrica: solo in questa modalità, oppure ovunque. */
export function resetHud(mode: string, ids: string[]): void {
  if (useHudLayout.getState().all) write({});
  else ids.forEach((id) => setHud(mode, id, { ...FACTORY, off: false }));
}

export const spotTransform = (p: HudPlace): string => (p.x || p.y || p.r || p.s !== 100 ? `translate(${p.x / 10}vw, ${p.y / 10}vh) rotate(${p.r}deg) scale(${p.s / 100})` : '');

// ------------------------------------------------------------------ pezzi disegnati da altre risorse
export const OUTSIDE = ['minimappa', 'quadrante', 'cruscotto'];
export interface MapInfo { left: number; bottom: number; max: number; part: number; modes: string[] }
export const useMapInfo = create<{ info: MapInfo | null }>(() => ({ info: null }));

let sent = '', timer = 0;
/** Testo "pezzo:x,y,grandezza,rotazione,nascosto;..." per nexo_minimappa, ench_drift ed ench_mirage. */
export function sendOutside(force = false): void {
  if (force) sent = '';
  if (timer) return;
  timer = window.setTimeout(() => {
    timer = 0;
    const { layouts, edit } = useHudLayout.getState(), mode = useUi.getState().stats.mode;
    const text = OUTSIDE.map((id) => { const p = placeIn(layouts, mode, id); return `${id}:${p.x},${p.y},${p.s},${p.r},${p.off ? (edit ? 2 : 1) : 0}`; }).join(';');
    if (text === sent) return;
    sent = text;
    void toMod('hud', 'posti', text);
  }, 33);
}
export function startHudLayout(): void {
  useHudLayout.subscribe(() => sendOutside());
  useUi.subscribe((s, old) => { if (s.stats.mode !== old.stats.mode) sendOutside(); });
  sendOutside(true);
  void toMod('hud', 'ciao'); // la minimappa risponde con la sua misura
}

// ------------------------------------------------------------------ elenco dei pezzi
export interface HudItem { id: string; name: string; /** compare solo per un attimo: si vede nell'editor quando lo scegli */ brief?: boolean }
const LIFE = ['lobby', 'drift', 'rpfull', 'rpsemi'], DIAL = ['drift', 'ipower'], BIKE = ['moto', 'motocross', 'lobby', 'rpfull', 'rpsemi'], NO_GUN = ['drift', 'ipower', 'moto', 'motocross', 'sport']; // senza uccisioni;
const MODE_PANEL: Record<string, string> = { aimlab: tr('Esercizio'), ipower: tr('Sfida'), rush: tr('Bottino e cassaforte'), extraction: tr('Zaino'), battleroyale: tr('Cerchio e giocatori'), sport: tr('Comandi') };
const CENTER = ['aimlab', 'ipower', 'extraction', 'battleroyale'];

/** Tutto quello che può comparire in una modalità, nell'ordine dell'elenco. */
export function hudItems(mode: string, more: { fps: boolean; map: boolean }): HudItem[] {
  const list: (HudItem | false)[] = [
    { id: 'cuore', name: tr('Cuore') },
    { id: 'scudo', name: tr('Scudo') },
    LIFE.includes(mode) && { id: 'cibo', name: tr('Fame') },
    LIFE.includes(mode) && { id: 'acqua', name: tr('Sete') },
    { id: 'livello', name: tr('Livello') },
    { id: 'modalita', name: tr('Icona della modalità') },
    { id: 'soldi', name: tr('Soldi') },
    more.map && { id: 'minimappa', name: tr('Minimappa') },
    (mode === 'sport' || !NO_GUN.includes(mode)) && { id: 'munizioni', name: tr('Munizioni') },
    DIAL.includes(mode) ? { id: 'quadrante', name: tr('Tachimetro') } : !['aimlab', 'sport'].includes(mode) && { id: 'tachimetro', name: tr('Tachimetro') },
    BIKE.includes(mode) && { id: 'cruscotto', name: tr('Cruscotto moto') },
    mode === 'ipower' && { id: 'energia', name: tr('Energia') },
    mode in MODE_PANEL && { id: 'modo', name: MODE_PANEL[mode] },
    mode === 'extraction' && { id: 'corpo', name: tr('Condizione fisica') },
    mode === 'sport' && { id: 'tabellone', name: tr('Tabellone') },
    mode === 'sport' && { id: 'nota', name: tr('Messaggio della partita'), brief: true },
    mode === 'sport' && { id: 'tiro', name: tr('Potenza tiro') },
    mode === 'sport' && { id: 'campo', name: tr('Campo dall\'alto') },
    mode === 'sport' && { id: 'scatto', name: tr('Scatto') },
    !['lobby', 'aimlab', 'ipower'].includes(mode) && { id: 'partita', name: mode.startsWith('rp') ? tr('Lavoro in corso') : tr('Classifica e partita') },
    { id: 'avvisi', name: tr('Notifiche') },
    !NO_GUN.includes(mode) && mode !== 'aimlab' && { id: 'uccisioni', name: tr('Uccisioni') },
    { id: 'chat', name: 'Chat' },
    mode === 'lobby' && { id: 'aiuto', name: tr('Tasti in basso') },
    more.fps && { id: 'fps', name: 'FPS' },
    CENTER.includes(mode) && { id: 'centro', name: tr('Messaggi al centro'), brief: true },
    { id: 'annuncio', name: tr('Annunci'), brief: true },
    { id: 'titoli', name: tr('Vittoria, livello e ingresso'), brief: true },
    !NO_GUN.includes(mode) && { id: 'morte', name: tr('Eliminato'), brief: true },
    mode === 'lobby' && { id: 'benvenuto', name: tr('Scheda di benvenuto'), brief: true },
    { id: 'radio', name: tr('Radio in auto'), brief: true },
    { id: 'volo', name: tr('Tasti del noclip'), brief: true },
  ];
  return list.filter((i): i is HudItem => !!i);
}
/** Pezzi che nell'editor compaiono solo se scelti dall'elenco: coprirebbero gli altri. */
export const BRIEF = new Set(['nota', 'centro', 'annuncio', 'titoli', 'morte', 'benvenuto', 'radio', 'volo']);
