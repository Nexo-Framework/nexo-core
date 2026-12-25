import { fetchNui } from './nui';

/** Scelte del giocatore per alleggerire la grafica: restano salvate nel suo FiveM. */
type Pref = 'icons' | 'screens' | 'moments';
export const pref = (k: Pref): boolean => {
  try { return localStorage.getItem('nexo-' + k) !== 'off'; } catch { return true; }
};
export function setPref(k: Pref, on: boolean): void {
  try { localStorage.setItem('nexo-' + k, on ? 'on' : 'off'); } catch { /* solo per questa sessione */ }
  if (k === 'screens') fetchNui('screens', { on }).catch(() => undefined);
  window.dispatchEvent(new Event('nexo-prefs'));
}
