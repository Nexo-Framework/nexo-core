import { type CollisionDetection, DndContext, DragOverlay, PointerSensor, pointerWithin, useDraggable, useDroppable, useSensor, useSensors, type DragEndEvent } from '@dnd-kit/core';
import { Backpack, FlaskConical, Hand, Hourglass, LayoutGrid, List, Package, Search, Tags, X } from 'lucide-react';
import { memo, useEffect, useMemo, useRef, useState, type MouseEvent } from 'react';
import { createPortal } from 'react-dom';
import { type ItemDef, stackDef } from '../../lib/items';
import { fetchNui, fetchRpc, onNuiMessage } from '../../lib/nui';
import type { Bag, ItemStack } from '../../lib/types';
import { closeMenu, useUi } from '../../store/ui';
import { tr } from '../../lib/i18n';
import { Frame, ofMax } from './Frame';
import { GiveDialog } from './GiveDialog';
import { GridView } from './GridView';
import { LabBar } from './LabBar';
import { Bar, catClass, ItemIcon, TileFace, wearClass } from './parts';
import { type Cat, catOf, CATS, entries, GEAR, GEAR_SLOTS, gearOf, inGear, kg, POCKETS, type Ref, type Side, weightOf } from './rules';
import './inventory.css';

const VIEWS = [['slots', tr('Inventario'), LayoutGrid], ['grid', tr('Griglia'), Backpack], ['list', tr('Elenco'), List], ['tags', tr('Etichette'), Tags]] as const;
type View = (typeof VIEWS)[number][0];
const VIEW_KEY = 'nexo-borsa-vista';
const same = (a: Ref | null, b: Ref) => a?.side === b.side && a.i === b.i;
const idOf = (r: Ref) => `${r.side}${r.i}`;
const parse = (id: string): Ref => ({ side: id[0] as Side, i: Number(id.slice(1)) });

interface Action { id: string; label: string; run: () => void; kind?: 'primary' | 'danger'; off?: boolean }

/** Inventario (TAB) con la grafica e i modi di ENCH 2, da solo o accanto a un deposito, un baule, un cruscotto. Ogni mossa la decide il server. */
export default function Inventory() { return <Screen />; }

