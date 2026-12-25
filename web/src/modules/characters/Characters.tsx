import { Play, Plus, Trash2, UserRound } from 'lucide-react';
import { useEffect, useState } from 'react';
import { fetchNui, fetchRpc } from '../../lib/nui';
import type { Character, CharList } from '../../lib/types';
import { CreatorPanel } from './Creator';
import { locale, tr } from '../../lib/i18n';

const money = (n: number) => '$ ' + n.toLocaleString(locale());

/** Scelta del personaggio all'ingresso. Il personaggio selezionato si vede davvero nel gioco, al centro dello schermo. */
export default function Characters() {
  const [list, setList] = useState<CharList | null>(null);
  const [slot, setSlot] = useState(0);
  const [creating, setCreating] = useState(false);
  const [confirm, setConfirm] = useState('');
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);

  const load = async (keep?: number) => {
    try {
      const r = await fetchRpc<CharList>('char:list');
      setList(r);
      setSlot(keep ?? Math.max(0, r.slots.findIndex(Boolean)));
      if (r.slots.every((s) => !s)) setCreating(true); // prima volta: dritto alla creazione
    } catch (e) {
      setError((e as Error).message);
    }
  };
  useEffect(() => void load(), []);

  const current = list?.slots[slot] ?? null;
  useEffect(() => {
    if (current) fetchNui('look', { look: current.look }).catch(() => undefined);
    setConfirm('');
  }, [current]);

  const call = async (name: string, after?: () => void) => {
    setError('');
    setBusy(true);
    try {
      await fetchRpc(name, '', slot);
      after?.();
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setBusy(false);
    }
  };

  if (creating && list) {
    const empty = list.slots.every((s) => !s);
    return <CreatorPanel list={list} slot={slot} onCancel={empty ? undefined : () => { setCreating(false); void load(); }} />;
  }

  return (
    <div className="menu-enter fixed inset-y-0 left-0 flex w-[400px] flex-col justify-center bg-gradient-to-r from-slate-950 via-slate-950/85 to-transparent px-8 font-sans text-slate-100">
      <h1 className="text-3xl font-bold tracking-tight">{tr('Chi vuoi essere?')}</h1>
      <p className="mt-1 text-sm text-slate-300">{tr('Ogni personaggio ha i suoi soldi, oggetti e statistiche.')}</p>

      <div className="mt-6 flex flex-col gap-2">
        {list?.slots.map((c, i) => c
          ? <Card key={i} c={c} selected={i === slot} onClick={() => setSlot(i)} />
          : (
            <button key={i} onClick={() => { setSlot(i); setCreating(true); }} className="flex items-center gap-3 rounded-xl border border-dashed border-white/20 px-4 py-3.5 text-left text-sm text-slate-300 hover:border-emerald-400/60 hover:text-white">
              <Plus size={18} /> {tr('Crea un personaggio')}
            </button>
          ))}
        {!list && !error && <p className="text-sm text-slate-400">{tr('Caricamento…')}</p>}
      </div>

      {current && (
        <div className="mt-6 flex gap-2">
          <button disabled={busy} onClick={() => call('char:play')} className="flex flex-1 items-center justify-center gap-2 rounded-xl bg-emerald-500 py-3 font-semibold text-emerald-950 enabled:hover:bg-emerald-400 disabled:opacity-60">
            <Play size={17} fill="currentColor" /> {tr('Gioca')}
          </button>
          <button disabled={busy} onClick={() => setConfirm(confirm === '' ? ' ' : '')} aria-label={tr('Elimina personaggio')} className="rounded-xl border border-white/15 px-4 text-slate-300 hover:border-rose-400/60 hover:text-rose-300"><Trash2 size={17} /></button>
        </div>
      )}
      {current && confirm !== '' && (
        <div className="mt-3 rounded-xl border border-rose-500/30 bg-rose-950/60 p-3 text-sm">
          <label className="block text-rose-100">{tr('Per eliminare {0} con tutti i suoi soldi e oggetti, scrivi il suo nome.', current.name)}
            <input autoFocus value={confirm.trimStart()} onChange={(e) => setConfirm(e.target.value || ' ')} className="mt-2 w-full rounded-lg border border-white/15 bg-black/40 px-3 py-2 outline-none focus:border-rose-400" />
          </label>
          <button disabled={busy || confirm.trim().toLowerCase() !== current.name.toLowerCase()} onClick={() => call('char:delete', () => void load())} className="mt-2 w-full rounded-lg bg-rose-600 py-2 font-medium enabled:hover:bg-rose-500 disabled:opacity-40">{tr('Elimina per sempre')}</button>
        </div>
      )}
      {error && <p className="mt-3 rounded-lg bg-rose-950/80 px-3 py-2 text-sm text-rose-200">{error}</p>}
    </div>
  );
}

function Card({ c, selected, onClick }: { c: Character; selected: boolean; onClick: () => void }) {
  return (
    <button onClick={onClick} className={`flex items-center gap-3 rounded-xl border px-4 py-3 text-left ${selected ? 'border-emerald-400 bg-emerald-500/15' : 'border-white/10 bg-slate-950/60 hover:bg-white/10'}`}>
      <UserRound size={20} className={selected ? 'text-emerald-300' : 'text-slate-400'} />
      <span className="min-w-0 flex-1">
        <span className="block truncate font-semibold">{c.name}</span>
        <span className="text-xs tabular-nums text-slate-400">{tr('{0} eliminazioni, {1} morti', c.kills, c.deaths)}</span>
      </span>
      <span className="font-mono text-sm tabular-nums text-emerald-300">{money(c.cash + c.bank)}</span>
    </button>
  );
}
