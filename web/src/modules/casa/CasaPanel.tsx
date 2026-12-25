import { Archive, Clock, Home, LogOut } from 'lucide-react';
import { useEffect, useState } from 'react';
import { fmt } from '../../lib/level';
import { fetchRpc } from '../../lib/nui';
import type { HouseResult } from '../../lib/types';
import { tr } from '../../lib/i18n';

const timeLeft = (s: number) => {
  if (s <= 0) return tr('scaduto');
  const d = Math.floor(s / 86400), h = Math.floor((s % 86400) / 3600), m = Math.floor((s % 3600) / 60);
  if (d > 0) return tr('{0} g {1} h', d, h);
  if (h > 0) return tr('{0} h {1} min', h, m);
  return tr('{0} min', Math.max(1, m));
};

/** App Casa / pannello Casa (M6): contratto, entra/esci, armadio, affitto e acquisto. Usata nel telefono e col tasto E alla porta. */
export function CasaPanel() {
  const [data, setData] = useState<HouseResult | null>(null);
  const [msg, setMsg] = useState<{ ok: boolean; text: string } | null>(null);
  const [busy, setBusy] = useState(false);
  useEffect(() => {
    fetchRpc<HouseResult>('casa:info').then(setData, (e: Error) => setMsg({ ok: false, text: e.message }));
  }, []);

  const act = async (rpc: string, s: string, done: string) => {
    if (busy) return;
    setBusy(true);
    setMsg(null);
    try {
      setData(await fetchRpc<HouseResult>(rpc, s));
      setMsg({ ok: true, text: done });
    } catch (e) {
      setMsg({ ok: false, text: (e as Error).message });
    } finally {
      setBusy(false);
    }
  };

  const stash = async () => {
    if (busy) return;
    setBusy(true);
    setMsg(null);
    try {
      await fetchRpc('casa:armadio');
      setMsg({ ok: true, text: tr("Armadio aperto: l'inventario mostra borsa e armadio") });
    } catch (e) {
      setMsg({ ok: false, text: (e as Error).message });
    } finally {
      setBusy(false);
    }
  };

  if (!data) return <p className="py-6 text-center text-xs text-white/70">{tr('Caricamento…')}</p>;
  const mine = data.mine;
  const myHouse = mine ? data.houses.find((h) => h.id === mine.id) : undefined;
  return (
    <div className="flex flex-col gap-2.5 text-xs">
      <p className="text-right text-[11px] tabular-nums text-emerald-300">$ {fmt(data.money)}</p>
      {!data.open && data.why && <p className="rounded-lg bg-amber-500/15 px-2.5 py-2 text-amber-200">{data.why}</p>}
      {mine ? (
        <div className="rounded-xl border border-white/10 bg-white/5 p-2.5">
          <div className="flex items-start justify-between gap-2">
            <div className="min-w-0">
              <p className="truncate text-sm font-semibold">{mine.label}</p>
              <p className="text-[11px] text-white/60">{mine.state === 'owned' ? tr('Di proprietà') : tr('In affitto · {0} giorni a periodo', mine.days)}</p>
            </div>
            <span className={`shrink-0 rounded-full px-2 py-0.5 text-[10px] font-semibold ${mine.state === 'owned' ? 'bg-emerald-500/20 text-emerald-200' : 'bg-sky-500/20 text-sky-200'}`}>{mine.state === 'owned' ? tr('Tua') : tr('In affitto')}</span>
          </div>
          {mine.state === 'rented' && (
            <p className="mt-1.5 flex items-center gap-1 text-[11px] text-white/70"><Clock size={12} /> {tr('Scade tra {0}', timeLeft(mine.left))}</p>
          )}
          {mine.inside ? (
            <div className="mt-2 grid grid-cols-2 gap-1.5">
              <button disabled={busy || !data.open} onClick={stash} className="flex items-center justify-center gap-1 rounded-lg bg-emerald-500 py-1.5 text-[11px] font-semibold text-emerald-950 enabled:hover:bg-emerald-400 disabled:bg-white/10 disabled:text-slate-400">
                <Archive size={13} /> {tr('Armadio')}
              </button>
              <button disabled={busy || !data.open} onClick={() => act('casa:esci', '', tr('Sei uscito di casa'))} className="flex items-center justify-center gap-1 rounded-lg bg-amber-500 py-1.5 text-[11px] font-semibold text-amber-950 enabled:hover:bg-amber-400 disabled:bg-white/10 disabled:text-slate-400">
                <LogOut size={13} /> {tr('Esci')}
              </button>
            </div>
          ) : (
            <>
              <button disabled={busy || !data.open || !myHouse?.near} onClick={() => act('casa:entra', '', tr('Benvenuto a casa'))} className="mt-2 flex w-full items-center justify-center gap-1.5 rounded-lg bg-sky-500 py-1.5 text-[11px] font-semibold text-sky-950 enabled:hover:bg-sky-400 disabled:bg-white/10 disabled:text-slate-400">
                <Home size={13} /> {tr('Entra in casa')}
              </button>
              {!myHouse?.near && <p className="mt-1 text-[11px] text-white/50">{tr('Vai alla porta della tua casa (segnata sulla mappa) per entrare.')}</p>}
            </>
          )}
          {mine.state === 'rented' && (
            <button disabled={busy || !data.open || mine.rent > data.money} onClick={() => act('casa:affitta', mine.id, tr('Affitto rinnovato'))} className="mt-1.5 w-full rounded-lg border border-white/15 py-1.5 text-[11px] text-slate-200 enabled:hover:bg-white/10 disabled:opacity-40">
              {tr('Rinnova affitto ($ {0} / {1} gg)', fmt(mine.rent), mine.days)}
            </button>
          )}
          {mine.state === 'rented' && mine.buy > 0 && (
            <button disabled={busy || !data.open || mine.buy > data.money} onClick={() => act('casa:compra', mine.id, tr('Casa acquistata'))} className="mt-1.5 w-full rounded-lg border border-emerald-400/30 py-1.5 text-[11px] text-emerald-200 enabled:hover:bg-emerald-500/10 disabled:opacity-40">
              {tr('Compra la casa ($ {0})', fmt(mine.buy))}
            </button>
          )}
        </div>
      ) : (
        <p className="rounded-lg bg-white/5 px-2.5 py-2 text-[11px] leading-relaxed text-white/70">{tr('Non hai una casa. Scegli una casa libera qui sotto: si entra dalla sua porta (segnata sulla mappa, tasto E) o da questa app.')}</p>
      )}
      <p className="mt-1 text-[11px] font-semibold uppercase tracking-wide text-white/45">{tr('Case in città')}</p>
      <div className="flex flex-col gap-2">
        {data.houses.map((h) => (
          <div key={h.id} className="rounded-xl border border-white/10 bg-white/5 p-2.5">
            <div className="flex items-start justify-between gap-2">
              <div className="min-w-0">
                <p className="truncate text-sm font-semibold">{h.label}</p>
                <p className="text-[11px] text-white/60">
                  {h.rent > 0 ? tr('Affitto $ {0} / {1} gg', fmt(h.rent), h.days) : tr('Solo acquisto')}{h.buy > 0 ? tr(' · Acquisto $ {0}', fmt(h.buy)) : ''}
                </p>
              </div>
              {h.mine ? <span className="shrink-0 rounded-full bg-emerald-500/20 px-2 py-0.5 text-[10px] font-semibold text-emerald-200">{tr('Tua')}</span>
                : h.occupied ? <span className="shrink-0 rounded-full bg-white/10 px-2 py-0.5 text-[10px] text-white/60">{tr('Occupata')}</span>
                  : h.near ? <span className="shrink-0 rounded-full bg-sky-500/20 px-2 py-0.5 text-[10px] text-sky-200">{tr('Sei alla porta')}</span> : null}
            </div>
            {!h.mine && !h.occupied && (
              <div className="mt-2 flex gap-1.5">
                {h.rent > 0 && (
                  <button disabled={busy || !data.open || !!mine || h.rent > data.money} onClick={() => act('casa:affitta', h.id, tr('Hai affittato: {0}', h.label))} className="flex-1 rounded-lg bg-sky-500 py-1.5 text-[11px] font-semibold text-sky-950 enabled:hover:bg-sky-400 disabled:bg-white/10 disabled:text-slate-400">
                    {tr('Affitta ($ {0})', fmt(h.rent))}
                  </button>
                )}
                {h.buy > 0 && (
                  <button disabled={busy || !data.open || !!mine || h.buy > data.money} onClick={() => act('casa:compra', h.id, tr('Hai comprato: {0}', h.label))} className="flex-1 rounded-lg bg-emerald-500 py-1.5 text-[11px] font-semibold text-emerald-950 enabled:hover:bg-emerald-400 disabled:bg-white/10 disabled:text-slate-400">
                    {tr('Compra ($ {0})', fmt(h.buy))}
                  </button>
                )}
              </div>
            )}
          </div>
        ))}
      </div>
      {msg && <p className={`min-h-4 text-[11px] ${msg.ok ? 'text-emerald-300' : 'text-rose-300'}`} role="status">{msg.text}</p>}
    </div>
  );
}
