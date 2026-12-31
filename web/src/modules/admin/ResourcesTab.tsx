import { Download, Play, RotateCw, Search, Square } from 'lucide-react';
import { useEffect, useState } from 'react';
import { fetchRpc } from '../../lib/nui';
import type { ResourceInfo, ResourcesList, UpdateState } from '../../lib/types';
import { tr } from '../../lib/i18n';

/** Scheda Risorse dell'F10: elenco delle risorse con stato e avvio/arresto/riavvio (il server controlla i permessi). */
export function ResourcesTab({ refresh }: { refresh: number }) {
  const [list, setList] = useState<ResourceInfo[]>([]);
  const [search, setSearch] = useState('');
  const [busy, setBusy] = useState('');
  const [update, setUpdate] = useState<UpdateState | null>(null);
  const [ask, setAsk] = useState(''); // riavvio che aspetta la conferma: ferma il gioco a tutti per qualche secondo
  const [loaded, setLoaded] = useState(false);
  const [toast, setToast] = useState<{ ok: boolean; text: string } | null>(null);

  const load = async () => {
    try {
      const r = await fetchRpc<ResourcesList>('admin:resources');
      setList(r.resources);
      setUpdate(r.update);
      setLoaded(true);
    } catch (e) {
      setToast({ ok: false, text: (e as Error).message });
    }
  };
  useEffect(() => { void load(); /* eslint-disable-next-line react-hooks/exhaustive-deps */ }, [refresh]);
  // Il pacchetto può arrivare a pannello aperto, e un riavvio dura qualche secondo.
  useEffect(() => { const t = setInterval(() => void load(), 5000); return () => clearInterval(t); }, []);

  const apply = async () => {
    if (ask !== 'update') { setAsk('update'); return; }
    setAsk('');
    setBusy('update');
    try {
      setUpdate((await fetchRpc<ResourcesList>('admin:update')).update);
      setToast({ ok: true, text: tr('Aggiornamento in corso: resta collegato.') });
    } catch (e) {
      setToast({ ok: false, text: (e as Error).message });
    } finally {
      setBusy('');
    }
  };

  const act = async (name: string, action: 'start' | 'stop' | 'restart') => {
    const base = name === 'ench_core' || name === 'ench_nui';
    if (base && ask !== name) { setAsk(name); return; }
    setAsk('');
    setBusy(name + action);
    try {
      const r = await fetchRpc<ResourcesList>('admin:resource', `${action}|${name}`);
      setList(r.resources);
      if (action === 'restart' && r.update) { setToast({ ok: true, text: tr('Riavvio di {0} in corso: resta collegato.', name) }); return; } // l'esito arriva come notifica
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
  const stateTone = (s: string) => s === 'started' ? 'bg-accent-500/15 text-accent-200' : s === 'stopped' ? 'bg-slate-500/20 text-slate-300' : 'bg-amber-500/15 text-amber-200';

  return (
    <div className="flex flex-col gap-3">
      {update && (
        <div className={`flex items-center gap-3 rounded-xl border px-3 py-2.5 ${update.ready ? 'border-accent-500/40 bg-accent-500/10' : 'border-line bg-inset'}`}>
          <Download size={16} className={update.ready ? 'text-accent-300' : 'text-faint'} />
          <div className="min-w-0 flex-1">
            <p className="text-sm font-medium">{update.busy ? tr('Riavvio in corso...') : update.ready ? tr('Aggiornamento pronto') : update.alive ? tr('Nessun aggiornamento da applicare') : tr('Aggiornamenti a server acceso spenti')}</p>
            <p className={`text-xs ${update.last && !update.ok ? 'text-rose-200' : 'text-dim'}`}>
              {ask === 'update' ? tr('Se cambia la base, tutti tornano alla scelta del personaggio. Nessuno esce dal server.') : !update.alive ? tr('Chiudi e riapri la finestra del server per riattivarli.') : update.last || tr('Si applica qui, senza uscire dal server.')}
            </p>
          </div>
          {update.ready && <button disabled={busy !== '' || update.busy} onClick={() => void apply()} className="shrink-0 rounded-lg bg-accent-500 px-3 py-1.5 text-xs font-semibold text-accent-950 hover:bg-accent-400 disabled:opacity-40">{ask === 'update' ? tr('Conferma') : tr('Applica')}</button>}
        </div>
      )}

      <div className="flex items-center gap-2">
        <label className="flex flex-1 items-center gap-2 rounded-xl border border-line bg-inset px-3 py-2">
          <Search size={14} className="text-faint" />
          <input value={search} onChange={(e) => setSearch(e.target.value)} placeholder={tr('Cerca risorsa...')} className="flex-1 bg-transparent text-sm outline-none placeholder:text-faint" />
        </label>
        <span className="rounded-lg border border-line bg-slot px-3 py-1.5 text-xs tabular-nums text-slate-300">{tr('{0} avviate su {1}', started, list.length)}</span>
      </div>

      <div className="h-[340px] overflow-auto rounded-xl border border-line bg-inset p-2 text-xs">
        {!loaded && <p className="py-8 text-center text-dim">{tr('Caricamento...')}</p>}
        {loaded && rows.length === 0 && <p className="py-8 text-center text-dim">{tr('Nessuna risorsa trovata.')}</p>}
        {rows.map((r) => (
          <div key={r.name} className="flex items-center gap-2 border-b border-white/5 px-2 py-2 last:border-0">
            <span className="min-w-0 flex-1 truncate font-mono text-[12px] text-slate-200">{r.name}</span>
            <span className={`w-24 shrink-0 rounded px-2 py-0.5 text-center text-[11px] ${stateTone(r.state)}`}>{stateLabel(r.state)}</span>
            <div className="flex w-[210px] shrink-0 justify-end gap-1.5">
              {r.protected ? (
                <>
                  <span className="px-2 py-1.5 text-[11px] text-faint">{ask === r.name ? tr('Tutti tornano al personaggio') : tr('Protetta')}</span>
                  {update && r.name !== 'ench_aggiorna' && <button disabled={busy !== '' || update.busy} onClick={() => void act(r.name, 'restart')} className="flex items-center gap-1 rounded-lg border border-line bg-slot px-2.5 py-1.5 text-[11px] hover:bg-slot-hover disabled:opacity-40"><RotateCw size={12} /> {ask === r.name ? tr('Conferma') : tr('Riavvia')}</button>}
                </>
              ) : r.state === 'started' ? (
                <>
                  <button disabled={busy !== ''} onClick={() => void act(r.name, 'restart')} className="flex items-center gap-1 rounded-lg border border-line bg-slot px-2.5 py-1.5 text-[11px] hover:bg-slot-hover disabled:opacity-40"><RotateCw size={12} /> {tr('Riavvia')}</button>
                  <button disabled={busy !== ''} onClick={() => void act(r.name, 'stop')} className="flex items-center gap-1 rounded-lg border border-rose-500/30 bg-rose-500/10 px-2.5 py-1.5 text-[11px] text-rose-200 hover:bg-rose-500/25 disabled:opacity-40"><Square size={12} /> {tr('Ferma')}</button>
                </>
              ) : r.state === 'stopped' || r.state === 'missing' || r.state === 'unknown' ? (
                <button disabled={busy !== ''} onClick={() => void act(r.name, 'start')} className="flex items-center gap-1 rounded-lg bg-accent-500 px-2.5 py-1.5 text-[11px] font-semibold text-accent-950 hover:bg-accent-400 disabled:opacity-40"><Play size={12} /> {tr('Avvia')}</button>
              ) : null}
            </div>
          </div>
        ))}
      </div>
      {toast && <div className={`rounded-lg px-3 py-2 text-xs ${toast.ok ? 'bg-emerald-500/15 text-emerald-200' : 'bg-rose-500/15 text-rose-200'}`}>{toast.text}</div>}
    </div>
  );
}
