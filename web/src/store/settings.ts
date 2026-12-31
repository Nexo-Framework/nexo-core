import { create } from 'zustand';
import { fetchNui } from '../lib/nui';

/** Impostazioni del menu pausa salvate dal client C# (NuiClient.Settings.cs). view e voice: 0 = mai scelto, vale il gioco com'è. */
export interface Settings { boost: boolean; lod: number; showFps: boolean; fps: number; hud: boolean; view: number; voice: number; gta: boolean; gtaFailed: boolean }

export const useSettings = create<Settings>(() => ({ boost: false, lod: 100, showFps: false, fps: -1, hud: true, view: 0, voice: 0, gta: false, gtaFailed: false }));

/** Nome dell'impostazione per il client e campo che cambia subito nella pagina. */
const FIELD = { boost: 'boost', lod: 'lod', fps: 'showFps', hud: 'hud', view: 'view', voice: 'voice' } as const;

export function setSetting(key: keyof typeof FIELD, value: number | boolean): void {
  useSettings.setState({ [FIELD[key]]: value });
  fetchNui('setting', { key, value: Number(value) }).catch(() => undefined);
}

export const resetVoice = (): Promise<unknown> => fetchNui('setting', { key: 'voiceReset', value: 1 }).catch(() => undefined);

/** Una riga delle opzioni di GTA (NuiClient.Gta.cs): titolo, scelta a giro, cursore o voce da premere. */
export interface GtaRow { slot: number; kind: 'head' | 'list' | 'bar' | 'press'; label: string; text: string; value: number; max: number; on: boolean; changed: boolean }
export const useGta = create<{ page: string; dirty: boolean; rows: GtaRow[] }>(() => ({ page: '', dirty: false, rows: [] }));

/** '' = nessuna pagina: il menu di GTA sotto al nostro si chiude. */
export function openGta(page: string): void {
  useGta.setState({ page: '', dirty: false, rows: [] });
  fetchNui('gtaPage', { page }).catch(() => undefined);
}
export function setGta(row: GtaRow, value: number): void {
  // Il testo di una scelta lo dice GTA: arriva subito dopo, con le righe rilette.
  useGta.setState((s) => ({ rows: s.rows.map((r) => (r.slot === row.slot ? { ...r, value } : r)) }));
  fetchNui('gtaSet', { slot: row.slot, value }).catch(() => undefined);
}
