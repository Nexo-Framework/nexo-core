import { DndContext, DragOverlay, PointerSensor, pointerWithin, useDraggable, useDroppable, useSensor, useSensors, type DragEndEvent } from '@dnd-kit/core';
import { ArrowRightLeft, Hand, Hourglass, Package, Trash2, Weight, Zap } from 'lucide-react';
import { memo, useEffect, useState } from 'react';
import { createPortal } from 'react-dom';
import { type ItemDef, RARITY, stackDef } from '../../lib/items';
import { fetchRpc, onNuiMessage } from '../../lib/nui';
import type { Bag, ItemStack } from '../../lib/types';
import { useUi } from '../../store/ui';
import { Shell } from '../Shell';
import { locale, tr } from '../../lib/i18n';

const HOTBAR = 5; // i primi 5 posti si usano con i tasti 1-5
const kg = (g: number) => (g / 1000).toFixed(1).replace('.', locale() === 'it-IT' ? ',' : '.');

type Side = 'b' | 's'; // borsa o contenitore, come nella richiesta inv:put
const idOf = (side: Side, i: number) => `${side}${i}`;
const parse = (id: string): [Side, number] => [id[0] as Side, Number(id.slice(1))];
const AMOUNTS = [['all', tr('Tutto')], ['half', tr('Metà')], ['one', tr('Uno')]] as const;
type Amount = (typeof AMOUNTS)[number][0];

