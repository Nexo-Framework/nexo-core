import { create } from 'zustand';

export const NOTIFY_DIRECTIONS = ['left', 'right', 'top', 'bottom', 'zoom'] as const;
export type NotifyDirection = (typeof NOTIFY_DIRECTIONS)[number];
export const SCALE_MIN = 0.7;
export const SCALE_MAX = 1.4;

/** x e y vanno da 0 a 1 (sinistra-destra, alto-basso) e non sono pixel: la posizione resta giusta anche cambiando risoluzione. */
export interface NotifyPrefs { x: number; y: number; scale: number; direction: NotifyDirection }
export const DEFAULT_NOTIFY: NotifyPrefs = { x: 0, y: 0, scale: 1, direction: 'left' };
const KEY = 'nexo-notifiche';

const between = (v: unknown, lo: number, hi: number, fallback: number): number =>
  typeof v === 'number' && Number.isFinite(v) ? Math.min(hi, Math.max(lo, v)) : fallback;

function saved(): NotifyPrefs {
  try {
    const p = (JSON.parse(localStorage.getItem(KEY) ?? '{}') ?? {}) as Partial<NotifyPrefs>;
    return {
      x: between(p.x, 0, 1, 0),
      y: between(p.y, 0, 1, 0),
      scale: between(p.scale, SCALE_MIN, SCALE_MAX, 1),
      direction: NOTIFY_DIRECTIONS.includes(p.direction as NotifyDirection) ? (p.direction as NotifyDirection) : 'left',
    };
  } catch { return DEFAULT_NOTIFY; }
}

export const useNotifyPrefs = create<NotifyPrefs>(saved);

export function setNotifyPrefs(change: Partial<NotifyPrefs>): void {
  useNotifyPrefs.setState(change);
  try { localStorage.setItem(KEY, JSON.stringify(useNotifyPrefs.getState())); } catch { /* solo per questa sessione */ }
}
