import type { CSSProperties } from 'react';
import art from '../../assets/modi.json';
import { lookOf } from '../../lib/theme';
import { useIconLook, type IconLook, type IconSet } from '../../store/modeIcon';
import './modeicon.css';

const LAYERS = art as unknown as Record<string, [tone: 'b' | 'l' | 'd', path: string][]>;
const STRIPS = import.meta.glob<string>('../../assets/modi3d/*.webp', { eager: true, query: '?url', import: 'default' });
// Fluent Emoji di Microsoft, licenza MIT (assets/modi-fluent/LICENSE.txt).
const FLUENT = import.meta.glob<string>('../../assets/modi-fluent/*.webp', { eager: true, query: '?url', import: 'default' });
const strip = (mode: string) => STRIPS[`../../assets/modi3d/${mode}.webp`];

/**
 * Icona di una modalità. Disegni e 3D nascono in progetti/icone. Il movimento usa solo transform e opacity:
 * live = si muove sempre, altrimenti solo quando il contenitore ha la classe is-live o ci passi sopra (.mode-icon-host:hover).
 */
export function ModeIcon({ mode, size, look, set, live = false, className = '' }: { mode: string; size: number | string; look?: IconLook; set?: IconSet; live?: boolean; className?: string }) {
  const chosen = useIconLook((s) => s.look), series = useIconLook((s) => s.set);
  const photo = (set ?? series) === 'fluent' ? FLUENT[`../../assets/modi-fluent/${mode}.webp`] : undefined;
  const style = look ?? chosen, layers = LAYERS[mode] ?? LAYERS.lobby;
  const box = { width: size, height: size, '--mi': lookOf(mode).accent } as CSSProperties;
  const cls = `mode-icon is-${style} ${live ? 'is-live' : ''} ${className}`;
  if (photo) {
    return (
      <span className={`${cls} is-photo`} style={{ ...box, '--mask': `url("${photo}")` } as CSSProperties} aria-hidden>
        <span className="mode-icon-art"><img src={photo} alt="" draggable={false} />{style === 'olo' && <i className="mode-icon-tint" />}</span>
        {style === 'olo' && <><i className="mode-icon-beam" /><i className="mode-icon-lines" /></>}
      </span>
    );
  }
  if (style === '3d') {
    return <span className={cls} style={box} aria-hidden><span className="mode-icon-cut"><img src={strip(mode) ?? strip('lobby')} alt="" draggable={false} /></span></span>;
  }
  const drawing = <svg viewBox="0 0 64 64">{layers.map(([tone, d], i) => <path key={i} className={tone} d={d} fillRule="evenodd" />)}</svg>;
  return (
    <span className={cls} style={box} aria-hidden>
      {drawing}
      {style === 'olo' && <><i className="mode-icon-beam" /><i className="mode-icon-lines" /></>}
    </span>
  );
}
