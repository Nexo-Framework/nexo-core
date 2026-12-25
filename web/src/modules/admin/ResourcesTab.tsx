import { Play, RotateCw, Search, Square } from 'lucide-react';
import { useEffect, useState } from 'react';
import { fetchRpc } from '../../lib/nui';
import type { ResourceInfo, ResourcesList } from '../../lib/types';
import { tr } from '../../lib/i18n';

/** Scheda Risorse dell'F10: elenco delle risorse con stato e avvio/arresto/riavvio (il server controlla i permessi). */
export function ResourcesTab({ refresh }: { refresh: number }) {
  const [list, setList] = useState<ResourceInfo[]>([]);
  const [search, setSearch] = useState('');
  const [busy, setBusy] = useState('');
  const [loaded, setLoaded] = useState(false);
  const [toast, setToast] = useState<{ ok: boolean; text: string } | null>(null);

  const load = async () => {
    try {
      setList((await fetchRpc<ResourcesList>('admin:resources')).resources);
      setLoaded(true);
    } catch (e) {
      setToast({ ok: false, text: (e as Error).message });
    }
  };
  useEffect(() => { void load(); /* eslint-disable-next-line react-hooks/exhaustive-deps */ }, [refresh]);

  const act = async (name: string, action: 'start' | 'stop' | 'restart') => {
    setBusy(name + action);
    try {
      const r = await fetchRpc<ResourcesList>('admin:resource', `${action}|${name}`);
      setList(r.resources);
      await new Promise((done) => setTimeout(done, 900)); // lo stato vero arriva un attimo dopo il comando
      const now = (await fetchRpc<ResourcesList>('admin:resources')).resources;
      setList(now);
      const state = now.find((x) => x.name === name)?.state ?? '';
      if (state === (action === 'stop' ? 'stopped' : 'started')) setToast({ ok: true, text: tr('Risorsa {0}: {1}', name, tr(action === 'start' ? 'avviata' : action === 'stop' ? 'fermata' : 'riavviata')) });
      else setToast({ ok: false, text: tr('Risorsa {0}: {1}. Guarda la console del server.', name, stateLabel(state)) });
    } catch (e) {
      setToast({ ok: false, text: (e as Error).message });
    } finally {
      setBusy('');
    }
  };

  const q = search.trim().toLowerCase();
  const rows = list.filter((r) => !q || r.name.toLowerCase().includes(q));
  const started = list.filter((r) => r.state === 'started').length;
  const stateLabel = (s: string) => s === 'started' ? tr('Avviata') : s === 'stopped' ? tr('Fermata') : s === 'starting' ? tr('In avvio') : s === 'stopping' ? tr('In arresto') : tr('Sconosciuta');
  const stateTone = (s: string) => s === 'started' ? 'bg-emerald-500/15 text-emerald-200' : s === 'stopped' ? 'bg-slate-500/20 text-slate-300' : 'bg-amber-500/15 text-amber-200';

  return (
    <div className="flex flex-col gap-3">
      <div className="flex items-center gap-2">
        <label className="flex flex-1 items-center gap-2 rounded-xl border border-white/10 bg-black/20 px-3 py-2">
          <Search size={14} className="text-slate-500" />
          <input value={search} onChange={(e) => setSearch(e.target.value)} placeholder={tr('Cerca risorsa...')} className="flex-1 bg-transparent text-sm outline-none placeholder:text-slate-500" />
        </label>
        <span className="rounded-lg border border-white/10 bg-white/5 px-3 py-1.5 text-xs tabular-nums text-slate-300">{tr('{0} avviate su {1}', started, list.length)}</span>
      </div>

      <div className="h-[340px] overflow-auto rounded-xl border border-white/10 bg-black/20 p-2 text-xs">
        {!loaded && <p className="py-8 text-center text-slate-400">{tr('Caricamento...')}</p>}
        {loaded && rows.length === 0 && <p className="py-8 text-center text-slate-400">{tr('Nessuna risorsa trovata.')}</p>}
        {rows.map((r) => (
          <div key={r.name} className="flex items-center gap-2 border-b border-white/5 px-2 py-2 last:border-0">
            <span className="min-w-0 flex-1 truncate font-mono text-[12px] text-slate-200">{r.name}</span>
            <span className={`w-24 shrink-0 rounded px-2 py-0.5 text-center text-[11px] ${stateTone(r.state)}`}>{stateLabel(r.state)}</span>
            <div className="flex w-[210px] shrink-0 justify-end gap-1.5">
              {r.protected ? (
                <span className="px-2 py-1 text-[11px] text-slate-500">{tr('Protetta')}</span>
              ) : r.state === 'started' ? (
                <>
                  <button disabled={busy !== ''} onClick={() => void act(r.name, 'restart')} className="flex items-center gap-1 rounded-lg border border-white/10 bg-white/5 px-2.5 py-1.5 text-[11px] hover:bg-white/10 disabled:opacity-40"><RotateCw size={12} /> {tr('Riavvia')}</button>
                  <button disabled={busy !== ''} onClick={() => void act(r.name, 'stop')} className="flex items-center gap-1 rounded-lg border border-rose-500/30 bg-rose-500/10 px-2.5 py-1.5 text-[11px] text-rose-200 hover:bg-rose-500/25 disabled:opacity-40"><Square size={12} /> {tr('Ferma')}</button>
                </>
              ) : r.state === 'stopped' || r.state === 'missing' || r.state === 'unknown' ? (
                <button disabled={busy !== ''} onClick={() => void act(r.name, 'start')} className="flex items-center gap-1 rounded-lg bg-emerald-500 px-2.5 py-1.5 text-[11px] font-semibold text-emerald-950 hover:bg-emerald-400 disabled:opacity-40"><Play size={12} /> {tr('Avvia')}</button>
              ) : null}
            </div>
          </div>
        ))}
      </div>
      {toast && <div className={`rounded-lg px-3 py-2 text-xs ${toast.ok ? 'bg-emerald-500/15 text-emerald-200' : 'bg-rose-500/15 text-rose-200'}`}>{toast.text}</div>}
    </div>
  );
}
