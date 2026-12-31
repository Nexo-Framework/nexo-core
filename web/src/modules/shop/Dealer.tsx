import { Car, Warehouse, X } from 'lucide-react';
import { useEffect, useMemo, useState } from 'react';
import { tr } from '../../lib/i18n';
import { fmt } from '../../lib/level';
import { fetchRpc, toMod } from '../../lib/nui';
import type { DealerItem, DealerResult } from '../../lib/types';
import { uiSound } from '../../lib/uiSounds';
import { useDealer } from '../../store/phone';
import { closeMenu } from '../../store/ui';

/** Concessionario sul posto: catalogo a sinistra, a destra resta visibile l'auto scelta, esposta in sala (ench_rp, ShowroomClient.cs). */
export default function Dealer() {
  const start = useDealer((s) => s.model);
  const [data, setData] = useState<DealerResult | null>(null);
  const [model, setModel] = useState(start);
  const [filter, setFilter] = useState('');
  const [confirm, setConfirm] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  useEffect(() => { fetchRpc<DealerResult>('dealer:list').then(setData, (e: Error) => setError(e.message)); }, []);
  const kinds = useMemo(() => [...new Set(data?.items.map((i) => i.category))], [data]);
  const picked = data?.items.find((i) => i.model === model);
  const look = (i: DealerItem) => { setModel(i.model); setConfirm(false); setError(''); void toMod('dealer', 'show', [i.model, `${i.brand} ${i.name}  $${i.price}`.replace(/\|/g, ' '), i.color1, i.color2].join('|')); };
  // Aperto da un'auto esposta: si parte da quella.
  useEffect(() => { const i = data?.items.find((x) => x.model === start); if (i) look(i); }, [!data]); // eslint-disable-line react-hooks/exhaustive-deps

  const buy = async () => {
    if (!picked || busy) return;
    if (!confirm) { setConfirm(true); return; }
    setBusy(true);
    try { await fetchRpc<DealerResult>('dealer:buyHere', picked.model); closeMenu(); } catch (e) { setError((e as Error).message); }
    setBusy(false);
    setConfirm(false);
  };
  const noSlot = !!data && (data.full || data.used >= data.max);
  const poor = !!data && !!picked && data.money < picked.price;
  return (
    <div className="ui-panel ui-panel--solid menu-enter fixed bottom-10 left-10 top-10 flex w-[400px] flex-col p-5">
      <header className="mb-4 flex items-center gap-3">
        <div className="ui-icon-tile h-10 w-10"><Car size={18} /></div>
        <div className="flex-1"><h1 className="ui-title text-[15px] font-semibold">{tr('Concessionario')}</h1><p className="ui-text-secondary text-xs">{tr('Scegli un\'auto: la vedi qui in sala')}</p></div>
        <button onClick={closeMenu} className="ui-btn ui-text-secondary h-8 px-2 text-[11px] hover:text-main" aria-label={tr('Chiudi')}><kbd className="font-mono">ESC</kbd><X size={14} /></button>
      </header>
      {data && <div className="mb-3 flex justify-between text-sm"><span className="text-dim">{tr('Posti auto: {0}/{1}', data.used, data.max)}</span><b className="ui-num">$ {fmt(data.money)}</b></div>}
      <div className="mb-3 flex flex-wrap gap-1.5">
        {['', ...kinds].map((k) => <button key={k} aria-pressed={filter === k} onClick={() => { uiSound.filter(); setFilter(k); }} className={`rounded-md border px-2.5 py-1 text-xs capitalize ${filter === k ? 'border-accent-400 bg-slot-hover' : 'border-line bg-slot hover:bg-slot-hover'}`}>{k ? tr(k) : tr('Tutte')}</button>)}
      </div>
      <div className="-mr-2 min-h-0 flex-1 space-y-1.5 overflow-auto pr-2">
        {data?.items.filter((i) => !filter || i.category === filter).map((i) => (
          <button key={i.model} aria-pressed={i.model === model} onClick={() => { uiSound.select(); look(i); }} className={`flex w-full items-center justify-between rounded-lg border px-3 py-2.5 text-left ${i.model === model ? 'border-accent-400 bg-slot-hover' : 'border-line bg-slot hover:bg-slot-hover'}`}>
            <span><b className="block text-sm">{i.name}</b><span className="text-xs text-dim">{i.brand} · {tr(i.category)}</span></span>
            <span className={`ui-num text-sm ${data.money < i.price ? 'text-dim' : ''}`}>$ {fmt(i.price)}</span>
          </button>
        ))}
        {!data && !error && <p className="py-6 text-center text-sm text-dim">{tr('Caricamento…')}</p>}
      </div>
      <footer className="mt-4 space-y-2">
        {(error || (data && !data.open)) && <p role="status" className="text-sm text-rose-300">{error || data?.why}</p>}
        {data?.open && noSlot && <p className="text-sm text-amber-200">{data.full ? tr('Tutti i garage sono pieni.') : tr('Hai finito i posti auto: vendine uno.')}</p>}
        <button disabled={!picked || !data?.open || noSlot || poor || busy} onClick={buy} className={`w-full rounded-lg py-3 text-sm font-semibold disabled:bg-white/10 disabled:text-dim ${confirm ? 'bg-rose-500 text-rose-950' : 'bg-accent-500 text-accent-950 enabled:hover:bg-accent-400'}`}>
          {!picked ? tr('Scegli un\'auto') : poor ? tr('Ti mancano $ {0}', fmt(picked.price - data.money)) : confirm ? tr("Confermi l'acquisto?") : tr('Compra per $ {0}', fmt(picked.price))}
        </button>
        <p className="flex items-center gap-1.5 text-xs text-dim"><Warehouse size={13} /> {tr('La trovi davanti all\'ingresso; se hai già un\'auto fuori va in garage.')}</p>
      </footer>
    </div>
  );
}
