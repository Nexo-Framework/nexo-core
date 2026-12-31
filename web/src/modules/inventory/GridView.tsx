import { useEffect, useMemo, useRef, useState, type PointerEvent } from 'react';
import { stackDef } from '../../lib/items';
import { tr } from '../../lib/i18n';
import type { Bag, ItemStack } from '../../lib/types';
import { Frame, ofMax } from './Frame';
import { catClass, ItemIcon, Unseen } from './parts';
import { GEAR, type Ref, type Side, sizeOf } from './rules';

const COLS = 10;
type Spot = [x: number, y: number, turned: number];
type Places = Record<string, Spot>;
interface Placed { ref: Ref; item: ItemStack; x: number; y: number; w: number; h: number; turned: number }
const KEY = 'nexo-borsa-griglia';
const read = (): Places => { try { return JSON.parse(localStorage.getItem(KEY) ?? '{}') as Places; } catch { return {}; } };
const keyOf = (r: Ref, item: ItemStack, label: string) => `${r.side === 'b' ? 'b' : label}:${r.i}:${item.name}`;
const hit = (a: { x: number; y: number; w: number; h: number }, b: { x: number; y: number; w: number; h: number }) => a.x < b.x + b.w && b.x < a.x + a.w && a.y < b.y + b.h && b.y < a.y + a.h;

/** Ogni oggetto occupa le sue caselle. La posizione è una scelta di chi guarda e resta su questo computer; se due si toccano, il secondo va nel primo buco. */
function layout(side: Side, slots: (ItemStack | null)[], places: Places, label: string): Placed[] {
  const out: Placed[] = [], loose: { ref: Ref; item: ItemStack }[] = [];
  const free = (p: { x: number; y: number; w: number; h: number }) => p.x >= 0 && p.y >= 0 && p.x + p.w <= COLS && !out.some((o) => hit(o, p));
  slots.forEach((item, i) => {
    if (!item || (side === 'b' && i >= GEAR)) return;
    const ref = { side, i }, spot = places[keyOf(ref, item, label)], [w, h] = sizeOf(item);
    if (spot) {
      const p = { ref, item, x: spot[0], y: spot[1], w: spot[2] ? h : w, h: spot[2] ? w : h, turned: spot[2] };
      if (free(p)) { out.push(p); return; }
    }
    loose.push({ ref, item });
  });
  loose.sort((a, b) => sizeOf(b.item)[0] * sizeOf(b.item)[1] - sizeOf(a.item)[0] * sizeOf(a.item)[1]);
  for (const { ref, item } of loose) {
    const [w, h] = sizeOf(item);
    search: for (let y = 0; ; y++) for (let x = 0; x < COLS; x++) for (const t of w === h ? [0] : [0, 1]) {
      const p = { ref, item, x, y, w: t ? h : w, h: t ? w : h, turned: t };
      if (free(p)) { out.push(p); break search; }
    }
  }
  return out;
}

interface Props { bag: Bag; looking: number; selected: Ref | null; onSelect: (r: Ref) => void; onMenu: (r: Ref, x: number, y: number) => void; put: (from: Ref, side: Side, to: number, count: number) => Promise<Bag | null> }
interface Drag { p: Placed; w: number; h: number; turned: number; dx: number; dy: number; x: number; y: number; moved: boolean }