/** Inventario (TAB), da solo o accanto a un deposito, un baule, un cruscotto. Lo spostamento si vede subito, ma la situazione vera la rimanda sempre il server. */
export default function Inventory() {
  const [bag, setBag] = useState<Bag | null>(null);
  const [selected, setSelected] = useState('');
  const [dragging, setDragging] = useState<ItemStack | null>(null);
  const [amount, setAmount] = useState<Amount>('all');
  const [error, setError] = useState('');
  const owner = useUi((s) => s.stats.name);
  const rp = useUi((s) => s.stats.mode.startsWith('rp'));
  const sensors = useSensors(useSensor(PointerSensor, { activationConstraint: { distance: 4 } }));
  const box = bag?.box ?? null;

  useEffect(() => {
    fetchRpc<Bag>('inv:get').then((r) => {
      setBag(r);
      setSelected(idOf('b', r.slots.findIndex(Boolean)));
    }).catch((e: Error) => setError(e.message));
    // Il server la manda quando un altro giocatore tocca lo stesso deposito, o quando ci si allontana e si chiude.
    return onNuiMessage<{ bag: Bag }>('bag', (m) => setBag(m.bag));
  }, []);

  const at = (id: string): ItemStack | null => {
    const [side, i] = parse(id);
    return (side === 'b' ? bag?.slots[i] : box?.slots[i]) ?? null;
  };

  const call = async (name: string, s: string, n: number, optimistic?: Bag) => {
    const previous = bag;
    setError('');
    if (optimistic) setBag(optimistic);
    try {
      setBag(await fetchRpc<Bag>(name, s, n));
    } catch (e) {
      if (optimistic) setBag((now) => (now === optimistic ? previous : now)); // se intanto e' arrivata la situazione vera, resta quella
      setError((e as Error).message);
    }
  };

  /** to = posto preciso, oppure -1: dove c'è spazio nell'altro riquadro. */
  const put = (from: string, side: Side, to: number) => {
    const item = at(from);
    if (!item || !bag) return;
    const [a, i] = parse(from);
    const count = amount === 'one' ? 1 : amount === 'half' ? Math.max(1, Math.floor(item.count / 2)) : 0;
    const target = to < 0 ? null : at(idOf(side, to));
    let optimistic: Bag | undefined;
    if (to >= 0 && (count === 0 || count === item.count) && target?.name !== item.name) {
      const mine = [...bag.slots];
      const other = box ? [...box.slots] : [];
      (a === 'b' ? mine : other)[i] = target;
      (side === 'b' ? mine : other)[to] = item;
      optimistic = { ...bag, slots: mine, box: box && { ...box, slots: other } };
    }
    if (to >= 0 && selected === from) setSelected(idOf(side, to));
    void call('inv:put', [a, i, side, to, count, item.name].join('|'), 0, optimistic);
  };

  const onDragEnd = ({ active, over }: DragEndEvent) => {
    setDragging(null);
    if (over && active.id !== over.id) put(String(active.id), ...parse(String(over.id)));
  };

  const sel = selected ? at(selected) : null;
  const [selSide, selIndex] = parse(selected || 'b-1');
  const quick = (id: string) => box && put(id, parse(id)[0] === 'b' ? 's' : 'b', -1);

  return (
    <Shell
      title={box ? tr('Sposta oggetti') : tr('Inventario')}
      subtitle={box ? tr("Trascina da un riquadro all'altro, oppure doppio clic") : owner || tr('Trascina per spostare, clic per i dettagli')}
      icon={box ? <ArrowRightLeft size={18} /> : <Package size={18} />}
      className="w-fit"
      actions={bag && !box && <div className="mr-2 w-56"><Load label={tr('Peso')} grams={bag.grams} max={bag.maxGrams} /></div>}
    >
      {!bag && !error && <p className="py-10 text-center text-sm text-slate-400">{tr('Caricamento…')}</p>}
      {bag && (
        <DndContext sensors={sensors} collisionDetection={pointerWithin} onDragStart={(e) => setDragging(at(String(e.active.id)))} onDragEnd={onDragEnd} onDragCancel={() => setDragging(null)}>
          {box ? (
            <>
              <div className="flex gap-8">
                <Panel title={owner || tr('La tua borsa')} side="b" slots={bag.slots} grams={bag.grams} max={bag.maxGrams} selected={selected} onSelect={setSelected} onQuick={quick} />
                <Panel title={box.label} side="s" slots={box.slots} grams={box.grams} max={box.maxGrams} selected={selected} onSelect={setSelected} onQuick={quick} />
              </div>
              <footer className="mt-4 flex h-11 items-center gap-4">
                <div role="group" aria-label={tr('Quanti pezzi spostare')} className="flex rounded-lg bg-black/30 p-1 text-xs">
                  {AMOUNTS.map(([id, label]) => (
                    <button key={id} aria-pressed={amount === id} onClick={() => setAmount(id)} className={`rounded-md px-3.5 py-1.5 ${amount === id ? 'bg-white/90 font-semibold text-slate-900' : 'text-slate-300 hover:text-white'}`}>{label}</button>
                  ))}
                </div>
                {sel && <p className="min-w-0 truncate text-sm font-semibold">{stackDef(sel).label} <span className="ml-1 font-normal text-slate-400">{tr('{0} {1}, {2} kg', sel.count, sel.count === 1 ? tr('pezzo') : tr('pezzi'), kg(stackDef(sel).grams * sel.count))}{sel.wear !== undefined && tr(', condizione {0}%', Math.ceil(sel.wear))}</span></p>}
                {box.temporary && <p className="ml-auto flex items-center gap-1.5 text-xs text-amber-200"><Hourglass size={13} className="shrink-0" /> {tr("Quest'auto è provvisoria: quello che lasci qui sparisce con lei")}</p>}
                {sel && !(selSide === 'b' && stackDef(sel).keep) && (
                  <button onClick={() => quick(selected)} className={`${box.temporary ? '' : 'ml-auto'} shrink-0 rounded-lg bg-emerald-500 px-5 py-2 text-xs font-semibold text-emerald-950 hover:bg-emerald-400`}>{selSide === 'b' ? tr('Metti dentro') : tr('Prendi')}</button>
                )}
              </footer>
            </>
          ) : (
            <div className="flex gap-5">
              <div className="grid grid-cols-8 content-start gap-1.5 self-start">
                {bag.slots.map((item, i) => <Slot key={i} id={idOf('b', i)} index={i} item={item} selected={selected === idOf('b', i)} onSelect={setSelected} />)}
              </div>
              <aside className="flex w-[240px] flex-col gap-3">
                <Preview item={sel} rp={rp} onUse={() => call('inv:use', '', selIndex)} onDrop={() => call('inv:drop', '', selIndex)} />
                <p className="flex items-start gap-1.5 text-xs leading-relaxed text-slate-400">
                  <Zap size={13} className="mt-0.5 shrink-0 text-amber-300" /> {tr('I primi cinque posti si usano con i tasti da 1 a 5.')}
                </p>
              </aside>
            </div>
          )}
          {/* Fuori dal pannello: l'animazione di apertura sposterebbe l'oggetto trascinato rispetto al mouse. */}
          {createPortal(<DragOverlay dropAnimation={null}>{dragging && <SlotFace item={dragging} index={-1} />}</DragOverlay>, document.body)}
        </DndContext>
      )}
      {error && <p role="status" className="mt-3 rounded-lg border border-rose-500/30 bg-rose-500/10 px-3 py-2 text-xs text-rose-200">{error}</p>}
    </Shell>
  );
}

