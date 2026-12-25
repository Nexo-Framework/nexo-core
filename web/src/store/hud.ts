import { createStore } from 'zustand/vanilla';
import type { HudValues } from '../lib/types';

/** Store veloce dell'HUD: nessun componente React lo legge con un hook, quindi un aggiornamento non causa re-render. */
export const hudStore = createStore<HudValues>(() => ({
  health: 100, armor: 0, clip: -1, reserve: 0, inVehicle: false, speed: 0, rpm: 0, gear: 0,
}));
