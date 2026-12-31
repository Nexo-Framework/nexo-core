import type { CSSProperties, ReactNode } from 'react';
import { BRIEF, placeIn, spotTransform, useHudLayout } from '../../store/hudLayout';
import { useUi } from '../../store/ui';

interface Props {
  /** nome del pezzo in store/hudLayout.ts */
  id: string;
  children?: ReactNode;
  className?: string;
  style?: CSSProperties;
  /** misura del riquadro nella schermata F7 quando in quel momento il pezzo è vuoto */
  w?: number;
  h?: number;
}

/**
 * Un pezzo dell'HUD che si sposta, ridimensiona e ruota da F7. La classe gli dà il posto di fabbrica, qui si aggiunge solo la scelta del giocatore.
 * Dentro niente position: fixed: con una trasformazione si misurerebbe da qui e non dallo schermo.
 */
export function Spot({ id, children, className = '', style, w = 200, h = 60 }: Props) {
  const edit = useHudLayout((s) => s.edit && (!BRIEF.has(id) || s.pick === id));
  const mode = useUi((s) => s.stats.mode);
  const p = useHudLayout((s) => placeIn(s.layouts, mode, id));
  if (!edit && (children === null || children === undefined || children === false)) return null;
  const transform = spotTransform(p);
  return (
    <div data-hud={id} className={`hud-spot ${className}`} style={{ ...style, ...(transform && { transform }), ...(p.off && { opacity: edit ? 0.3 : 0 }), '--hw': `${w}px`, '--hh': `${h}px` } as CSSProperties}>
      {children}
    </div>
  );
}
