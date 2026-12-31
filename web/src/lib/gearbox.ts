import { create } from 'zustand';
import { toMod } from './nui';

/** Cambio di Drift, iPower e Moto Sprint: a mano o automatico, con o senza frizione. Lo tengono DriftClient.Gear.cs, IpowerClient.Gear.cs e MirageClient.cs. */
export type GearId = 'drift' | 'ipower' | 'moto';
export interface GearState { manual: boolean; clutch: boolean }

export const useGearbox = create<Record<GearId, GearState>>(() => ({ drift: { manual: false, clutch: true }, ipower: { manual: false, clutch: true }, moto: { manual: false, clutch: true } }));

/** what: leggi, manuale (passa dall'uno all'altro), frizione (toglie o rimette). */
export const sendGear = (id: GearId, what: 'leggi' | 'manuale' | 'frizione'): void => void toMod(`cambio${id}`, what);
