import type { CSSProperties } from 'react';
import type { NotifyPrefs } from '../../store/notifyPrefs';

/** Misure di una notifica (px, prima della grandezza scelta). */
export const NOTIFY_WIDTH = 340;
export const NOTIFY_HEIGHT = 68;
export const NOTIFY_MARGIN = 28;

/** Nella metà bassa dello schermo la pila cresce verso l'alto, così non esce mai. */
export function stackStyle({ x, y, scale }: NotifyPrefs): CSSProperties {
  const free = (axis: string, size: number) => `(100${axis} - ${2 * NOTIFY_MARGIN + size * scale}px)`;
  const up = y > 0.5;
  return {
    position: 'fixed',
    left: `calc(${NOTIFY_MARGIN}px + ${free('vw', NOTIFY_WIDTH)} * ${x})`,
    [up ? 'bottom' : 'top']: `calc(${NOTIFY_MARGIN}px + ${free('vh', NOTIFY_HEIGHT)} * ${up ? 1 - y : y})`,
    width: NOTIFY_WIDTH,
    transform: `scale(${scale})`,
    transformOrigin: up ? 'left bottom' : 'left top',
    flexDirection: up ? 'column-reverse' : 'column',
  };
}
