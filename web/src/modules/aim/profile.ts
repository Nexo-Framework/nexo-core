import { create } from 'zustand';
import { tr } from '../../lib/i18n';
import { toMod } from '../../lib/nui';

/** Il mirino del giocatore. Resta nel suo FiveM: il server non lo vede. */
export interface Profile {
  on: boolean; always: boolean; fists: boolean; car: boolean;
  color: string; opacity: number; enemy: boolean; enemyColor: string;
  lines: boolean; dot: boolean; circle: boolean; outline: boolean; tee: boolean; rotation: number;
  length: number; thickness: number; gap: number; dotSize: number; circleSize: number; circleThickness: number;
  recoil: number; reticle: ReticleId;
}
export type ReticleId = 'gioco' | 'tattico' | 'mildot' | 'albero' | 'chevron';
export const RETICLES: [ReticleId, string][] = [['gioco', tr('Quello di GTA')], ['tattico', tr('Tattico')], ['mildot', 'Mil-dot'], ['albero', tr('Albero')], ['chevron', 'Chevron']];

export const BASE: Profile = {
  on: true, always: false, fists: false, car: true, color: '#ffffff', opacity: 1, enemy: true, enemyColor: '#e60012',
  lines: true, dot: true, circle: false, outline: true, tee: false, rotation: 0,
  length: 10, thickness: 2, gap: 5, dotSize: 3, circleSize: 30, circleThickness: 1, recoil: 2, reticle: 'gioco',
};

const NONE = { lines: false, dot: false, circle: false, tee: false, rotation: 0 };
/** Forme già pronte: cambiano solo l'aspetto, non quando il mirino si vede. */
export const PRESETS: [string, Partial<Profile>][] = [
  [tr('Classico'), { ...NONE, lines: true, dot: true, color: '#ffffff', length: 10, thickness: 2, gap: 5, dotSize: 3 }],
  [tr('Punto rosso'), { ...NONE, dot: true, color: '#ff3b3b', dotSize: 5 }],
  [tr('Punto piccolo'), { ...NONE, dot: true, color: '#ffffff', dotSize: 3 }],
  [tr('Croce ciano'), { ...NONE, lines: true, color: '#22d3ee', length: 7, thickness: 2, gap: 3 }],
  [tr('Croce verde'), { ...NONE, lines: true, color: '#4ade80', length: 5, thickness: 2, gap: 2 }],
  [tr('Croce larga'), { ...NONE, lines: true, color: '#fde047', length: 14, thickness: 2, gap: 10 }],
  [tr('Croce chiusa'), { ...NONE, lines: true, color: '#ffffff', length: 9, thickness: 2, gap: 0 }],
  [tr('A T'), { ...NONE, lines: true, tee: true, color: '#4ade80', length: 8, thickness: 2, gap: 4 }],
  [tr('A X'), { ...NONE, lines: true, rotation: 45, color: '#fb923c', length: 9, thickness: 2, gap: 4 }],
  [tr('Cerchio'), { ...NONE, circle: true, dot: true, color: '#ffffff', circleSize: 28, circleThickness: 2, dotSize: 2 }],
  [tr('Anello da pompa'), { ...NONE, circle: true, color: '#f97316', circleSize: 52, circleThickness: 2 }],
  [tr('Cerchio e croce'), { ...NONE, circle: true, lines: true, color: '#a78bfa', circleSize: 34, circleThickness: 1, length: 6, thickness: 2, gap: 4 }],
];

const KEY = 'nexo-mirino';
const NUMBERS: Record<string, [number, number]> = { opacity: [0.1, 1], rotation: [0, 180], length: [0, 60], thickness: [1, 12], gap: [0, 40], dotSize: [1, 16], circleSize: [4, 100], circleThickness: [1, 8], recoil: [0, 5] };
export const limitsOf = (k: string) => NUMBERS[k];

/** Accetta solo valori sensati: il codice da condividere lo scrive chiunque. */
export function clean(raw: unknown): Profile {
  const out: Record<string, unknown> = { ...BASE };
  if (raw && typeof raw === 'object') {
    for (const [k, base] of Object.entries(BASE)) {
      const v = (raw as Record<string, unknown>)[k];
      if (typeof v !== typeof base) continue;
      if (typeof v === 'number') { if (Number.isFinite(v)) out[k] = Math.min(NUMBERS[k][1], Math.max(NUMBERS[k][0], v)); }
      else if (k === 'reticle') { if (RETICLES.some(([id]) => id === v)) out[k] = v; }
      else if (typeof v === 'string') { if (/^#[0-9a-f]{6}$/i.test(v)) out[k] = v; }
      else out[k] = v;
    }
  }
  return out as unknown as Profile;
}

/** Dal 28/12/2026 il mirino di NEXO è acceso per tutti: chi aveva salvato quando era spento di fabbrica lo ritrova acceso, una volta sola. */
const ON_KEY = 'nexo-mirino-acceso';
function saved(): Profile {
  try {
    const p = clean(JSON.parse(localStorage.getItem(KEY) ?? 'null'));
    if (localStorage.getItem(ON_KEY)) return p;
    localStorage.setItem(ON_KEY, '1');
    if (!p.on) { p.on = true; if (localStorage.getItem(KEY)) localStorage.setItem(KEY, JSON.stringify(p)); }
    return p;
  } catch { return BASE; }
}
export const useProfile = create<Profile>(() => saved());

// Il telefono in mano puo' avere una pagina sua: se il mirino cambia la', qui si aggiorna.
window.addEventListener('storage', (e) => { if (e.key === KEY) { useProfile.setState(saved()); tellGame(); } });

/** Il gioco deve sapere solo quando nascondere il suo mirino. */
export function tellGame(): void {
  const p = useProfile.getState();
  void toMod('mirino', 'prefs', [p.on, p.always, p.car, p.fists, p.reticle !== 'gioco', p.enemy].map((x) => (x ? '1' : '0')).join(''));
}
export function edit(patch: Partial<Profile>): void {
  useProfile.setState(patch);
  try { localStorage.setItem(KEY, JSON.stringify(useProfile.getState())); } catch { /* solo per questa sessione */ }
  tellGame();
}
