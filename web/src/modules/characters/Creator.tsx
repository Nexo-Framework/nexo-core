import { ChevronLeft, ChevronRight, Dices, Redo2, Undo2 } from 'lucide-react';
import { useEffect, useMemo, useRef, useState } from 'react';
import { fetchNui, fetchRpc } from '../../lib/nui';
import { ACCESSORIES, bodiesFor, CLOTHES, FACE_GROUPS, hasAccessories, L, OUTFIT, overlayAt, OVERLAYS, PARENTS, parseLook, randomAccessories, randomLook, randomOutfit, randomVariants, sameModels, undressed, withBody, withoutAccessories, type Look } from '../../lib/look';
import type { CharList } from '../../lib/types';
import { useUi } from '../../store/ui';
import { tr } from '../../lib/i18n';
import { FaceHandles } from './FaceHandles';
import { TattooTab } from './TattooTab';

/** "Modifica aspetto" dal telefono: stesso pannello, senza nome. Con /skin (menu "skin") si rifa' tutto il personaggio. */
export default function Creator() {
  const menu = useUi((s) => s.menu);
  const [list, setList] = useState<CharList | null>(null);
  const [error, setError] = useState('');
  useEffect(() => {
    fetchRpc<CharList>('char:list').then(setList).catch((e: Error) => setError(e.message));
  }, []);
  if (list?.look) return <CreatorPanel key={menu ?? ''} list={list} slot={-1} initial={list.look} skin={menu === 'skin'} initialFirst={list.first ?? ''} initialLast={list.last ?? ''} onCancel={() => void fetchRpc('char:look').catch(() => undefined)} />;
  return <p className="fixed right-8 top-8 font-sans text-sm text-rose-200">{error}</p>;
}

type Tab = 'chi' | 'viso' | 'capelli' | 'pelle' | 'vestiti' | 'tatuaggi';
const CAMERA: Record<Tab, string> = { chi: 'body', viso: 'face', capelli: 'face', pelle: 'face', vestiti: 'body', tatuaggi: 'body' };
const aim = (part: string) => void fetchNui('camera', { part }).catch(() => undefined);

const SMALL = 'rounded-lg bg-white/10 py-1.5 enabled:hover:bg-white/20 disabled:opacity-35';

interface Props { list: CharList; slot: number; initial?: string; onCancel?: () => void; skin?: boolean; initialFirst?: string; initialLast?: string }

