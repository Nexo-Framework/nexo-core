import { useEffect, useRef, useState, type PointerEvent, type ReactNode } from 'react';
import { tr } from '../../lib/i18n';
import { Bar } from './parts';
import { kg } from './rules';

type Spot = { x: number; y: number };
const KEY = 'nexo-borsa-finestre';
const read = (): Record<string, Spot> => { try { return JSON.parse(localStorage.getItem(KEY) ?? '{}') as Record<string, Spot>; } catch { return {}; } };
const keep = (id: string, spot: Spot | null) => { const all = read(); if (spot) all[id] = spot; else delete all[id]; try { localStorage.setItem(KEY, JSON.stringify(all)); } catch { /* resta fino alla chiusura */ } };
const inside = (s: Spot): Spot => ({ x: Math.max(4, Math.min(innerWidth - 160, s.x)), y: Math.max(4, Math.min(innerHeight - 70, s.y)) });
let top = 20;

interface Props { id?: string; title: string; count?: string; onSort?: () => void; weight?: string; grams?: number; max?: number; children: ReactNode; extra?: ReactNode }

/** Riquadro dell'inventario. Con un id si può staccare: diventa una finestra da trascinare dove si vuole, e resta lì anche riaprendo. */
export function Frame({ id, title, count, onSort, weight, grams, max, children, extra }: Props) {
  const [spot, setSpot] = useState<Spot | null>(() => { const s = id ? read()[id] : undefined; return s ? inside(s) : null; });
  const [z, setZ] = useState(20);
  const box = useRef<HTMLElement>(null);
  const grab = useRef<Spot | null>(null);
  const last = useRef(spot);
  last.current = spot;

  useEffect(() => {
    const move = (e: globalThis.PointerEvent) => { if (grab.current) setSpot(inside({ x: e.clientX - grab.current.x, y: e.clientY - grab.current.y })); };
    const up = () => { if (!grab.current) return; grab.current = null; if (id) keep(id, last.current); };
    window.addEventListener('pointermove', move); window.addEventListener('pointerup', up);
    return () => { window.removeEventListener('pointermove', move); window.removeEventListener('pointerup', up); };
  }, [id]);

  const toggle = () => {
    const r = box.current!.getBoundingClientRect(), next = spot ? null : inside({ x: r.left + 28, y: r.top + 28 });
    setSpot(next); setZ(++top); keep(id!, next);
  };
  const start = (e: PointerEvent) => {
    if (!spot || e.button !== 0 || (e.target as HTMLElement).closest('button')) return;
    grab.current = { x: e.clientX - spot.x, y: e.clientY - spot.y };
  };
  return (
    <section ref={box} data-frame={id ?? ''} className={`container-block ${spot ? 'is-floating' : ''}`} style={spot ? { left: spot.x, top: spot.y, zIndex: z } : undefined} onPointerDownCapture={() => { if (spot && z !== top) setZ(++top); }}>
      <div className="container-head" onPointerDown={start}>
        <h2>{title}</h2>{count && <span className="container-count">{count}</span>}
        {onSort && <button className="head-btn" onClick={onSort}>{tr('Ordina')}</button>}
        {id && <button className="head-btn" aria-pressed={!!spot} onClick={toggle}>{spot ? tr('Rientra') : tr('Stacca')}</button>}
        {weight && <span className="container-weight">{weight}</span>}
        {grams !== undefined && max !== undefined && <Bar grams={grams} max={max} />}
        {extra}
      </div>
      <div className="container-body">{children}</div>
    </section>
  );
}
export const ofMax = (grams: number, max?: number) => `${kg(grams)}${max ? ` / ${kg(max)}` : ''} kg`;