function Load({ label, grams, max }: { label: string; grams: number; max: number }) {
  const pct = Math.min(1, grams / max);
  return (
    <>
      <div className="mb-1 flex items-center justify-between gap-3 text-[11px] text-slate-400">
        <span className="flex min-w-0 items-center gap-1"><Weight size={12} className="shrink-0" /> <span className="truncate">{label}</span></span>
        <span className="shrink-0 font-mono tabular-nums text-slate-200">{kg(grams)} <span className="text-slate-400">{tr('/ {0} kg', kg(max))}</span></span>
      </div>
      <div className="h-1.5 overflow-hidden rounded-full bg-white/10">
        <div className={`hud-bar h-full w-full rounded-full ${pct > 0.85 ? 'bg-amber-400' : 'bg-emerald-400'}`} style={{ transform: `scaleX(${pct})` }} />
      </div>
    </>
  );
}

function Panel({ title, side, slots, grams, max, selected, onSelect, onQuick }: { title: string; side: Side; slots: (ItemStack | null)[]; grams: number; max: number; selected: string; onSelect: (id: string) => void; onQuick: (id: string) => void }) {
  return (
    <section className="w-[438px]">
      <h2 className="mb-2 truncate text-base font-semibold tracking-tight">{title}</h2>
      <Load label={tr('Peso')} grams={grams} max={max} />
      <div className="mt-3 grid max-h-[426px] grid-cols-6 content-start gap-1.5 overflow-y-auto pr-1">
        {slots.map((item, i) => <Slot key={i} id={idOf(side, i)} index={side === 'b' ? i : -1} item={item} selected={selected === idOf(side, i)} onSelect={onSelect} onQuick={onQuick} />)}
      </div>
    </section>
  );
}

const Slot = memo(function Slot({ id, index, item, selected, onSelect, onQuick }: { id: string; index: number; item: ItemStack | null; selected: boolean; onSelect: (id: string) => void; onQuick?: (id: string) => void }) {
  const { setNodeRef: dropRef, isOver } = useDroppable({ id });
  const { setNodeRef: dragRef, attributes, listeners, isDragging } = useDraggable({ id, disabled: !item });
  return (
    <div ref={dropRef} onClick={() => item && onSelect(id)} onDoubleClick={() => item && onQuick?.(id)} className="h-[66px] w-[66px]">
      <div ref={dragRef} {...attributes} {...listeners} className={`${item ? 'cursor-grab' : ''} ${isDragging ? 'opacity-25' : ''}`}>
        <SlotFace item={item} index={index} selected={selected} over={isOver} />
      </div>
    </div>
  );
});

/** Immagine da ench_nui/oggetti/ per gli oggetti di altri script; se il file non c'è, l'icona. */
function ItemIcon({ item, def, size, className }: { item: ItemStack; def: ItemDef; size: number; className: string }) {
  const [missing, setMissing] = useState('');
  if (!item.image || missing === item.image) return <def.icon size={size} strokeWidth={1.75} className={className} />;
  return <img src={`../oggetti/${encodeURIComponent(item.image)}`} alt="" draggable={false} onError={() => setMissing(item.image!)} className="object-contain" style={{ width: size * 1.6, height: size * 1.6 }} />;
}

const wearColor = (w: number) => (w > 50 ? 'bg-emerald-400' : w > 20 ? 'bg-amber-400' : 'bg-rose-500');