export function CreatorPanel({ list, slot, initial, onCancel, skin = false, initialFirst = '', initialLast = '' }: Props) {
  const editing = initial !== undefined;
  const full = skin && editing; // /skin: si rifa' il personaggio come alla creazione, ma restano soldi, oggetti e progressi
  const [look, setLook] = useState<Look>(() => parseLook(initial ?? list.maleLook));
  const [past, setPast] = useState<Look[]>([]);
  const [future, setFuture] = useState<Look[]>([]);
  const [tab, setTab] = useState<Tab>(editing && !full ? 'viso' : 'chi');
  const [first, setFirst] = useState(full ? initialFirst : '');
  const [last, setLast] = useState(full ? initialLast : '');
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);
  const max = useUi((s) => s.lookMax);
  const found = useUi((s) => s.bodies);
  const bodies = useMemo(() => bodiesFor(look[L.sex], found), [look, found]);

  // Al gioco arriva al massimo un aggiornamento ogni 60 ms, sempre con l'ultimo valore.
  // Tatuaggi e segni sul corpo si vedono solo senza vestiti: si tolgono per finta, l'aspetto da salvare resta "look".
  const [bare, setBare] = useState(false);
  const shown = useMemo(() => (bare ? undressed(look) : look), [bare, look]);
  const latest = useRef(shown);
  const timer = useRef(0);
  useEffect(() => {
    latest.current = shown;
    if (timer.current) return;
    timer.current = window.setTimeout(() => {
      timer.current = 0;
      fetchNui('look', { look: latest.current.join(',') }).catch(() => undefined);
    }, 60);
  }, [shown]);
  useEffect(() => { aim(CAMERA[tab]); setBare(tab === 'tatuaggi'); }, [tab]);

  // Un trascinamento intero conta come una modifica sola per "Annulla".
  const lastEdit = useRef({ i: -1, t: 0 });
  const change = (i: number, value: number, also?: [number, number]) => {
    const now = Date.now();
    setColors([]);
    setFuture([]);
    if (lastEdit.current.i !== i || now - lastEdit.current.t > 700) setPast((p) => [...p.slice(-29), look]);
    lastEdit.current = { i, t: now };
    setLook((v) => {
      const n = [...v];
      n[i] = value;
      if (also) n[also[0]] = also[1];
      return n;
    });
  };
  const replace = (v: Look) => {
    setPast((p) => [...p.slice(-29), look]);
    setFuture([]);
    setLook(v);
  };
  const undo = () => {
    const prev = past[past.length - 1];
    if (!prev) return;
    lastEdit.current.i = -1;
    setPast(past.slice(0, -1));
    setFuture((f) => [...f, look]);
    setLook(prev);
  };
  const redo = () => {
    const next = future[future.length - 1];
    if (!next) return;
    lastEdit.current.i = -1;
    setFuture(future.slice(0, -1));
    setPast((p) => [...p, look]);
    setLook(next);
  };
  const keys = useRef({ undo, redo });
  useEffect(() => { keys.current = { undo, redo }; });
  useEffect(() => {
    const onKey = (e: KeyboardEvent) => {
      if (!e.ctrlKey || (e.target instanceof HTMLInputElement && e.target.type === 'text')) return;
      const key = e.key.toLowerCase();
      if (key !== 'z' && key !== 'y') return;
      e.preventDefault();
      if (key === 'y' || e.shiftKey) keys.current.redo(); else keys.current.undo();
    };
    window.addEventListener('keydown', onKey);
    return () => window.removeEventListener('keydown', onKey);
  }, []);

  // Ogni risultato a caso resta in fila: si va avanti e indietro senza perderne nessuno, e le modifiche a mano restano sul loro.
  const [rolls, setRolls] = useState<Look[]>(() => [look]);
  const [at, setAt] = useState(0);
  const [colors, setColors] = useState<number[]>([]); // capi appena estratti a cui manca ancora il colore
  const [stored, setStored] = useState<Look | null>(null); // accessori tolti, da rimettere
  const lookFor = useUi((s) => s.lookFor);
  const kept = () => rolls.map((r, i) => (i === at ? look : r));
  const roll = (next: Look, places: number[] = []) => {
    const all = [...kept(), next].slice(-40);
    setRolls(all);
    setAt(all.length - 1);
    setColors(places);
    replace(next);
  };
  const goTo = (i: number) => {
    setRolls(kept());
    setAt(i);
    setColors([]);
    replace(rolls[i]);
  };
  // Il gioco ha messo addosso i capi estratti e dice quante varianti hanno: solo ora si puo' scegliere il colore.
  useEffect(() => {
    if (!colors.length || !lookFor || !sameModels(parseLook(lookFor), look)) return;
    setColors([]);
    setLook(randomVariants(look, max, colors));
  }, [lookFor, max, look, colors]);

  const wearing = hasAccessories(look);
  const toggleAccessories = () => {
    if (wearing) {
      setStored(look);
      setColors([]);
      replace(withoutAccessories(look));
    } else if (!stored || stored[L.sex] !== look[L.sex]) {
      roll(randomAccessories(look), ACCESSORIES);
    } else {
      const v = [...look];
      for (const i of ACCESSORIES) { v[i] = stored[i]; v[i + 1] = stored[i + 1]; }
      replace(v);
    }
  };

  const nameOk = (editing && !full) || (first.trim().length >= 2 && last.trim().length >= 2);
  const save = async () => {
    if (!nameOk) {
      setTab('chi');
      setError(tr('Scrivi nome e cognome, almeno 2 lettere ciascuno.'));
      return;
    }
    setBusy(true);
    setError('');
    try {
      const csv = look.join(',');
      if (full) await fetchRpc('char:skin', `${first}|${last}|${csv}`);
      else await (editing ? fetchRpc('char:look', csv) : fetchRpc('char:create', `${first}|${last}|${csv}`, slot));
    } catch (e) {
      setError((e as Error).message);
      setBusy(false);
    }
  };

  const male = look[L.sex] === 0;
  const m = (i: number, fallback: number) => Math.max(0, max[i] ?? fallback);
  const tabs: [Tab, string][] = [...(editing && !full ? [] : [['chi', tr('Chi sei')] as [Tab, string]]), ['viso', tr('Viso')], ['capelli', tr('Capelli')], ['pelle', tr('Pelle')], ['vestiti', tr('Vestiti')], ['tatuaggi', tr('Tatuaggi')]];

  return (
    <>
      <TurnArea />
      {tab === 'viso' && <FaceHandles look={look} onChange={change} />}
      <section className="creator glass menu-enter fixed inset-y-6 right-6 flex w-[348px] flex-col rounded-2xl font-sans text-main">
        <header className="flex items-center gap-1 px-5 pt-5">
          <h1 className="flex-1 text-lg font-semibold">{full ? tr('Rifai personaggio') : editing ? tr('Modifica aspetto') : tr('Nuovo personaggio')}</h1>
          <IconButton label={tr("Annulla l'ultima modifica")} disabled={!past.length} onClick={undo}><Undo2 size={17} /></IconButton>
          <IconButton label={tr('Rimetti la modifica annullata')} disabled={!future.length} onClick={redo}><Redo2 size={17} /></IconButton>
        </header>
        <div className="mx-5 mt-3 space-y-2 rounded-xl border border-line bg-slot p-3 text-xs">
          <button onClick={() => roll(randomAccessories(randomOutfit(randomLook(look, max))), [...OUTFIT, ...ACCESSORIES])} className="flex w-full items-center justify-center gap-2 rounded-lg bg-white/15 py-2 text-sm font-semibold hover:bg-white/25"><Dices size={16} /> {tr('Tutto a caso')}</button>
          <div className="grid grid-cols-3 gap-1.5">
            <button onClick={() => roll(randomLook(look, max))} className={SMALL}>{tr('Viso')}</button>
            <button onClick={() => { setTab('vestiti'); roll(randomOutfit(look), OUTFIT); }} className={SMALL}>{tr('Vestiti')}</button>
            <button onClick={() => { setTab('vestiti'); roll(randomAccessories(look), ACCESSORIES); }} className={SMALL}>{tr('Accessori')}</button>
          </div>
          <div className="flex items-center gap-1.5">
            <button disabled={at === 0} onClick={() => goTo(at - 1)} className={`${SMALL} flex flex-1 items-center justify-center gap-1`}><ChevronLeft size={14} /> {tr('Precedente')}</button>
            <span className="w-12 text-center tabular-nums text-dim">{tr('{0} di {1}', at + 1, rolls.length)}</span>
            <button disabled={at >= rolls.length - 1} onClick={() => goTo(at + 1)} className={`${SMALL} flex flex-1 items-center justify-center gap-1`}>{tr('Successivo')} <ChevronRight size={14} /></button>
          </div>
          <button role="switch" aria-checked={wearing} onClick={toggleAccessories} className="flex w-full items-center justify-between rounded-lg px-1 py-1 text-slate-300 hover:text-white">
            {tr('Cappello, occhiali e collana')}
            <span className={`flex h-5 w-9 rounded-full p-0.5 transition-colors ${wearing ? 'bg-accent-500' : 'bg-black/50'}`}><i className={`h-4 w-4 rounded-full bg-white transition-transform ${wearing ? 'translate-x-4' : ''}`} /></span>
          </button>
        </div>
        <nav className="mt-3 flex border-b border-line px-2 text-xs">
          {tabs.map(([id, label]) => (
            <button key={id} onClick={() => setTab(id)} className={`flex-1 border-b-2 py-2 ${tab === id ? 'border-accent-400 font-semibold' : 'border-transparent text-dim hover:text-white'}`}>{label}</button>
          ))}
        </nav>

        <div key={tab} className="flex-1 space-y-4 overflow-y-auto px-5 py-4">
          {tab === 'chi' && (
            <>
              <Field label={tr('Nome')} value={first} onChange={(v) => { setFirst(v); setError(''); }} auto />
              <Field label={tr('Cognome')} value={last} onChange={(v) => { setLast(v); setError(''); }} />
              <div>
                <span className="text-sm text-slate-300">{tr('Corpo')}</span>
                <div className="mt-1.5 grid grid-cols-2 gap-2">
                  {[[0, tr('Uomo'), list.maleLook], [1, tr('Donna'), list.femaleLook]].map(([s, label, base]) => (
                    <button key={label} onClick={() => look[L.sex] !== s && roll(parseLook(base as string))} className={`rounded-lg border py-2.5 text-sm ${look[L.sex] === s ? 'border-accent-400 bg-accent-500/15 font-semibold' : 'border-line bg-slot hover:bg-slot-hover'}`}>{label}</button>
                  ))}
                </div>
                <p className="mt-2 text-xs leading-relaxed text-dim">{tr('Cambiando corpo, viso e vestiti ripartono da capo. Con Precedente ritrovi quello di prima.')}</p>
              </div>
            </>
          )}

          {tab === 'viso' && (
            <>
              <Stepper label={tr('Primo genitore')} text={PARENTS[look[L.parentA]]} value={look[L.parentA]} min={0} max={45} onChange={(v) => change(L.parentA, v)} />
              <Stepper label={tr('Secondo genitore')} text={PARENTS[look[L.parentB]]} value={look[L.parentB]} min={0} max={45} onChange={(v) => change(L.parentB, v)} />
              <Range label={tr('Somiglianza')} left={PARENTS[look[L.parentA]]} right={PARENTS[look[L.parentB]]} value={look[L.shapeMix]} min={0} max={100} onChange={(v) => change(L.shapeMix, v)} />
              <Range label={tr('Pelle')} left={PARENTS[look[L.parentA]]} right={PARENTS[look[L.parentB]]} value={look[L.skinMix]} min={0} max={100} onChange={(v) => change(L.skinMix, v)} />
              {FACE_GROUPS.map((g) => (
                <div key={g.title} className="space-y-3 border-t border-line pt-4">
                  <h2 className="text-sm font-semibold">{g.title}</h2>
                  {g.rows.map(([i, label, a, b]) => <Range key={i} label={label} left={a} right={b} value={look[L.face + i]} min={-100} max={100} onChange={(v) => change(L.face + i, v)} />)}
                </div>
              ))}
            </>
          )}

          {tab === 'capelli' && (
            <>
              <Stepper label={tr('Taglio')} value={look[L.hair]} min={0} max={m(L.hair, 30)} onChange={(v) => change(L.hair, v)} />
              <Range label={tr('Colore capelli')} value={look[L.hairColor]} min={0} max={63} onChange={(v) => change(L.hairColor, v)} />
              <Range label={tr('Riflessi')} value={look[L.hairLight]} min={0} max={63} onChange={(v) => change(L.hairLight, v)} />
              <Stepper label={tr('Colore occhi')} value={look[L.eyes]} min={0} max={31} onChange={(v) => change(L.eyes, v)} />
            </>
          )}

          {tab === 'tatuaggi' && <TattooTab look={look} bare={bare} onBare={setBare} onChange={replace} onAim={aim} />}

          {(tab === 'capelli' || tab === 'pelle') && (
            <>
              {OVERLAYS.filter((o) => o.tab === tab && (!o.male || male)).map((o) => {
                const at = overlayAt(o.i);
                const on = look[at] >= 0;
                return (
                  <div key={o.i} className="space-y-3 border-t border-line pt-4 first:border-0 first:pt-0" onPointerDown={() => { if (tab === 'pelle') { aim(o.body ? 'chest' : 'face'); setBare(!!o.body); } }}>
                    <Stepper label={o.label} text={on ? undefined : tr('Niente')} value={look[at]} min={-1} max={m(at, 10)} onChange={(v) => change(at, v)} />
                    {on && <Range label={tr('Intensità')} value={look[at + 1]} min={0} max={100} onChange={(v) => change(at + 1, v)} />}
                    {on && o.color && <Range label={tr('Colore')} value={look[at + 2]} min={0} max={63} onChange={(v) => change(at + 2, v)} />}
                  </div>
                );
              })}
            </>
          )}

          {tab === 'vestiti' && bodies.length > 0 && (
            <div className="border-b border-line pb-4" onPointerDown={() => aim('body')}>
              <span className="text-sm text-slate-300">{tr('Fisico')}</span>
              <div className="mt-1.5 grid grid-cols-3 gap-2">
                {bodies.map((b) => (
                  <button key={b.name} aria-pressed={look[L.cloth] === b.model} onClick={() => { setColors([]); replace(withBody(look, b.model)); }} className={`rounded-lg border py-2 text-xs ${look[L.cloth] === b.model ? 'border-accent-400 bg-accent-500/15 font-semibold' : 'border-line bg-slot hover:bg-slot-hover'}`}>{b.name}</button>
                ))}
              </div>
              <p className="mt-2 text-xs leading-relaxed text-dim">{tr('Scegliendo un fisico si toglie la maglia. Se poi ne metti una e il corpo spunta fuori, cambia Braccia.')}</p>
            </div>
          )}

          {tab === 'vestiti' && CLOTHES.map((c) => (
            <div key={c.at} className="space-y-2 border-b border-line pb-4 last:border-0" onPointerDown={() => aim([L.prop, L.prop + 2, L.moreProp].includes(c.at) ? 'face' : c.at === L.cloth + 2 || c.at === L.cloth + 4 ? 'legs' : c.at > L.moreProp ? 'body' : 'chest')}>
              <Stepper label={c.label} text={look[c.at] < 0 ? tr('Niente') : undefined} value={look[c.at]} min={c.none ? -1 : 0} max={m(c.at, 50)} onChange={(v) => change(c.at, v, [c.at + 1, 0])} />
              {look[c.at] >= 0 && m(c.at + 1, 0) > 0 && <Stepper small label={tr('Variante')} value={look[c.at + 1]} min={0} max={Math.min(63, m(c.at + 1, 0))} onChange={(v) => change(c.at + 1, v)} />}
              {c.hint && <p className="text-xs text-dim">{c.hint}</p>}
            </div>
          ))}
        </div>

        <footer className="border-t border-line p-4">
          {error && <p className="mb-3 text-sm text-rose-300">{error}</p>}
          <div className="flex gap-2">
            {onCancel && <button onClick={onCancel} className="rounded-xl border border-line px-4 text-sm hover:bg-slot-hover">{editing ? tr('Annulla') : tr('Indietro')}</button>}
            <button disabled={busy} onClick={save} className="flex-1 rounded-xl bg-accent-500 py-2.5 font-semibold text-accent-950 enabled:hover:bg-accent-400 disabled:opacity-60">{full ? tr('Salva personaggio') : editing ? tr('Salva aspetto') : tr('Crea e gioca')}</button>
          </div>
        </footer>
      </section>
      <p className="fixed bottom-6 left-[calc((100vw-370px)/2)] -translate-x-1/2 rounded-lg bg-slate-950/80 px-3 py-1.5 font-sans text-xs text-slate-300">{tab === 'viso' ? tr('Trascina i pallini per modellare il viso, lo sfondo per girare, rotellina per lo zoom') : tr('Trascina il personaggio per girarlo, rotellina per lo zoom')}</p>
    </>
  );
}

