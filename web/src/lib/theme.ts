import { useUi } from '../store/ui';

export type UiTheme = 'minimal' | 'nopixel' | 'cyber' | 'esport' | 'tactical' | 'sport';
export interface ModeLook {
  /** tema dei colori e delle forme (themes.css) */
  theme: UiTheme;
  /** carattere della modalità ([data-mode] in themes.css) */
  font: string;
  /** colore della scheda nel selettore F5 */
  accent: string;
}

/** Aspetto di ogni modalità, lo stesso di ENCH 2. Una modalità nuova che manca qui prende quello della lobby. */
const LOOKS: Record<string, ModeLook> = {
  lobby: { theme: 'minimal', font: 'lobby', accent: '#00f0ff' },
  rpfull: { theme: 'nopixel', font: 'roleplay', accent: '#10b981' },
  rpsemi: { theme: 'nopixel', font: 'semirp', accent: '#a855f7' },
  gangwar: { theme: 'nopixel', font: 'gangwar', accent: '#f97316' },
  drift: { theme: 'cyber', font: 'drift', accent: '#06b6d4' },
  arena: { theme: 'esport', font: 'arena', accent: '#ff2a5f' },
  gungame: { theme: 'esport', font: 'gungame', accent: '#eab308' },
  duello: { theme: 'esport', font: 'duel', accent: '#f43f5e' },
  battleroyale: { theme: 'esport', font: 'battleroyale', accent: '#f59e0b' },
  aimlab: { theme: 'esport', font: 'aimlab', accent: '#22d3ee' },
  extraction: { theme: 'tactical', font: 'extraction', accent: '#d97706' },
  survival: { theme: 'tactical', font: 'survival', accent: '#84cc16' },
  ipower: { theme: 'cyber', font: 'ipower', accent: '#3b82f6' },
  pvp: { theme: 'esport', font: 'arena', accent: '#f97316' },
  pvpsquadre: { theme: 'esport', font: 'duel', accent: '#e879f9' },
  moto: { theme: 'cyber', font: 'ipower', accent: '#84f03c' },
  motocross: { theme: 'cyber', font: 'ipower', accent: '#ff7a1a' },
  sport: { theme: 'sport', font: 'sport', accent: '#22c55e' },
  gta1: { theme: 'minimal', font: 'gta1', accent: '#facc15' },
  rush: { theme: 'nopixel', font: 'gangwar', accent: '#ef4444' },
};
export const lookOf = (mode: string): ModeLook => LOOKS[mode] ?? LOOKS.lobby;

/** Il tema segue la modalità del giocatore: cambia solo due attributi su <html>, senza ridisegnare i componenti. */
export function watchTheme(): void {
  const apply = (mode: string) => {
    const { theme, font } = lookOf(mode);
    document.documentElement.dataset.theme = theme;
    document.documentElement.dataset.mode = font;
  };
  apply(useUi.getState().stats.mode);
  useUi.subscribe((s, p) => { if (s.stats.mode !== p.stats.mode) apply(s.stats.mode); });
}
