import { Briefcase, UserMinus } from 'lucide-react';
import { useState } from 'react';
import { fetchRpc } from '../../lib/nui';
import type { AdminJob, AdminPlayer } from '../../lib/types';
import { tr } from '../../lib/i18n';

const FIELD = 'min-w-0 flex-1 rounded-lg border border-line bg-slate-900 px-2 py-1.5 text-xs outline-none focus:border-accent-400';

/** Dai, cambia o togli il lavoro di un giocatore (F10 > Giocatori e Comandi). Il permesso "economia" lo ricontrolla ench_jobs. */
export function JobRow({ player, jobs, onDone }: { player?: AdminPlayer; jobs: AdminJob[]; onDone: (ok: boolean, text: string) => void }) {
  const [job, setJob] = useState(player?.job ?? '');
  const [grade, setGrade] = useState(player?.grade ?? 0);
  const [busy, setBusy] = useState(false);
  const chosen = jobs.find((j) => j.id === job);
  const now = jobs.find((j) => j.id === player?.job);
  const nowText = !player?.job ? tr('nessuno') : now ? `${now.label}, ${now.grades[player.grade ?? 0] ?? player.grade}` : player.job;

  const send = async (args: string) => {
    if (!player || busy) return;
    setBusy(true);
    try {
      onDone(true, (await fetchRpc<{ output: string }>('jobs:admin', `${player.id} ${args}`)).output);
    } catch (e) {
      onDone(false, (e as Error).message);
    } finally {
      setBusy(false);
    }
  };

  return (
    <div className="flex flex-col gap-1.5">
      {player && <p className="truncate px-1 text-[11px] text-dim">{tr('Lavoro di adesso: {0}', nowText)}</p>}
      <div className="flex gap-1.5">
        <select value={chosen ? job : ''} onChange={(e) => { setJob(e.target.value); setGrade(0); }} aria-label={tr('Lavoro')} className={FIELD}>
          <option value="" disabled>{tr('Scegli un lavoro')}</option>
          {jobs.map((j) => <option key={j.id} value={j.id}>{j.label}</option>)}
        </select>
        {chosen && (
          <select value={grade} onChange={(e) => setGrade(Number(e.target.value))} aria-label={tr('Grado')} className={FIELD}>
            {chosen.grades.map((g, i) => <option key={g + i} value={i}>{g}</option>)}
          </select>
        )}
      </div>
      <div className="flex gap-1.5">
        <button type="button" disabled={busy || !player || !chosen} onClick={() => void send(`${job} ${grade}`)} className="flex flex-1 items-center justify-center gap-1.5 rounded-lg border border-accent-500/30 bg-accent-500/15 px-2.5 py-1.5 text-[11px] font-semibold text-accent-200 hover:bg-accent-500/25 disabled:opacity-40"><Briefcase size={13} /> {tr('Dai lavoro')}</button>
        <button type="button" disabled={busy || !player?.job} onClick={() => void send('nessuno')} className="flex flex-1 items-center justify-center gap-1.5 rounded-lg border border-rose-500/30 bg-rose-500/10 px-2.5 py-1.5 text-[11px] font-semibold text-rose-200 hover:bg-rose-500/20 disabled:opacity-40"><UserMinus size={13} /> {tr('Togli lavoro')}</button>
      </div>
    </div>
  );
}
