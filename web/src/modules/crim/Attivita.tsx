import { FlaskConical, Leaf, Store } from 'lucide-react';
import { useEffect, useRef, useState } from 'react';
import { fmt } from '../../lib/level';
import { fetchRpc } from '../../lib/nui';
import type { CrimResult, CraftRecipe } from '../../lib/types';
import { Shell } from '../Shell';
import { tr } from '../../lib/i18n';

/** Attività (M8): raccolta, stazioni di preparazione e mercato nero. Si apre col tasto E sui punti in mappa. */
export default function Attivita() {
  return (
    <Shell title={tr('Attività')} subtitle={tr('Raccolta, laboratorio e mercato nero')} icon={<FlaskConical size={18} />} className="w-[440px]">
      <AttivitaPanel />
    </Shell>
  );
}

function AttivitaPanel() {
  const [data, setData] = useState<CrimResult | null>(null);
  const [msg, setMsg] = useState<{ ok: boolean; text: string } | null>(null);
  const [busy, setBusy] = useState(false);
  const alive = useRef(true);
  const load = () => fetchRpc<CrimResult>('crim:list').then((d) => { if (alive.current) setData(d); }, (e: Error) => { if (alive.current) setMsg({ ok: false, text: e.message }); });
  useEffect(() => {
    alive.current = true;
    void load();
    const timer = window.setInterval(() => { void load(); }, 1000);
    return () => { alive.current = false; window.clearInterval(timer); };
  }, []);
  const act = async (rpc: string, s: string, n: number, done: string) => {
    if (busy) return;
    setBusy(true);
    setMsg(null);
    try {
      setData(await fetchRpc<CrimResult>(rpc, s, n));
      setMsg({ ok: true, text: done });
    } catch (e) {
      setMsg({ ok: false, text: (e as Error).message });
      void load();
    } finally {
      setBusy(false);
    }
  };

  if (!data) return <p className="py-6 text-center text-xs text-white/70">{msg?.text || tr('Caricamento…')}</p>;
  const spot = data.spot;
  const h = data.harvest;
  return (
    <div className="flex flex-col gap-2.5 text-xs">
      <p className="text-right text-[11px] tabular-nums text-emerald-300">$ {fmt(data.money)}</p>
      {!data.open && data.why && <p className="rounded-lg bg-amber-500/15 px-2.5 py-2 text-amber-200">{data.why}</p>}
      {data.crafting && (
        <div className="rounded-xl border border-amber-400/30 bg-amber-500/10 p-2.5">
          <p className="text-sm font-semibold">{tr('Preparazione in corso: {0}', data.crafting.name)}</p>
          <p className="mt-0.5 text-[11px] text-amber-200">{tr('Ancora {0} s — la borsa resta bloccata finché non finisce.', data.crafting.left)}</p>
        </div>
      )}
      {data.open && !spot && !data.crafting && (
        <p className="rounded-lg bg-white/5 px-2.5 py-2 text-[11px] leading-relaxed text-white/70">
          {tr('Nessuna attività qui vicino. Sulla mappa trovi i punti di')} <b>{tr('raccolta')}</b>{tr(', le')} <b>{tr('stazioni')}</b> {tr('e il')} <b>{tr('mercato nero')}</b> {tr('(tasto E).')}
        </p>
      )}
      {spot?.kind === 'raccolta' && h && (
        <div className="rounded-xl border border-white/10 bg-white/5 p-2.5">
          <p className="flex items-center gap-1.5 text-sm font-semibold"><Leaf size={14} className="text-emerald-300" /> {spot.name}</p>
          <p className="mt-1 text-[11px] text-white/70">{tr('{0}: ne hai {1} — ogni raccolta dà {2} pezzi.', h.label, h.have, h.quantity)}</p>
          <p className="mt-0.5 text-[11px] text-white/50">
            {tr('{0} · nel tetto orario restano {1} pezzi', h.cooldownLeft > 0 ? tr('Prossima raccolta tra {0} s', h.cooldownLeft) : tr('Pronto per raccogliere'), h.capLeft)}
          </p>
          <button
            disabled={busy || data.crafting !== null || h.cooldownLeft > 0 || h.capLeft < h.quantity}
            onClick={() => act('crim:raccogli', spot.id, 0, tr('Raccolto: {0} x{1}', h.label, h.quantity))}
            className="mt-2 w-full rounded-lg bg-emerald-500 py-1.5 text-[11px] font-semibold text-emerald-950 enabled:hover:bg-emerald-400 disabled:bg-white/10 disabled:text-slate-400"
          >
            {tr('Raccogli ({0})', h.quantity)}
          </button>
        </div>
      )}
      {spot?.kind === 'stazione' && (
        <div className="flex flex-col gap-2">
          <p className="flex items-center gap-1.5 text-sm font-semibold"><FlaskConical size={14} className="text-amber-300" /> {spot.name}</p>
          {data.recipes.length === 0 && <p className="text-[11px] text-white/60">{tr("Qui non c'è nessuna ricetta.")}</p>}
          {data.recipes.map((r) => <RecipeCard key={r.id} r={r} busy={busy || data.crafting !== null} onCraft={() => act('crim:prepara', r.id, 0, tr('Preparazione avviata: {0}', r.name))} />)}
        </div>
      )}
      {spot?.kind === 'mercato' && (
        <div className="rounded-xl border border-white/10 bg-white/5 p-2.5">
          <p className="flex items-center gap-1.5 text-sm font-semibold"><Store size={14} className="text-rose-300" /> {spot.name}</p>
          {data.sell.length === 0 && <p className="mt-1 text-[11px] text-white/60">{tr('Il mercato non compra niente.')}</p>}
          {data.sell.map((x) => (
            <div key={x.item} className="mt-2 border-t border-white/10 pt-2">
              <div className="flex justify-between gap-2"><span className="truncate font-medium">{x.label}</span><span className="shrink-0 font-mono text-emerald-300">$ {fmt(x.price)}</span></div>
              <p className="mt-0.5 text-[11px] text-white/55">{tr('Ne hai {0} — pagamento in contanti.', x.have)}</p>
              <div className="mt-1.5 flex gap-1.5">
                <button disabled={busy || data.crafting !== null || !x.can} onClick={() => act('crim:vendi', x.item, 1, tr('Venduto: {0} x1', x.label))} className="flex-1 rounded-lg bg-amber-500 py-1.5 text-[11px] font-semibold text-amber-950 enabled:hover:bg-amber-400 disabled:bg-white/10 disabled:text-slate-400">
                  {tr('Vendi 1 ($ {0})', fmt(x.price))}
                </button>
                <button disabled={busy || data.crafting !== null || x.have < 2} onClick={() => act('crim:vendi', x.item, Math.min(20, x.have), tr('Venduto: {0} x{1}', x.label, Math.min(20, x.have)))} className="flex-1 rounded-lg bg-white/10 py-1.5 text-[11px] enabled:hover:bg-white/20 disabled:opacity-35">
                  {tr('Vendi tutte ({0})', Math.min(20, x.have))}
                </button>
              </div>
            </div>
          ))}
        </div>
      )}
      {msg && <p className={`min-h-4 text-[11px] ${msg.ok ? 'text-emerald-300' : 'text-rose-300'}`} role="status">{msg.text}</p>}
    </div>
  );
}

