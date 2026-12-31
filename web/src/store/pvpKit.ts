import { create } from 'zustand';
import { toMod } from '../lib/nui';

/** Divisa Nexo 6 di PvP Mappe e PvP Squadre: stile di maglietta, pantaloncini, scarpe e cappellino. -1 = tengo il mio (solo scarpe e cappellino). */
export interface PvpKitView { kit: number[]; female: boolean; ready: boolean }

export const usePvpKit = create<PvpKitView>(() => ({ kit: [0, 0, 0, 0], female: false, ready: true }));

export function setKitPiece(mode: 'pvp' | 'pvpsquadre', piece: number, style: number): void {
  const kit = usePvpKit.getState().kit.map((v, i) => (i === piece ? style : v));
  usePvpKit.setState({ kit });
  void toMod(mode, `kit|${kit.join(',')}`);
}

export function setKitAll(mode: 'pvp' | 'pvpsquadre', style: number): void {
  usePvpKit.setState({ kit: [style, style, style, style] });
  void toMod(mode, `kit|${[style, style, style, style].join(',')}`);
}
