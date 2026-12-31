import { useState } from 'react';
import { type ItemDef, stackDef } from '../../lib/items';
import { tr } from '../../lib/i18n';
import type { ItemStack } from '../../lib/types';
import { catOf, kg } from './rules';

/** Immagine da ench_nui/oggetti/ (icona propria dell'oggetto o quella indicata dal server); se il file non c'è, l'icona. */
export function ItemIcon({ item, def = stackDef(item), className = '' }: { item: ItemStack; def?: ItemDef; className?: string }) {
  const [missing, setMissing] = useState('');
  const file = item.image ?? def.image;
  return (
    <span className={`inv-icon ${className}`}>
      {!file || missing === file ? <def.icon strokeWidth={1.6} /> : <img src={`../oggetti/${encodeURIComponent(file)}`} alt="" draggable={false} onError={() => setMissing(file)} />}
    </span>
  );
}

export const wearClass = (w: number) => (w > 50 ? '' : w > 20 ? 'warn' : 'full');

/** Contenuto di un posto occupato: icona, quantità, nome, peso e usura. */
export function TileFace({ item, looking }: { item: ItemStack; looking?: boolean }) {
  if (item.hidden) return <><Unseen ms={looking ? item.hidden : 0} /><span className="tile-name">{looking ? tr('Lo guardi…') : tr('Da scoprire')}</span></>;
  const def = stackDef(item);
  return (
    <>
      {item.count > 1 && <span className="tile-amt">{item.count}</span>}
      <ItemIcon item={item} def={def} className="tile-icon" />
      <span className="tile-name">{def.label}</span>
      <span className="tile-weight">{kg(def.grams * item.count)} kg</span>
      {item.wear !== undefined && <span className="tile-wear"><i className={wearClass(item.wear)} style={{ width: `${item.wear}%` }} /></span>}
    </>
  );
}

/** Oggetto non ancora guardato: punto interrogativo, con l'anello che si riempie mentre lo si guarda. */
export function Unseen({ ms }: { ms: number }) {
  return <span className="unseen"><svg viewBox="0 0 36 36" aria-hidden="true"><circle cx="18" cy="18" r="16" />{ms > 0 && <circle className="go" cx="18" cy="18" r="16" pathLength={100} style={{ animationDuration: `${ms}ms` }} />}</svg><b>?</b></span>;
}

export const catClass = (item: ItemStack | null) => (item && !item.hidden ? `c-${catOf(stackDef(item))}` : '');

export function Bar({ grams, max }: { grams: number; max: number }) {
  const pct = Math.min(1, grams / Math.max(1, max));
  return <div className="cap-bar"><div className={`cap-fill ${pct >= 0.98 ? 'full' : pct > 0.85 ? 'warn' : ''}`} style={{ width: `${pct * 100}%` }} /></div>;
}
