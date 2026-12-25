import { ChevronLeft, ChevronRight, RotateCcw, Shirt, X } from 'lucide-react';
import { useEffect, useMemo, useRef, useState } from 'react';
import { fmt } from '../../lib/level';
import { parseLook, type Look } from '../../lib/look';
import { fetchNui, fetchRpc } from '../../lib/nui';
import type { ClothResult } from '../../lib/types';
import { closeMenu, useUi } from '../../store/ui';
import { tr } from '../../lib/i18n';

/** Negozio di abbigliamento (M5): anteprima dal vivo sul personaggio, acquisto del capo o del completo. */
export default function Cloth() {
  const [data, setData] = useState<ClothResult | null>(null);
  const [base, setBase] = useState<Look | null>(null);
  const [preview, setPreview] = useState<Look | null>(null);
  const [slotId, setSlotId] = useState('maglia');
  const [msg, setMsg] = useState<{ ok: boolean; text: string } | null>(null);
  const max = useUi((s) => s.lookMax);

  useEffect(() => {
    fetchRpc<ClothResult>('cloth:list').then((d) => {
      const l = parseLook(d.look);
      setData(d);
      setBase(l);
      setPreview(l);
    }, (e: Error) => setMsg({ ok: false, text: e.message }));
  }, []);

  // Al gioco arriva al massimo un'anteprima ogni 60 ms, sempre con l'ultimo valore.
  const latest = useRef<Look | null>(null);
  const timer = useRef(0);
  useEffect(() => {
    if (!preview) return;
    latest.current = preview;
    if (timer.current) return;
    timer.current = window.setTimeout(() => {
      timer.current = 0;
      if (latest.current) fetchNui('look', { look: latest.current.join(',') }).catch(() => undefined);
    }, 60);
  }, [preview]);
  useEffect(() => () => { if (timer.current) window.clearTimeout(timer.current); }, []);

  const slot = data?.slots.find((s) => s.id === slotId) ?? data?.slots[0];

  const changes = useMemo(() => {
    if (!data || !base || !preview) return [];
    return data.slots.filter((s) => preview[s.index] !== base[s.index] || (preview[s.index] >= 0 && preview[s.index + 1] !== base[s.index + 1]));
  }, [data, base, preview]);
  const total = changes.reduce((sum, s) => sum + s.price, 0);
  const blocked = changes.some((s) => s.price <= 0);

  const lim = (i: number, fallback: number) => Math.max(0, max[i] ?? fallback);
  const setValue = (index: number, value: number) => setPreview((p) => {
    if (!p) return p;
    const n = [...p];
    n[index] = value;
    if (value < 0) n[index + 1] = 0;
    return n;
  });

  const buyPiece = async () => {
    if (!slot || !preview) return;
    setMsg(null);
    try {
      const d = await fetchRpc<ClothResult>('cloth:buy', `${slot.id}|${preview[slot.index]}|${preview[slot.index] < 0 ? 0 : preview[slot.index + 1]}`);
      const fresh = parseLook(d.look);
      setData(d);
      setBase(fresh);
      setPreview((p) => {
        const n = p ? [...p] : fresh;
        n[slot.index] = fresh[slot.index];
        n[slot.index + 1] = fresh[slot.index + 1];
        return n;
      });
      setMsg({ ok: true, text: tr('Comprato: {0}', slot.label) });
    } catch (e) {
      setMsg({ ok: false, text: (e as Error).message });
    }
  };

  const buyAll = async () => {
    if (!preview) return;
    setMsg(null);
    try {
      const d = await fetchRpc<ClothResult>('cloth:buyAll', preview.join(','));
      const fresh = parseLook(d.look);
      setData(d);
      setBase(fresh);
      setPreview(fresh);
      setMsg({ ok: true, text: tr('Comprato il completo') });
    } catch (e) {
      setMsg({ ok: false, text: (e as Error).message });
    }
  };

  const reset = () => { if (base) { setPreview([...base]); setMsg(null); } };

  const model = slot && preview ? preview[slot.index] : 0;
  const variant = slot && preview && model >= 0 ? preview[slot.index + 1] : 0;
  const pieceChanged = !!slot && !!preview && !!base && (preview[slot.index] !== base[slot.index] || (preview[slot.index] >= 0 && preview[slot.index + 1] !== base[slot.index + 1]));

  return (
    <section className="glass menu-enter fixed inset-y-6 right-6 flex w-[348px] flex-col rounded-2xl font-sans text-slate-100">
      <header className="flex items-center gap-2 px-5 pt-5">
        <div className="flex h-9 w-9 items-center justify-center rounded-xl border border-white/10 bg-white/5 text-fuchsia-300"><Shirt size={18} /></div>
        <div className="flex-1">
          <h1 className="text-[15px] font-semibold">{tr('Abbigliamento')}</h1>
          {data && <p className="text-xs tabular-nums text-emerald-300">$ {fmt(data.money)}</p>}
        </div>
        <button onClick={closeMenu} aria-label={tr('Chiudi')} className="rounded-lg p-2 text-slate-300 hover:bg-white/10 hover:text-white"><X size={16} /></button>
      </header>
      {!data ? (
        <p className="px-5 py-8 text-center text-xs text-white/70">{tr('Caricamento…')}</p>
      ) : (
        <>
          {!data.open && data.why && <p className="mx-5 mt-3 rounded-lg bg-amber-500/15 px-3 py-2 text-xs text-amber-200">{data.why}</p>}
          <div className="grid grid-cols-2 gap-1.5 px-5 pt-4">
            {data.slots.map((s) => (
              <button key={s.id} onClick={() => setSlotId(s.id)} className={`rounded-lg px-2.5 py-1.5 text-left text-[11px] ${s.id === slot?.id ? 'bg-white/20 font-semibold' : 'bg-white/5 hover:bg-white/10'}`}>
                <span className="block truncate">{s.label}</span>
                <span className="block text-[10px] text-white/50">{s.price > 0 ? `$ ${fmt(s.price)}` : tr('Non in vendita')}</span>
              </button>
            ))}
          </div>
          <div className="mt-4 flex-1 space-y-4 overflow-y-auto border-t border-white/10 px-5 py-4">
            {slot && preview && (
              <>
                <div className="space-y-3">
                  <Stepper label={tr('Modello')} text={slot.none && model < 0 ? tr('Niente') : undefined} value={model} min={slot.none ? -1 : 0} max={lim(slot.index, slot.prop ? 30 : 50)} onChange={(v) => setValue(slot.index, v)} />
                  {model >= 0 && lim(slot.index + 1, 0) > 0 && <Stepper small label={tr('Variante')} value={variant} min={0} max={Math.min(63, lim(slot.index + 1, 0))} onChange={(v) => setValue(slot.index + 1, v)} />}
                </div>
                <div className="rounded-xl bg-white/5 px-3 py-2 text-xs">
                  <p className="font-semibold">{slot.label}</p>
                  <p className="mt-0.5 text-white/60">{slot.price > 0 ? tr('Prezzo: $ {0}', fmt(slot.price)) : tr('Questo capo non è in vendita qui')}</p>
                </div>
              </>
            )}
            <div className="space-y-2">
              <button disabled={!data.open || !pieceChanged || !slot || slot.price <= 0 || slot.price > data.money} onClick={buyPiece} className="w-full rounded-xl bg-emerald-500 py-2 text-sm font-semibold text-emerald-950 enabled:hover:bg-emerald-400 disabled:bg-white/10 disabled:text-slate-400">
                {tr('Compra capo{0}', slot && slot.price > 0 ? ` ($ ${fmt(slot.price)})` : '')}
              </button>
              <button disabled={!data.open || !changes.length || blocked || total > data.money} onClick={buyAll} className="w-full rounded-xl bg-sky-500 py-2 text-sm font-semibold text-sky-950 enabled:hover:bg-sky-400 disabled:bg-white/10 disabled:text-slate-400">
                {tr('Compra completo{0}', changes.length ? ` ($ ${fmt(total)})` : '')}
              </button>
              <button disabled={!changes.length} onClick={reset} className="flex w-full items-center justify-center gap-1.5 rounded-xl border border-white/15 py-1.5 text-xs text-slate-300 enabled:hover:bg-white/10 disabled:opacity-35">
                <RotateCcw size={13} /> {tr('Ripristina')}
              </button>
            </div>
            {blocked && <p className="text-[11px] text-amber-200">{tr('Uno dei capi cambiati non è in vendita qui.')}</p>}
            {changes.length > 0 && !blocked && <p className="text-[11px] text-white/55">{tr('Capi cambiati: {0}', changes.map((s) => s.label).join(', '))}</p>}
          </div>
          <footer className="border-t border-white/10 px-5 py-3">
            {msg && <p className={`mb-1 min-h-4 text-xs ${msg.ok ? 'text-emerald-300' : 'text-rose-300'}`} role="status">{msg.text}</p>}
            <p className="text-[11px] text-white/45">{tr('Anteprima dal vivo: paghi solo quando compri. ESC per uscire senza salvare.')}</p>
          </footer>
        </>
      )}
    </section>
  );
}