function Screen({ lab = false }: { lab?: boolean }) {
  const [bag, setBag] = useState<Bag | null>(null);
  const [view, setView] = useState<View>(() => { const v = localStorage.getItem(VIEW_KEY); return VIEWS.some((x) => x[0] === v) ? (v as View) : 'slots'; });
  const [selected, setSelected] = useState<Ref | null>(null);
  const [qty, setQty] = useState(0); // 0 = tutto
  const [dragging, setDragging] = useState<ItemStack | null>(null);
  const [menu, setMenu] = useState<{ ref: Ref; x: number; y: number } | null>(null);
  const [giving, setGiving] = useState<{ first: number | null } | null>(null);
  const [confirm, setConfirm] = useState(false);
  const [error, setError] = useState('');
  const [query, setQuery] = useState('');
  const [cat, setCat] = useState<Cat | ''>('');
  const owner = useUi((s) => s.stats.name);
  const mode = useUi((s) => s.stats.mode);
  const rp = mode.startsWith('rp');
  const sensors = useSensors(useSensor(PointerSensor, { activationConstraint: { distance: 4 } }));
  const shift = useRef(false);
  const box = bag?.box ?? null;
  const [first, setFirst] = useState(-1); // oggetto da scoprire scelto con un clic, prima degli altri

  useEffect(() => {
    fetchRpc<Bag>(lab ? 'lab:get' : 'inv:get').then(setBag).catch((e: Error) => setError(e.message));
    // Il server la manda quando un altro giocatore tocca lo stesso deposito, quando ti danno qualcosa, o quando ci si allontana.
    if (!lab) return onNuiMessage<{ bag: Bag }>('bag', (m) => setBag(m.bag));
  }, [lab]);
  useEffect(() => {
    const key = (e: KeyboardEvent) => { shift.current = e.shiftKey; };
    window.addEventListener('keydown', key); window.addEventListener('keyup', key);
    return () => { window.removeEventListener('keydown', key); window.removeEventListener('keyup', key); };
  }, []);
  useEffect(() => { if (!error) return; const t = setTimeout(() => setError(''), 4500); return () => clearTimeout(t); }, [error]);
  useEffect(() => { setQty(0); setConfirm(false); }, [selected]);

  // Scoperta graduale: un oggetto alla volta. I tempi li controlla il server, qui si aspetta e si chiede.
  const looking = !box ? -1 : box.slots[first]?.hidden ? first : box.slots.findIndex((x) => x?.hidden);
  const lookMs = looking < 0 ? 0 : box!.slots[looking]!.hidden!;
  useEffect(() => {
    if (looking < 0) return;
    const t = setTimeout(() => void fetchRpc<Bag>(lab ? 'lab:exam' : 'inv:exam', '', looking).then(setBag).catch(() => undefined), lookMs);
    return () => clearTimeout(t);
  }, [looking, lookMs, bag, lab]);

  const list = useMemo(() => (bag ? entries(bag) : []), [bag]);
  const shown = useMemo(() => {
    const q = query.trim().toLowerCase();
    return list.filter((e) => (!cat || e.cat === cat) && (!q || e.def.label.toLowerCase().includes(q) || e.def.category.toLowerCase().includes(q)));
  }, [list, query, cat]);

  if (!bag) return <div className="inv" data-mode={mode}><p className="inv-wait">{error || tr('Caricamento…')}</p></div>;

  const at = (r: Ref): ItemStack | null => { const x = (r.side === 'b' ? bag.slots[r.i] : box?.slots[r.i]) ?? null; return x?.hidden ? null : x; };
  const pick = (v: View) => { setView(v); try { localStorage.setItem(VIEW_KEY, v); } catch { /* resta per questa volta */ } };

  const call = async (name: string, s = '', n = 0, optimistic?: Bag): Promise<Bag | null> => {
    const previous = bag;
    setError('');
    if (optimistic) setBag(optimistic);
    try {
      const now = await fetchRpc<Bag>(lab ? name.replace('inv:', 'lab:') : name, s, n);
      setBag(now);
      return now;
    } catch (e) {
      if (optimistic) setBag((now) => (now === optimistic ? previous : now)); // se intanto e' arrivata la situazione vera, resta quella
      setError((e as Error).message);
      return null;
    }
  };

  /** to = posto preciso, oppure -1: dove c'è spazio nell'altro riquadro. count 0 = tutto. */
  const put = (from: Ref, side: Side, to: number, count = 0): Promise<Bag | null> => {
    const item = at(from);
    if (!item) return Promise.resolve(null);
    const there = to < 0 ? null : at({ side, i: to });
    let optimistic: Bag | undefined;
    if (to >= 0 && (count === 0 || count >= item.count) && there?.name !== item.name && !(side === 's' && box?.slots[to]?.hidden) && !(side === 'b' && to < POCKETS && bag.pocketGrams) && !(side === 'b' && to >= GEAR && gearOf(item.name) !== to - GEAR)) {
      const mine = [...bag.slots], other = box ? [...box.slots] : [];
      (from.side === 'b' ? mine : other)[from.i] = there;
      (side === 'b' ? mine : other)[to] = item;
      optimistic = { ...bag, slots: mine, box: box && { ...box, slots: other } };
    }
    if (to >= 0 && same(selected, from)) setSelected({ side, i: to });
    return call('inv:put', [from.side, from.i, side, to, count, item.name].join('|'), 0, optimistic);
  };
  /** Primo posto adatto nella borsa: prima un mucchio uguale con spazio, poi un posto libero. */
  const room = (name: string, from: number, to: number, stack = true) => {
    const max = bag.slots.slice(from, to);
    const like = stack ? max.findIndex((x) => x?.name === name && x.wear === undefined) : -1;
    return like >= 0 ? from + like : max.findIndex((x) => !x) < 0 ? -1 : from + max.findIndex((x) => !x);
  };
  const into = (from: Ref, a: number, b: number, count: number, what: string) => { const to = room(at(from)!.name, a, b); if (to < 0) setError(tr('{0}: non c\'è posto', what)); else void put(from, 'b', to, count); };
  const toPockets = (r: Ref, n = 0) => into(r, 0, POCKETS, n, tr('Tasche'));
  const toPack = (r: Ref, n = 0) => into(r, POCKETS, GEAR, n, tr('Zaino'));
  /** Ctrl + clic o doppio clic: nell'altro riquadro, oppure tra tasche e zaino. */
  const quick = (r: Ref) => { if (!at(r)) return; if (box) void put(r, r.side === 'b' ? 's' : 'b', -1); else if (r.i < POCKETS || r.i >= GEAR) toPack(r); else toPockets(r); };
  const split = (r: Ref) => {
    const item = at(r)!, half = Math.floor(item.count / 2);
    const to = r.side === 'b' ? room(item.name, POCKETS, GEAR, false) : box!.slots.findIndex((x) => !x);
    if (to < 0) setError(tr('Serve un posto libero per dividere')); else void put(r, r.side, to, half);
  };

  const actions = (r: Ref, n: number): Action[] => {
    const item = at(r);
    if (!item) return [];
    const def = stackDef(item), out: Action[] = [], role = gearOf(item.name);
    if (r.side === 'b') {
      if (def.usable && !lab) out.push({ id: 'use', kind: 'primary', off: item.wear === 0 || (def.rpOnly && !rp), label: def.rpOnly && !rp ? tr("Solo nell'RP") : def.rpOnly && def.category === tr('Arma') ? tr('Impugna') : tr('Usa'),
        run: () => void call('inv:use', '', r.i).then((ok) => { if (ok) closeMenu(); }) }); // lascia vedere l'animazione
      if (bag.give && !def.keep) out.push(bag.give === 'hand'
        ? { id: 'give', label: tr('Dai: prendilo in mano'), kind: def.usable ? undefined : 'primary', off: !!bag.hand, run: () => void call('inv:hand', `${r.i}|${n}|${item.name}`).then((ok) => { if (ok) closeMenu(); }) }
        : { id: 'give', label: tr('Dai a qualcuno'), kind: def.usable ? undefined : 'primary', run: () => setGiving({ first: r.i }) });
      if (role >= 0 && !inGear(r)) out.push({ id: 'wear', label: tr('Metti in Equipaggiamento'), run: () => void put(r, 'b', GEAR + role) });
    }
    if (item.count > 1) out.push({ id: 'split', label: tr('Dividi a metà'), run: () => split(r) });
    if (r.side === 's') out.push({ id: 'take', kind: 'primary', label: tr('Prendi'), run: () => void put(r, 'b', -1, n) });
    else {
      if (box && !def.keep) out.push({ id: 'box', label: tr('Metti in {0}', box.label), run: () => void put(r, 's', -1, n) });
      if (r.i >= POCKETS) out.push({ id: 'pockets', label: tr('Metti nelle Tasche'), run: () => toPockets(r, n) });
      if (r.i < POCKETS || inGear(r)) out.push({ id: 'pack', label: tr('Metti nello Zaino'), run: () => toPack(r, n) });
      if (!def.keep && !lab) out.push(bag.ground
        ? { id: 'drop', kind: 'danger', label: tr('Getta a terra'), run: () => void call('inv:drop', String(n), r.i) }
        : { id: 'drop', kind: 'danger', label: confirm ? tr('Sicuro? Sparisce per sempre') : tr('Butta'), run: () => { if (confirm) { setConfirm(false); void call('inv:drop', String(n), r.i); } else { setSelected(r); setTimeout(() => setConfirm(true)); } } });
    }
    return out;
  };

  const select = (r: Ref, e?: MouseEvent) => { if (r.side === 's' && box?.slots[r.i]?.hidden) setFirst(r.i); if (!at(r)) return; if (e?.ctrlKey) quick(r); else setSelected(r); };
  const openMenu = (r: Ref, x: number, y: number) => { if (at(r)) { setSelected(r); setMenu({ ref: r, x: Math.min(x, innerWidth - 260), y: Math.min(y, innerHeight - 330) }); } };
  const onDragEnd = ({ active, over }: DragEndEvent) => {
    setDragging(null);
    if (!over || active.id === over.id) return;
    const from = parse(String(active.id)), to = parse(String(over.id)), item = at(from);
    if (item) void put(from, to.side, to.i, shift.current && item.count > 1 ? Math.floor(item.count / 2) : 0);
  };

  const tile = (r: Ref, extra?: { key?: number; hint?: string }) => <Tile key={idOf(r)} id={idOf(r)} item={(r.side === 'b' ? bag.slots[r.i] : box?.slots[r.i]) ?? null} looking={r.side === 's' && r.i === looking} on={same(selected, r)} num={extra?.key} hint={extra?.hint} onSelect={select} onQuick={quick} onMenu={openMenu} />;
  const sel = selected ? at(selected) : null;
  const pockets = bag.slots.slice(0, POCKETS), pack = bag.slots.slice(POCKETS, GEAR);
  const used = (l: (ItemStack | null)[]) => tr('{0} di {1}', l.filter(Boolean).length, l.length);

  return (
    <div className="inv" data-mode={mode} onClick={() => setMenu(null)}>
      <header className="topbar">
        <div className="brand"><span className="brand-mark"><Backpack /></span><div><h1>{lab ? tr('Laboratorio inventario') : tr('Inventario')}</h1><p>{lab ? tr('Prove della lobby') : owner ? tr('Zaino di {0}', owner) : tr('Il tuo zaino')}</p></div></div>
        <nav className="view-switch">{VIEWS.map(([id, label, Icon]) => <button key={id} className={view === id ? 'active' : ''} aria-pressed={view === id} onClick={() => pick(id)}><Icon />{label}</button>)}</nav>
        <div className="topbar-right">
          {mode === 'lobby' && !lab && <button className="close-btn" onClick={() => void fetchNui('openMenu', { menu: 'lab' })}><FlaskConical size={15} />{tr('Laboratorio')}</button>}
          {bag.give === 'many' && <button className="close-btn give-open" onClick={() => setGiving({ first: selected?.side === 'b' ? selected.i : null })}><Hand size={15} />{tr('Dai oggetti')}</button>}
          <div className="total-weight"><div className="tw-row"><span>{tr('Peso addosso')}</span><b>{kg(bag.grams)} / {kg(bag.maxGrams)} kg</b></div><Bar grams={bag.grams} max={bag.maxGrams} /></div>
          <button className="close-btn" onClick={closeMenu}><kbd>TAB</kbd>{tr('Chiudi')}</button>
        </div>
      </header>

      {bag.lab && <LabBar lab={bag.lab} call={call} />}
      {bag.hand && (
        <div className="hand-strip"><ItemIcon item={bag.hand} /><span>{tr('In mano: {0}', stackDef(bag.hand).label)}{bag.hand.count > 1 ? ` x${bag.hand.count}` : ''}</span>
          <button className="mini-btn primary" onClick={() => void call('inv:store', '', 0)}>{tr("Metti nell'inventario")}</button><button className="mini-btn" onClick={() => void call('inv:store', '', 1)}>{tr('Posa a terra')}</button></div>
      )}
      {(view === 'list' || view === 'tags') && (
        <div className="toolbar">
          <label className="search-box"><Search /><input value={query} onChange={(e) => setQuery(e.target.value)} placeholder={tr('Cerca un oggetto…')} /></label>
          <div className="filters">{([['', tr('Tutto')], ...CATS] as [Cat | '', string][]).map(([id, label]) => <button key={id} className={cat === id ? 'active' : ''} aria-pressed={cat === id} onClick={() => setCat(id)}>{label}</button>)}</div>
        </div>
      )}

      <div className="app-body">
        <main className="view-root">
          {view === 'slots' && (
            <DndContext sensors={sensors} collisionDetection={topmost} onDragStart={(e) => { setMenu(null); setDragging(at(parse(String(e.active.id)))); }} onDragEnd={onDragEnd} onDragCancel={() => setDragging(null)}>
              <div className={`inv-columns ${box ? 'with-stash' : ''}`}>
                <div className="inv-col">
                  <Block title={tr('Equipaggiamento')} count={used(bag.slots.slice(GEAR))} cols={2}>{GEAR_SLOTS.map((g, i) => tile({ side: 'b', i: GEAR + i }, { hint: g.label }))}</Block>
                  <Block title={tr('Tasche')} count={used(pockets)} cols={2} grams={weightOf(pockets)} max={bag.pocketGrams || undefined} fill={bag.pocketGrams ? weightOf(pockets) : undefined}>{pockets.map((_, i) => tile({ side: 'b', i }, { key: i + 1 }))}</Block>
                </div>
                <Block id="zaino" title={tr('Zaino')} count={used(pack)} cols={6} grams={weightOf(pack)} max={bag.maxGrams} fill={bag.grams} onSort={() => void call('inv:sort', '', 0)}>{pack.map((_, i) => tile({ side: 'b', i: POCKETS + i }))}</Block>
                {box && <Block id="contenitore" title={box.label} count={used(box.slots)} cols={5} grams={box.grams} max={box.maxGrams} fill={box.grams} onSort={() => void call('inv:sort', '', 1)} note={box.temporary ? tr("Quest'auto è provvisoria: quello che lasci qui sparisce con lei") : ''}>{box.slots.map((_, i) => tile({ side: 's', i }))}</Block>}
              </div>
              {createPortal(<DragOverlay dropAnimation={null}>{dragging && <div className="inv-drag"><ItemIcon item={dragging} /></div>}</DragOverlay>, document.body)}
            </DndContext>
          )}
          {view === 'grid' && <GridView bag={bag} looking={looking} selected={selected} onSelect={(r) => select(r)} onMenu={openMenu} put={put} />}
          {view === 'list' && shown.length > 0 && (
            <div className="table-wrap"><table className="inv-table">
              <thead><tr>{[tr('Oggetto'), tr('Categoria'), tr('Dove'), tr('Quantità'), tr('Peso'), ''].map((h, i) => <th key={i}>{h}</th>)}</tr></thead>
              <tbody>{shown.map((e) => {
                const a = actions(e, 0)[0];
                return (
                  <tr key={idOf(e)} className={`c-${e.cat} ${same(selected, e) ? 'selected' : ''}`} onClick={(ev) => select(e, ev)} onDoubleClick={() => quick(e)} onContextMenu={(ev) => { ev.preventDefault(); openMenu(e, ev.clientX, ev.clientY); }}>
                    <td><div className="cell-item"><ItemIcon item={e.item} def={e.def} className="cell-icon" />{e.def.label}</div></td><td><span className="cat-badge">{e.def.category}</span></td><td>{e.where}</td>
                    <td className="cell-mono">{e.item.count}</td><td className="cell-mono">{kg(e.def.grams * e.item.count)} kg</td>
                    <td>{a && !a.off && a.kind !== 'danger' && <button className={`mini-btn ${a.kind ?? ''}`} onClick={(ev) => { ev.stopPropagation(); a.run(); }}>{a.label}</button>}</td>
                  </tr>
                );
              })}</tbody>
            </table></div>
          )}
          {view === 'tags' && <div className="tag-cloud">{shown.map((e) => (
            <button key={idOf(e)} className={`tag-pill c-${e.cat} ${same(selected, e) ? 'selected' : ''}`} onClick={(ev) => select(e, ev)} onContextMenu={(ev) => { ev.preventDefault(); openMenu(e, ev.clientX, ev.clientY); }}>
              <ItemIcon item={e.item} def={e.def} className="tag-icon" />{e.def.label}{e.item.count > 1 && <span className="tag-amt">×{e.item.count}</span>}<span className="tag-container">{e.where}</span>
            </button>
          ))}</div>}
          {(view === 'list' || view === 'tags') && shown.length === 0 && <div className="empty-state"><strong>{tr('Nessun oggetto')}</strong>{tr('Cambia ricerca o categoria.')}</div>}
        </main>
        <Detail item={sel} where={selected ? list.find((e) => same(selected, e))?.where ?? '' : ''} grid={view === 'grid'} qty={qty} setQty={setQty} actions={sel && selected ? actions(selected, qty) : []} onClose={() => setSelected(null)} />
      </div>

      {menu && at(menu.ref) && (
        <div className="ctx" style={{ left: menu.x, top: menu.y }} onClick={(e) => e.stopPropagation()} onContextMenu={(e) => e.preventDefault()}>
          <b>{stackDef(at(menu.ref)!).label}</b>
          {actions(menu.ref, 0).map((a) => <button key={a.id} disabled={a.off} className={a.kind ?? ''} onClick={() => { a.run(); if (a.id !== 'drop' || bag.ground || confirm) setMenu(null); }}>{a.label}</button>)}
        </div>
      )}
      {giving && <GiveDialog bag={bag} first={giving.first} onClose={() => setGiving(null)} onDone={(b) => { setBag(b); setGiving(null); setSelected(null); }} />}
      {error && <p role="status" className="inv-toast">{error}</p>}
    </div>
  );
}

