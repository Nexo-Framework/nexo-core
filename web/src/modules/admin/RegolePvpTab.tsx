import { useEffect, useState } from 'react';
import { locale, tr } from '../../lib/i18n';
import { fetchRpc } from '../../lib/nui';

interface Row { chi: string; id: number; nome: string; mirino: boolean; mod: boolean; esito: 'nessuno' | 'attesa' | 'ok' | 'mod' | 'fuori'; dettaglio: string }
interface Rules { senzaMirino: boolean; riferimento?: { nome: string; quando: number }; giocatori: Row[] }

const STATE: Record<Row['esito'], [string, string]> = {
  nessuno: [tr('Controllo spento'), 'text-dim'],
  attesa: [tr('Controllo in corso'), 'text-amber-300'],
  ok: [tr('File originali'), 'text-emerald-300'],
  mod: [tr('File modificati'), 'text-rose-300'],
  fuori: [tr('Non collegato'), 'text-dim'],
};

/** Scheda Regole PvP dell'F10 (risorsa nexo_regole_pvp): chi può avere il mirino e chi può entrare nel PvP con le sue mod. */
export function RegolePvpTab({ refresh }: { refresh: number }) {
  const [rules, setRules] = useState<Rules | null>(null);
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);

  useEffect(() => {
    let alive = true;
    const load = () => fetchRpc<Rules>('regole:list').then((r) => { if (alive) { setRules(r); setError(''); } }, (e) => { if (alive) setError((e as Error).message); });
    void load();
    const timer = setInterval(load, 5000);
    return () => { alive = false; clearInterval(timer); };
  }, [refresh]);

  const send = async (name: string, s = '', n = 0) => {
    setBusy(true);
    try { setRules(await fetchRpc<Rules>(name, s, n)); setError(''); }
    catch (e) { setError((e as Error).message); }
    setBusy(false);
  };

  if (!rules) return <p className="py-8 text-center text-xs text-dim">{error || tr('Caricamento...')}</p>;
  const ref = rules.riferimento;
  const flag = (p: Row, key: 'mirino' | 'mod', label: string) => (
    <label className="flex w-28 items-center gap-1.5">
      <input type="checkbox" checked={p[key]} disabled={busy} aria-label={`${label}: ${p.nome}`} onChange={(e) => void send('regole:set', `${p.chi}|${key}|${e.target.checked ? 1 : 0}`)} className="accent-accent-500" />
      {label}
    </label>
  );
  return (
    <div className="flex flex-col gap-3 text-xs">
      <p className="text-[11px] leading-relaxed text-dim">
        {rules.senzaMirino ? tr('Nel PvP nessuno ha il mirino, tranne chi scegli qui.') : tr('Nel PvP e nella Gang War tutti hanno il mirino, tranne chi togli qui.')}{' '}
        {tr('Nella lobby entrano tutti: il controllo delle mod si fa prima del PvP.')}
      </p>
      <div className="flex items-center gap-3 rounded-xl border border-line bg-inset px-3 py-2">
        <p className="flex-1 leading-relaxed">
          {ref ? tr('Gioco di riferimento: {0}, letto il {1}', ref.nome, new Date(ref.quando * 1000).toLocaleString(locale())) : tr('Controllo mod spento: scegli un giocatore con il gioco senza mod e premi "Usa come riferimento".')}
        </p>
        {ref && <button disabled={busy} onClick={() => void send('regole:riferimento')} className="rounded-lg border border-line bg-slot px-3 py-1.5 enabled:hover:bg-slot-hover">{tr('Spegni il controllo')}</button>}
      </div>
      {error && <div role="alert" className="rounded-lg bg-rose-500/15 px-3 py-2 text-rose-200">{error}</div>}
      <section className="rounded-xl border border-line bg-inset px-3 py-1">
        {rules.giocatori.length === 0 && <p className="py-4 text-center text-dim">{tr('Nessun giocatore')}</p>}
        {rules.giocatori.map((p) => (
          <div key={p.chi} className="flex items-center gap-3 border-t border-line/50 py-2 first:border-t-0">
            <div className="min-w-0 flex-1">
              <div className="truncate font-semibold">{p.nome}{p.id > 0 && <span className="ml-1.5 font-mono text-dim">{p.id}</span>}</div>
              <div className={`truncate text-[11px] ${STATE[p.esito][1]}`} title={p.dettaglio}>{STATE[p.esito][0]}{p.dettaglio && ` (${p.dettaglio})`}</div>
            </div>
            {flag(p, 'mirino', tr('Con mirino'))}
            {flag(p, 'mod', tr('Con le mod'))}
            <button disabled={busy || p.id === 0} onClick={() => void send('regole:riferimento', '', p.id)} className="rounded-lg border border-line bg-slot px-2.5 py-1 enabled:hover:bg-slot-hover disabled:opacity-30">{tr('Usa come riferimento')}</button>
          </div>
        ))}
      </section>
    </div>
  );
}