/** Scelta a passi: le frecce girano in tondo, il cursore serve per saltare lontano. */
function Stepper({ label, text, value, min, max, small, onChange }: { label: string; text?: string; value: number; min: number; max: number; small?: boolean; onChange: (v: number) => void }) {
  const step = (d: number) => onChange(value + d > max ? min : value + d < min ? max : value + d);
  const arrow = 'rounded-lg bg-white/5 p-1.5 hover:bg-white/15';
  return (
    <div className={small ? 'text-xs' : 'text-sm'}>
      <div className="flex justify-between"><span className={small ? 'text-slate-400' : 'text-slate-300'}>{label}</span><span className="tabular-nums text-slate-400">{text ?? tr('{0} di {1}', value - Math.max(0, min) + 1, max - Math.max(0, min) + 1)}</span></div>
      <div className="mt-1.5 flex items-center gap-2">
        <button aria-label={tr('{0}: precedente', label)} onClick={() => step(-1)} className={arrow}><ChevronLeft size={15} /></button>
        <input type="range" aria-label={label} min={min} max={max} value={value} onChange={(e) => onChange(Number(e.target.value))} className="slider min-w-0 flex-1" />
        <button aria-label={tr('{0}: successivo', label)} onClick={() => step(1)} className={arrow}><ChevronRight size={15} /></button>
      </div>
    </div>
  );
}