/** Zona libera a sinistra del pannello: trascinando gira il personaggio. */
function TurnArea() {
  const x = useRef<number | null>(null);
  const sum = useRef(0);
  const move = (e: React.PointerEvent) => {
    if (x.current === null) return;
    sum.current += (e.clientX - x.current) * 0.5;
    x.current = e.clientX;
    const deg = Math.trunc(sum.current);
    if (Math.abs(deg) < 3) return; // pochi invii, a scatti di 3 gradi
    sum.current -= deg;
    fetchNui('turn', { deg }).catch(() => undefined);
  };
  return (
    <div
      className="fixed inset-y-0 left-0 right-[370px] cursor-grab active:cursor-grabbing"
      onPointerDown={(e) => { x.current = e.clientX; e.currentTarget.setPointerCapture(e.pointerId); }}
      onPointerMove={move}
      onWheel={(e) => void fetchNui('zoom', { pct: e.deltaY > 0 ? 8 : -8 }).catch(() => undefined)}
      onPointerUp={() => (x.current = null)}
      onPointerCancel={() => (x.current = null)}
    />
  );
}

function IconButton({ label, disabled, onClick, children }: { label: string; disabled?: boolean; onClick: () => void; children: React.ReactNode }) {
  return <button title={label} aria-label={label} disabled={disabled} onClick={onClick} className="rounded-lg p-2 text-slate-300 enabled:hover:bg-slot-hover enabled:hover:text-white disabled:opacity-35">{children}</button>;
}