/** Il posto sotto al puntatore, quello davanti: una finestra staccata copre i posti che ha dietro. */
const topmost: CollisionDetection = (args) => {
  const p = args.pointerCoordinates;
  const id = p && document.elementsFromPoint(p.x, p.y).map((e) => e.closest('[data-slot],[data-frame]')).find(Boolean)?.getAttribute('data-slot');
  return id ? pointerWithin(args).filter((c) => c.id === id) : [];
};

/** Apre l'inventario con la borsa e la cassa finte del laboratorio. */
export function Lab() { return <Screen lab />; }

function Block({ id, title, count, cols, grams, max, fill, onSort, note, children }: { id?: string; title: string; count: string; cols: number; grams?: number; max?: number; fill?: number; onSort?: () => void; note?: string; children: React.ReactNode }) {
  return (
    <Frame id={id} title={title} count={count} onSort={onSort} weight={grams === undefined ? undefined : ofMax(grams, fill === grams ? max : undefined)} grams={fill} max={max} extra={note && <p className="box-note"><Hourglass size={13} />{note}</p>}>
      <div className="slot-grid" style={{ '--cols': cols } as React.CSSProperties}>{children}</div>
    </Frame>
  );
}

interface TileProps { id: string; item: ItemStack | null; looking?: boolean; on: boolean; num?: number; hint?: string; onSelect: (r: Ref, e: MouseEvent) => void; onQuick: (r: Ref) => void; onMenu: (r: Ref, x: number, y: number) => void }
const Tile = memo(function Tile({ id, item, looking, on, num, hint, onSelect, onQuick, onMenu }: TileProps) {
  const { setNodeRef: dropRef, isOver } = useDroppable({ id });
  const { setNodeRef: dragRef, attributes, listeners, isDragging } = useDraggable({ id, disabled: !item || !!item.hidden });
  const me = parse(id);
  return (
    <button type="button" data-slot={id} ref={(el) => { dropRef(el); dragRef(el); }} {...attributes} {...listeners} tabIndex={item ? 0 : -1}
      className={`slot-tile ${item ? `${item.hidden ? 'unseen-tile' : 'occupied'} ${catClass(item)}` : 'empty'} ${on && item ? 'selected' : ''} ${isOver ? 'drag-over' : ''} ${isDragging ? 'dragging' : ''}`}
      onClick={(e) => onSelect(me, e)} onDoubleClick={() => onQuick(me)} onContextMenu={(e) => { e.preventDefault(); onMenu(me, e.clientX, e.clientY); }}>
      {num !== undefined && <span className="slot-key">{num}</span>}
      {item ? <TileFace item={item} looking={looking} /> : hint && <span className="slot-label">{hint}</span>}
    </button>
  );
});

