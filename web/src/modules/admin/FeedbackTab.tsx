import { useEffect, useState } from 'react';
import { GUIDE } from '../../lib/guide';
import { tr } from '../../lib/i18n';
import { fetchRpc } from '../../lib/nui';
import type { FeedbackKind, FeedbackList } from '../../lib/types';

const TITLES: Record<string, string> = Object.fromEntries(GUIDE.flatMap((g) => g.items.map((i) => [i.id, i.title])));
const FILTERS: { id: FeedbackKind | ''; label: string }[] = [
  { id: '', label: tr('Tutte') }, { id: 'no', label: tr('Non va') }, { id: 'idea', label: tr('Idee e problemi') }, { id: 'ok', label: tr('Funziona') },
];
const TONE: Record<FeedbackKind, string> = { ok: 'text-emerald-300', no: 'text-rose-300', idea: 'text-amber-200' };
const LABEL: Record<FeedbackKind, string> = { ok: tr('Funziona'), no: tr('Non va'), idea: tr('Idea') };

/** F10 > Note: quello che i giocatori scrivono nella guida (F1), con il conto per funzionalita'. */
export function FeedbackTab({ refresh }: { refresh: number }) {
  const [kind, setKind] = useState<FeedbackKind | ''>('');
  const [search, setSearch] = useState('');
  const [data, setData] = useState<FeedbackList | null>(null);
  const [error, setError] = useState('');

  const load = () => fetchRpc<FeedbackList>('admin:feedback', kind, 200).then((d) => { setData(d); setError(''); }, (e: Error) => setError(e.message));
  useEffect(() => { void load(); /* eslint-disable-next-line react-hooks/exhaustive-deps */ }, [kind, refresh]);

  const toggle = async (id: number) => {
    try {
      await fetchRpc('admin:feedbackDone', '', id);
      setData((d) => d && { ...d, rows: d.rows.map((r) => (r.id === id ? { ...r, state: r.state === 'open' ? 'done' : 'open' } : r)) });
    } catch (e) {
      setError((e as Error).message);
    }
  };

  const f = search.trim().toLowerCase();
  const rows = (data?.rows ?? []).filter((r) => !f || `${r.name} ${TITLES[r.topic] ?? r.topic} ${r.text}`.toLowerCase().includes(f));

  return (
    <div className="flex flex-col gap-3 text-sm">
      <div className="flex items-center gap-1.5">
        {FILTERS.map((x) => (
          <button key={x.id} aria-pressed={kind === x.id} onClick={() => setKind(x.id)} className={`rounded-lg px-3 py-1.5 text-xs ${kind === x.id ? 'bg-white/20 font-semibold' : 'bg-white/5 text-slate-300 hover:bg-white/10'}`}>{x.label}</button>
        ))}
        <input value={search} onChange={(e) => setSearch(e.target.value)} placeholder={tr('Cerca...')} aria-label={tr('Cerca...')} className="ml-2 min-w-0 flex-1 rounded-lg border border-white/10 bg-black/30 px-3 py-1.5 text-xs outline-none focus:border-emerald-400" />
      </div>
      <div className="grid h-[350px] grid-cols-[1fr_250px] gap-3">
        <div className="overflow-auto rounded-xl border border-white/10 bg-black/20 px-3">
          {data && rows.length === 0 && <p className="py-8 text-center text-slate-400">{tr('Nessuna nota. I giocatori le scrivono nella guida, con F1.')}</p>}
          {rows.map((r) => (
            <div key={r.id} className={`flex items-start justify-between gap-3 border-b border-white/5 py-2.5 last:border-0 ${r.state === 'done' ? 'opacity-50' : ''}`}>
              <div className="min-w-0">
                <p><span className={`font-semibold ${TONE[r.kind]}`}>{LABEL[r.kind]}</span>{r.topic && ` ${TITLES[r.topic] ?? r.topic}`}</p>
                {r.text && <p className="mt-0.5 break-words text-slate-100">{r.text}</p>}
                <p className="mt-0.5 text-xs text-slate-400">{tr('{0}, {1} UTC', r.name, r.when)}</p>
              </div>
              <button onClick={() => void toggle(r.id)} className="shrink-0 rounded-lg border border-white/10 bg-white/5 px-3 py-1.5 text-xs hover:bg-white/10">{r.state === 'open' ? tr('Segna fatta') : tr('Riapri')}</button>
            </div>
          ))}
        </div>
        <div className="overflow-auto rounded-xl border border-white/10 bg-black/20 p-3">
          <h3 className="mb-2 text-xs text-slate-400">{tr('Quanti dicono che va e quanti no')}</h3>
          {data?.topics.map((t) => (
            <div key={t.id} className="flex items-baseline gap-3 py-1 text-xs">
              <span className="min-w-0 flex-1">{TITLES[t.id] ?? t.id}</span>
              <span className="tabular-nums text-emerald-300" title={tr('Funziona')}>{t.ok}</span>
              <span className="tabular-nums text-rose-300" title={tr('Non va')}>{t.no}</span>
            </div>
          ))}
        </div>
      </div>
      {error ? <p className="text-xs text-rose-300">{error}</p> : data && <p className="text-xs text-slate-400">{tr('{0} note salvate. Per Excel: ench_core/{1}, con anche le segnalazioni.', data.total, data.file)}</p>}
    </div>
  );
}
