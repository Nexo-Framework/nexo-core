import type { CSSProperties } from 'react';
import type { Profile, ReticleId } from './profile';

/** Disegno del mirino, centrato su un punto. spread = pixel in piu' mentre si spara. */
export function Crosshair({ p, spread = 0, enemy = false }: { p: Profile; spread?: number; enemy?: boolean }) {
  const color = enemy && p.enemy ? p.enemyColor : p.color;
  const shadow = p.outline ? '0 0 0 1px rgba(0,0,0,0.9)' : undefined;
  const extra = spread * p.recoil;
  const off = p.gap + p.length / 2 + (p.dot ? p.dotSize / 2 : 0) + extra;
  const box = (w: number, h: number, x: number, y: number): CSSProperties => ({ position: 'absolute', width: w, height: h, left: -w / 2, top: -h / 2, background: color, boxShadow: shadow, transform: `translate(${x}px, ${y}px)` });
  const ring = p.circleSize + extra * 2;
  return (
    <div aria-hidden style={{ position: 'absolute', left: '50%', top: '50%', width: 0, height: 0, opacity: p.opacity, transform: `rotate(${p.rotation}deg)` }}>
      {p.lines && <>
        {!p.tee && <i style={box(p.thickness, p.length, 0, -off)} />}
        <i style={box(p.thickness, p.length, 0, off)} />
        <i style={box(p.length, p.thickness, -off, 0)} />
        <i style={box(p.length, p.thickness, off, 0)} />
      </>}
      {p.circle && <i style={{ position: 'absolute', width: ring, height: ring, left: -ring / 2, top: -ring / 2, border: `${p.circleThickness}px solid ${color}`, borderRadius: '50%', boxShadow: p.outline ? '0 0 0 1px rgba(0,0,0,0.9), inset 0 0 0 1px rgba(0,0,0,0.9)' : undefined }} />}
      {p.dot && <i style={{ ...box(p.dotSize, p.dotSize, 0, 0), borderRadius: '50%' }} />}
    </div>
  );
}

const range = (n: number) => Array.from({ length: n }, (_, i) => i + 1);

/** Reticoli dei fucili di precisione, disegnati da noi: niente immagini di altri. Riquadro 200x200, centro 100,100. */
export function Reticle({ id }: { id: ReticleId }) {
  const dark = '#050505', red = '#ff2d2d';
  switch (id) {
    case 'tattico':
      return (
        <g stroke={dark} fill="none">
          <path d="M0 100H70M130 100H200M100 130V200M100 0V70" strokeWidth="2.4" />
          <path d="M70 100H96M104 100H130M100 70V96M100 104V130" strokeWidth="0.5" />
          {range(6).map((i) => <path key={i} d={`M${100 + i * 5} 98.6V101.4M${100 - i * 5} 98.6V101.4M98.6 ${100 + i * 5}H101.4M98.6 ${100 - i * 5}H101.4`} strokeWidth="0.4" />)}
          <circle cx="100" cy="100" r="0.7" fill={red} stroke="none" />
        </g>
      );
    case 'mildot':
      return (
        <g stroke={dark} strokeWidth="0.45" fill={dark}>
          <path d="M0 100H200M100 0V200" fill="none" />
          <path d="M0 100H52M148 100H200M100 148V200M100 0V52" fill="none" strokeWidth="1.8" />
          {range(4).map((i) => [[i, 0], [-i, 0], [0, i], [0, -i]].map(([x, y]) => <circle key={`${x},${y}`} cx={100 + x * 9} cy={100 + y * 9} r="0.9" stroke="none" />))}
        </g>
      );
    case 'albero':
      return (
        <g stroke={red} strokeWidth="0.45" fill="none">
          <path d="M40 100H97M103 100H160M100 60V97M100 103V190" />
          {range(10).map((i) => <path key={i} d={`M${100 - i * 2.6 - 3} ${100 + i * 8}H${100 + i * 2.6 + 3}`} />)}
          {range(5).map((i) => <path key={i} d={`M${100 + i * 10} 98.5V101.5M${100 - i * 10} 98.5V101.5`} />)}
          <circle cx="100" cy="100" r="0.8" fill={red} stroke="none" />
        </g>
      );
    case 'chevron':
      return (
        <g stroke={red} strokeWidth="0.9" fill="none">
          <path d="M94 107L100 100L106 107" strokeWidth="1.4" />
          {range(4).map((i) => <path key={i} d={`M${100 - 7 + i} ${107 + i * 8}H${100 + 7 - i}`} strokeWidth="0.6" />)}
          <path d="M30 100H78M122 100H170" stroke={dark} strokeWidth="1.6" />
          <circle cx="100" cy="100" r="34" stroke={dark} strokeWidth="0.4" />
        </g>
      );
    default:
      return null;
  }
}
