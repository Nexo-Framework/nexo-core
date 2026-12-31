import { create } from 'zustand';
import { createStore } from 'zustand/vanilla';

/** Fotocamera: la telecamera la muove il gioco (NuiClient.Phone.cs), qui c'è solo cosa mostrare. zoom: 10 = 1x; shots cresce a ogni clic. */
export interface PhotoState { on: boolean; selfie: boolean; zoom: number; shots: number }
export const usePhoto = create<PhotoState>(() => ({ on: false, selfie: false, zoom: 10, shots: 0 }));

/** Torcia: la accende il gioco (NuiClient.Torch.cs). */
export const useTorch = create<{ on: boolean }>(() => ({ on: false }));

/** Auto da cui si e' aperto il concessionario ('' = dal punto del catalogo). */
export const useDealer = create<{ model: string }>(() => ({ model: '' }));

/** Posizione del giocatore, solo con l'app GPS aperta. heading: 0 = nord, antiorario. */
export interface GpsPosition { x: number; y: number; heading: number; pin: boolean; pinX: number; pinY: number }
export const gpsStore = createStore<{ me: GpsPosition | null }>(() => ({ me: null }));
