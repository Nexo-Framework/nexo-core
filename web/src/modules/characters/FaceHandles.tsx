import { useEffect, useRef, useState } from 'react';
import { FEATURE, HANDLES, L, type Look } from '../../lib/look';
import { onNuiMessage } from '../../lib/nui';
import { tr } from '../../lib/i18n';

/** Rem di trascinamento per arrivare da zero all'estremo. */
const REACH = 13;
const clamp = (v: number) => Math.max(-100, Math.min(100, Math.round(v)));

interface Props { look: Look; onChange: (i: number, value: number, also?: [number, number]) => void }

/**
 * Pallini sul viso: trascinandoli si cambiano i tratti. Il gioco ne manda la posizione circa 30 volte al secondo,
 * quindi si spostano via ref, senza ridisegnare React. Solo mouse: gli stessi tratti hanno un cursore nel pannello.
 */
export function FaceHandles({ look, onChange }: Props) {
  const dots = useRef<(HTMLDivElement | null)[]>([]);
  const from = useRef({ x: 0, y: 0, fx: 0, fy: 0 });
  const [active, setActive] = useState(-1);
  const [hover, setHover] = useState(-1);

  useEffect(() => onNuiMessage<{ p: ([number, number] | null)[] }>('facePoints', (m) => {
    dots.current.forEach((el, i) => {
      if (!el) return;
      const p = m.p[i];
      el.style.visibility = p ? 'visible' : 'hidden';
      if (p) { el.style.left = `${p[0] * 100}%`; el.style.top = `${p[1] * 100}%`; }
    });
  }), []);

  const at = (feature?: number) => (feature === undefined ? 0 : look[L.face + feature]);
  const set = (h: (typeof HANDLES)[number], x: number, y: number) => {
    if (h.x !== undefined) onChange(L.face + h.x, clamp(x), h.y === undefined ? undefined : [L.face + h.y, clamp(y)]);
    else if (h.y !== undefined) onChange(L.face + h.y, clamp(y));
  };
  const down = (e: React.PointerEvent, i: number) => {
    e.currentTarget.setPointerCapture(e.pointerId);
    from.current = { x: e.clientX, y: e.clientY, fx: at(HANDLES[i].x), fy: at(HANDLES[i].y) };
    setActive(i);
  };
  const move = (e: React.PointerEvent, i: number) => {
    if (active !== i) return;
    const unit = (REACH * parseFloat(getComputedStyle(document.documentElement).fontSize)) / 100;
    set(HANDLES[i], from.current.fx + (e.clientX - from.current.x) / unit, from.current.fy + (e.clientY - from.current.y) / unit);
  };
  const say = (feature: number) => {
    const f = FEATURE.get(feature)!, v = at(feature);
    return `${f.name}: ${Math.abs(v) < 5 ? tr('normale') : `${v < 0 ? f.low : f.high} ${Math.abs(v)}%`}`;
  };

  return (
    <div className="pointer-events-none fixed inset-0 font-sans">
      {HANDLES.map((h, i) => (
        <div
          key={h.label}
          ref={(el) => { dots.current[i] = el; }}
          role="presentation"
          style={{ visibility: 'hidden' }}
          className={`group pointer-events-auto absolute grid h-8 w-8 -translate-x-1/2 -translate-y-1/2 cursor-move touch-none place-items-center ${active >= 0 && active !== i ? 'opacity-0' : ''}`}
          onPointerDown={(e) => down(e, i)}
          onPointerMove={(e) => move(e, i)}
          onPointerUp={() => setActive(-1)}
          onPointerCancel={() => setActive(-1)}
          onPointerEnter={() => setHover(i)}
          onPointerLeave={() => setHover(-1)}
          onDoubleClick={() => set(h, 0, 0)}
        >
          <span className={`h-3 w-3 rounded-full border-2 border-slate-950 transition-transform group-hover:scale-125 ${active === i ? 'bg-accent-400' : 'bg-white group-hover:bg-accent-400'}`} />
          {(active >= 0 ? active : hover) === i && (
            <div className="absolute right-full top-1/2 mr-2 -translate-y-1/2 whitespace-nowrap rounded-lg bg-slate-950/90 px-3 py-2 text-xs text-slate-300">
              <p className="text-sm font-semibold text-white">{h.label}</p>
              {h.x !== undefined && <p>↔ {say(h.x)}</p>}
              {h.y !== undefined && <p>↕ {say(h.y)}</p>}
            </div>
          )}
        </div>
      ))}
    </div>
  );
}