const HELP: [string, string][] = [[tr('Azioni'), tr('Clic destro')], [tr('Dividi a metà'), tr('Shift + trascina')], [tr('Sposta subito'), tr('Ctrl + clic')], [tr('Usa dalle Tasche'), '1 - 6'], [tr('Ruota rapida'), tr('Tieni G')]];

function Detail({ item, where, grid, qty, setQty, actions, onClose }: { item: ItemStack | null; where: string; grid: boolean; qty: number; setQty: (n: number) => void; actions: Action[]; onClose: () => void }) {
  if (!item) {
    return (
      <aside className="detail-panel">
        <div className="detail-title"><h3>{tr('Comandi rapidi')}</h3><p>{tr('Scegli un oggetto per vedere la sua scheda.')}</p></div>
        <ul className="shortcuts">{[...HELP, ...(grid ? [[tr('Ruota mentre trascini'), 'R'] as [string, string]] : [])].map(([a, b]) => <li key={a}>{a}<kbd>{b}</kbd></li>)}</ul>
        <Package className="detail-empty" strokeWidth={1} />
      </aside>
    );
  }
  const def: ItemDef = stackDef(item), n = qty === 0 ? item.count : Math.min(qty, item.count);
  return (
    <aside className={`detail-panel c-${catOf(def)}`}>
      <div className="detail-hero"><ItemIcon item={item} def={def} /><button className="detail-close" onClick={onClose} aria-label={tr('Chiudi')}><X /></button></div>
      <div className="detail-title"><h3>{def.label}</h3><span className="cat-badge">{def.category}</span><p>{where}</p></div>
      {def.description && <p className="detail-desc">{def.description}</p>}
      <div className="detail-rows">
        <div><span>{tr('Quantità')}</span><b>{item.count}</b></div>
        <div><span>{tr('Peso')}</span><b>{kg(def.grams * item.count)} kg</b></div>
        {item.wear !== undefined && <div><span>{item.wear > 0 ? tr('Condizione') : tr('Rotta: usa un kit di riparazione')}</span><b className={wearClass(item.wear)}>{Math.ceil(item.wear)}%</b></div>}
      </div>
      <div className="detail-actions">
        {item.count > 1 && (
          <div className="qty-row"><span>{tr('Pezzi da spostare o dare')}</span>
            <span className="qty"><button onClick={() => setQty(Math.max(1, n - 1))}>−</button><b>{n}<small>/{item.count}</small></b><button onClick={() => setQty(n + 1 >= item.count ? 0 : n + 1)}>+</button></span></div>
        )}
        {actions.map((a) => <button key={a.id} disabled={a.off} className={`action-btn ${a.kind ?? ''}`} onClick={a.run}>{a.label}</button>)}
      </div>
    </aside>
  );
}