/** Vista Griglia: borsa come una valigia, R gira l'oggetto mentre lo si trascina. */
export function GridView({ bag, looking, selected, onSelect, onMenu, put }: Props) {
  const [places, setPlaces] = useState(read);
  const [drag, setDrag] = useState<Drag | null>(null);
  const live = useRef<Drag | null>(null);
  const grids = useRef<Partial<Record<Side, HTMLDivElement | null>>>({});
  const box = bag.box ?? null, label = box?.label ?? '';
  const sides = useMemo(() => ({ b: layout('b', bag.slots, places, ''), s: box ? layout('s', box.slots, places, label) : [] }), [bag, box, places, label]);
  const save = (next: Places) => { setPlaces(next); try { localStorage.setItem(KEY, JSON.stringify(next)); } catch { /* memoria piena: resta fino alla chiusura */ } };
  const update = (d: Drag | null) => { live.current = d; setDrag(d); };

  /** Riquadro e casella sotto l'oggetto trascinato. */
  const target = (d: Drag): { side: Side; x: number; y: number } | null => {
    const front = document.elementsFromPoint(d.x, d.y).map((e) => e.closest('.t-grid')).find(Boolean); // una finestra staccata sta davanti alle altre
    for (const side of ['b', 's'] as Side[]) {
      if (grids.current[side] !== front) continue;
      const r = grids.current[side]?.getBoundingClientRect();
      if (!r || d.x < r.left || d.x > r.right || d.y < r.top || d.y > r.bottom) continue;
      const cell = r.width / COLS;
      return { side, x: Math.max(0, Math.min(COLS - d.w, Math.round((d.x - d.dx * cell - r.left) / cell))), y: Math.max(0, Math.round((d.y - d.dy * cell - r.top) / cell)) };
    }
    return null;
  };
  const over = drag?.moved ? target(drag) : null;

  const drop = async (d: Drag, shift: boolean) => {
    const t = target(d);
    if (!t) return;
    const area = { x: t.x, y: t.y, w: d.w, h: d.h }, from = d.p.ref;
    const count = shift ? Math.max(1, Math.floor(d.p.item.count / 2)) : 0;
    const under = sides[t.side].filter((o) => (o.ref.side !== from.side || o.ref.i !== from.i) && hit(o, area));
    if (under.length === 1 && under[0]!.item.name === d.p.item.name) { await put(from, t.side, under[0]!.ref.i, count); return; }
    if (under.length) return;
    const spot: Spot = [t.x, t.y, d.turned];
    if (t.side === from.side && (count === 0 || d.p.item.count < 2)) { save({ ...places, [keyOf(from, d.p.item, label)]: spot }); return; }
    const before = t.side === 'b' ? bag.slots : box!.slots;
    const empty = t.side === from.side ? before.findIndex((x, i) => !x && (t.side === 's' || (i >= 6 && i < GEAR))) : -1;
    if (t.side === from.side && empty < 0) return;
    const after = await put(from, t.side, empty, count);
    const list = after && (t.side === 'b' ? after.slots : after.box?.slots);
    const at = list ? list.findIndex((x, i) => x?.name === d.p.item.name && !before[i]) : -1;
    if (at >= 0) save({ ...read(), [keyOf({ side: t.side, i: at }, d.p.item, label)]: spot });
  };
  const dropRef = useRef(drop);
  dropRef.current = drop;

  const dragging = drag !== null;
  useEffect(() => {
    if (!dragging) return;
    const move = (e: globalThis.PointerEvent) => { const d = live.current; if (d) update({ ...d, x: e.clientX, y: e.clientY, moved: d.moved || Math.abs(e.clientX - d.x) + Math.abs(e.clientY - d.y) > 4 }); };
    const up = (e: globalThis.PointerEvent) => { const d = live.current; update(null); if (d?.moved) void dropRef.current(d, e.shiftKey); };
    const key = (e: KeyboardEvent) => { const d = live.current; if (d && e.code === 'KeyR') update({ ...d, w: d.h, h: d.w, dx: d.dy, dy: d.dx, turned: d.turned ? 0 : 1 }); };
    window.addEventListener('pointermove', move); window.addEventListener('pointerup', up); window.addEventListener('keydown', key);
    return () => { window.removeEventListener('pointermove', move); window.removeEventListener('pointerup', up); window.removeEventListener('keydown', key); };
  }, [dragging]);

  const start = (e: PointerEvent, p: Placed) => {
    if (e.button !== 0 || p.item.hidden) return;
    const r = grids.current[p.ref.side]!.getBoundingClientRect(), cell = r.width / COLS;
    onSelect(p.ref);
    update({ p, w: p.w, h: p.h, turned: p.turned, dx: (e.clientX - r.left) / cell - p.x, dy: (e.clientY - r.top) / cell - p.y, x: e.clientX, y: e.clientY, moved: false });
  };
  const sort = (side: Side) => save(Object.fromEntries(Object.entries(places).filter(([k]) => !k.startsWith(side === 'b' ? 'b:' : `${label}:`))));

  const grid = (side: Side, title: string, grams: number, max: number) => {
    const list = sides[side], rows = Math.max(side === 'b' ? 9 : 8, ...list.map((p) => p.y + p.h)) + (dragging ? 1 : 0);
    const bad = over?.side === side && drag ? list.some((o) => o.ref.i !== drag.p.ref.i && hit(o, { x: over.x, y: over.y, w: drag.w, h: drag.h }) && o.item.name !== drag.p.item.name) : false;
    return (
      <Frame id={side === 'b' ? 'griglia' : 'griglia-contenitore'} title={title} onSort={() => sort(side)} weight={ofMax(grams, max)} grams={grams} max={max}>
          <div className="t-grid" ref={(el) => { grids.current[side] = el; }} style={{ '--rows': rows } as React.CSSProperties}>
            {list.map((p) => {
              if (p.item.hidden) return <button key={p.ref.i} className="t-item unseen-tile" style={{ '--x': p.x, '--y': p.y, '--w': p.w, '--h': p.h } as React.CSSProperties} onClick={() => onSelect(p.ref)}><Unseen ms={side === 's' && looking === p.ref.i ? p.item.hidden : 0} /></button>;
              const def = stackDef(p.item), on = selected?.side === side && selected.i === p.ref.i, lifted = drag?.moved && drag.p.ref.side === side && drag.p.ref.i === p.ref.i;
              return (
                <button key={p.ref.i} className={`t-item ${catClass(p.item)} ${on ? 'selected' : ''} ${lifted ? 'dragging' : ''}`} style={{ '--x': p.x, '--y': p.y, '--w': p.w, '--h': p.h } as React.CSSProperties}
                  onPointerDown={(e) => start(e, p)} onClick={() => onSelect(p.ref)} onContextMenu={(e) => { e.preventDefault(); onSelect(p.ref); onMenu(p.ref, e.clientX, e.clientY); }}>
                  <ItemIcon item={p.item} def={def} className={p.turned ? 'turned' : ''} />
                  {p.item.count > 1 && <span className="tile-amt">{p.item.count}</span>}
                  <span className="tile-name">{def.label}</span>
                </button>
              );
            })}
            {over?.side === side && drag && <i className={`t-ghost ${bad ? 'bad' : ''}`} style={{ '--x': over.x, '--y': over.y, '--w': drag.w, '--h': drag.h } as React.CSSProperties} />}
          </div>
      </Frame>
    );
  };

  return (
    <div className="inv-columns">
      {grid('b', tr('Tasche e zaino'), bag.grams, bag.maxGrams)}
      {box && grid('s', box.label, box.grams, box.maxGrams)}
      {drag?.moved && <div className="drag-clone" style={{ left: drag.x, top: drag.y }}><ItemIcon item={drag.p.item} className={drag.turned ? 'turned' : ''} /></div>}
    </div>
  );
}