function RecipeCard({ r, busy, onCraft }: { r: CraftRecipe; busy: boolean; onCraft: () => void }) {
  return (
    <div className="rounded-xl border border-white/10 bg-white/5 p-2.5">
      <p className="truncate text-sm font-semibold">{r.name}</p>
      <p className="text-[11px] text-white/60">{tr('{0} s{1} · produce {2} x{3}', r.seconds, r.cost > 0 ? tr(' · costo $ {0}', fmt(r.cost)) : '', r.output.label, r.output.qty)}</p>
      <ul className="mt-1.5 space-y-0.5">
        {r.inputs.map((i) => (
          <li key={i.item} className={`flex justify-between text-[11px] ${i.have >= i.need ? 'text-white/70' : 'text-rose-300'}`}>
            <span>{i.label}</span><span className="font-mono">{i.have}/{i.need}</span>
          </li>
        ))}
      </ul>
      <button disabled={busy || !r.can} onClick={onCraft} className="mt-2 w-full rounded-lg bg-sky-500 py-1.5 text-[11px] font-semibold text-sky-950 enabled:hover:bg-sky-400 disabled:bg-white/10 disabled:text-slate-400">
        {r.can ? tr('Prepara ({0} s)', r.seconds) : (r.why ?? tr('Non puoi'))}
      </button>
    </div>
  );
}
