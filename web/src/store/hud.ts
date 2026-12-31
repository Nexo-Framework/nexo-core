import { createStore } from 'zustand/vanilla';
import type { DriftCar, HudValues } from '../lib/types';

/** Store veloce dell'HUD: nessun componente React lo legge con un hook, quindi un aggiornamento non causa re-render. */
export const hudStore = createStore<HudValues>(() => ({
  health: 100, armor: 0, clip: -1, reserve: 0, inVehicle: false, speed: 0, rpm: 0, gear: 0, angle: 0, handbrake: false,
}));

export const driftCarStore = createStore<DriftCar>(() => ({ nos: 100, boost: false, turbo: false, tyres: [35, 35, 35, 35] }));
