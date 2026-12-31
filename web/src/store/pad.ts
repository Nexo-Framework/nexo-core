import { create } from 'zustand';
import { fetchNui } from '../lib/nui';

/**
 * active = riquadro di selezione e nomi dei pulsanti. Vale mentre si gioca col controller, oppure sempre se il giocatore ha scelto
 * "Pad friendly" (only): mouse e tastiera funzionano ancora, ma i menu restano quelli del controller.
 */
export const usePad = create<{ active: boolean; only: boolean }>(() => ({ active: false, only: false }));
let device = false;

function apply(only: boolean): void {
  const active = device || only;
  const now = usePad.getState();
  if (now.active === active && now.only === only) return;
  usePad.setState({ active, only });
  document.documentElement.classList.toggle('is-pad', active);
}

export function setPadActive(active: boolean): void {
  device = active;
  apply(usePad.getState().only);
}

/** Dal client C#: comando in uso e scelta salvata. */
export function setPadDevice(active: boolean, only: boolean): void {
  device = active;
  apply(only);
}

/** Scelta del giocatore: si vede subito, il client la salva. */
export function choosePadOnly(only: boolean): void {
  apply(only);
  fetchNui('setting', { key: 'pad', value: Number(only) }).catch(() => undefined);
}