function SlotFace({ item, index, selected = false, over = false }: { item: ItemStack | null; index: number; selected?: boolean; over?: boolean }) {
  const def = item && stackDef(item);
  const rar = def && RARITY[def.rarity];
  const ring = over ? 'border-emerald-400/70 bg-emerald-400/10' : selected ? 'border-emerald-400' : rar ? rar.border : 'border-white/[0.06]';
  return (
    <div className={`relative flex font-sans text-slate-100 h-[66px] w-[66px] items-center justify-center rounded-xl border ${ring} ${rar ? `bg-gradient-to-t ${rar.bg} to-white/[0.03]` : 'bg-black/20'}`}>
      {index >= 0 && index < HOTBAR && <span className="absolute left-1.5 top-1 font-mono text-[10px] text-amber-300">{index + 1}</span>}
      {item && def && (
        <>
          {item.count > 1 && <span className="absolute bottom-1 right-1.5 font-mono text-[11px] font-semibold">x{item.count}</span>}
          <ItemIcon item={item} def={def} size={24} className={rar!.text} />
          {item.wear !== undefined && (
            <span className="absolute inset-x-2 bottom-1.5 h-1 overflow-hidden rounded-full bg-black/50">
              <span className={`block h-full ${wearColor(item.wear)}`} style={{ width: `${item.wear}%` }} />
            </span>
          )}
        </>
      )}
    </div>
  );
}

function Preview({ item, rp, onUse, onDrop }: { item: ItemStack | null; rp: boolean; onUse: () => void; onDrop: () => void }) {
  const [confirm, setConfirm] = useState(false);
  useEffect(() => setConfirm(false), [item]);
  if (!item) {
    return (
      <div className="flex h-[260px] flex-col items-center justify-center rounded-xl border border-dashed border-white/10 text-xs text-slate-400">
        <Hand size={20} className="mb-2" /> {tr('Seleziona un oggetto')}
      </div>
    );
  }
  const def = stackDef(item);
  const rar = RARITY[def.rarity];
  return (
    <div className={`overflow-hidden rounded-xl border bg-gradient-to-b ${rar.bg} to-transparent ${rar.border}`}>
      <div className="flex h-24 items-center justify-center"><ItemIcon item={item} def={def} size={42} className={rar.text} /></div>
      <div className="bg-black/25 p-3">
        <div className="flex items-center justify-between">
          <h3 className="text-sm font-semibold">{def.label}</h3>
          <span className={`rounded-full border px-2 py-0.5 text-[10px] font-medium ${rar.pill}`}>{rar.label}</span>
        </div>
        <p className="mt-1.5 text-xs leading-relaxed text-slate-300">{def.description}</p>
        <p className="mt-2 text-xs text-slate-400">{def.category}, <span className="tabular-nums">{tr('{0} {1}, {2} kg', item.count, item.count === 1 ? tr('pezzo') : tr('pezzi'), kg(def.grams * item.count))}</span></p>
        {item.wear !== undefined && (
          <div className="mt-2.5 text-xs text-slate-300">
            <div className="mb-1 flex justify-between"><span>{item.wear > 0 ? tr('Condizione') : tr('Rotta: usa un kit di riparazione')}</span><span className="tabular-nums">{Math.ceil(item.wear)}%</span></div>
            <div className="h-1.5 overflow-hidden rounded-full bg-black/40"><div className={`h-full ${wearColor(item.wear)}`} style={{ width: `${item.wear}%` }} /></div>
          </div>
        )}
        <div className="mt-3 flex gap-2">
          <button onClick={onUse} disabled={!def.usable || item.wear === 0 || (def.rpOnly && !rp)} className="flex-1 rounded-lg bg-emerald-500 py-1.5 text-xs font-semibold text-emerald-950 enabled:hover:bg-emerald-400 disabled:bg-white/10 disabled:text-slate-400">{def.rpOnly && !rp ? tr("Solo nell'RP") : def.rpOnly ? tr('Impugna') : tr('Usa')}</button>
          {!def.keep && (
            <button onClick={() => (confirm ? onDrop() : setConfirm(true))} className="flex items-center gap-1.5 rounded-lg border border-rose-500/30 bg-rose-500/10 px-3 text-xs text-rose-300 hover:bg-rose-500/20">
              <Trash2 size={13} /> {confirm ? tr('Butta tutto?') : tr('Butta')}
            </button>
          )}
        </div>
      </div>
    </div>
  );
}