function Field({ label, value, onChange, auto }: { label: string; value: string; onChange: (v: string) => void; auto?: boolean }) {
  return (
    <label className="block text-sm text-slate-300">{label}
      <input autoFocus={auto} value={value} maxLength={16} onChange={(e) => onChange(e.target.value.replace(/[^\p{L} '-]/gu, ''))} className="mt-1.5 w-full rounded-lg border border-line bg-inset px-3 py-2.5 text-base text-white outline-none focus:border-accent-400" />
    </label>
  );
}

function Range({ label, left, right, value, min, max, onChange }: { label: string; left?: string; right?: string; value: number; min: number; max: number; onChange: (v: number) => void }) {
  return (
    <label className="block text-sm text-slate-300">
      <span className="flex justify-between">{label}<span className="tabular-nums text-dim">{value}</span></span>
      <input type="range" min={min} max={max} value={value} onChange={(e) => onChange(Number(e.target.value))} className="slider mt-2 w-full" />
      {left && <span className="mt-1 flex justify-between text-xs text-dim"><span>{left}</span><span>{right}</span></span>}
    </label>
  );
}

/** Scelta a passi: le frecce girano in tondo, il cursore serve per saltare lontano. */
function Stepper({ label, text, value, min, max, small, onChange }: { label: string; text?: string; value: number; min: number; max: number; small?: boolean; onChange: (v: number) => void }) {
  const step = (d: number) => onChange(value + d > max ? min : value + d < min ? max : value + d);
  const arrow = 'rounded-lg bg-slot p-1.5 hover:bg-white/15';
  return (
    <div className={small ? 'text-xs' : 'text-sm'}>
      <div className="flex justify-between"><span className={small ? 'text-dim' : 'text-slate-300'}>{label}</span><span className="tabular-nums text-dim">{text ?? tr('{0} di {1}', value - Math.max(0, min) + 1, max - Math.max(0, min) + 1)}</span></div>
      <div className="mt-1.5 flex items-center gap-2">
        <button aria-label={tr('{0}: precedente', label)} onClick={() => step(-1)} className={arrow}><ChevronLeft size={15} /></button>
        <input type="range" aria-label={label} min={min} max={max} value={value} onChange={(e) => onChange(Number(e.target.value))} className="slider min-w-0 flex-1" />
        <button aria-label={tr('{0}: successivo', label)} onClick={() => step(1)} className={arrow}><ChevronRight size={15} /></button>
      </div>
    </div>
  );
}
