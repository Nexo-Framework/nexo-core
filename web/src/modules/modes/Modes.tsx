import { Building2, Car, Crosshair, DoorOpen, Flag, Gamepad2, Swords, TrendingUp, Users } from 'lucide-react';
import { lazy, Suspense, useEffect, useState } from 'react';
import { fetchRpc } from '../../lib/nui';
import type { Mode, ModesResult } from '../../lib/types';
import { closeMenu, notify, openMenu } from '../../store/ui';
import { svelteHost } from '../../svelte/SvelteHost';
import { Shell } from '../Shell';
import { tr } from '../../lib/i18n';

const ComingSoon = lazy(() => import('./ComingSoon.svelte').then((m) => ({ default: svelteHost(m.default) })));

const ICON: Record<string, typeof Car> = { arena: Crosshair, gungame: TrendingUp, duello: Swords, drift: Car, gangwar: Flag };

/** Scelta della modalita' (F5). L'elenco arriva dal server: una modalita' spenta non compare. */
export default function Modes() {
  const [data, setData] = useState<ModesResult | null>(null);
  const [error, setError] = useState('');
  const [page, setPage] = useState<'now' | 'soon'>('now');

  useEffect(() => {
    fetchRpc<ModesResult>('modes:list').then(setData, (e: Error) => setError(e.message));
  }, []);

  const go = async (id: string) => {
    try {
      await fetchRpc('modes:set', id);
      closeMenu();
    } catch (e) {
      notify('error', (e as Error).message);
    }
  };

  return (
    <Shell title={tr('Modalità')} subtitle={tr('Scegli dove giocare')} icon={<Gamepad2 size={18} />} className="w-[860px]" actions={<button onClick={() => openMenu('rp')} className="flex h-8 items-center gap-1.5 rounded-lg border border-white/10 bg-white/5 px-3 text-xs hover:bg-white/10"><Building2 size={13} /> {tr("Vai all'RP")}</button>}>
      <div className="mb-4 grid grid-cols-2 gap-1 rounded-xl bg-black/30 p-1 text-sm" role="tablist">
        {([['now', tr('Gioca ora'), 'React'], ['soon', tr('In arrivo*'), 'Svelte']] as const).map(([id, label, tech]) => (
          <button key={id} role="tab" aria-selected={page === id} onClick={() => setPage(id)} className={`rounded-lg py-2 font-medium transition-colors ${page === id ? 'bg-white/15' : 'text-slate-400 hover:text-white'}`}>
            {label} <span className="ml-1 text-xs font-normal text-slate-400">{tech}</span>
          </button>
        ))}
      </div>
      {/* Altezza minima uguale: cambiando pagina il pannello non salta. */}
      <div className="min-h-[430px]">
      {page === 'soon' && <Suspense fallback={null}><ComingSoon /></Suspense>}
      {page === 'now' && <>
      {error && <p className="py-10 text-center text-sm text-rose-300">{error}</p>}
      {data && data.modes.length === 0 && <p className="py-10 text-center text-sm text-slate-400">{tr('Nessuna modalità accesa sul server.')}</p>}
      <div className="grid grid-cols-3 gap-3">
        {data?.modes.filter((m) => !m.id.startsWith('rp')).map((m) => <Card key={m.id} mode={m} active={m.id === data.current} onGo={() => go(m.id)} />)}
      </div>
      {data && data.current !== 'lobby' && (
        <button onClick={() => go('lobby')} className="mt-4 flex w-full items-center justify-center gap-2 rounded-xl border border-white/10 bg-white/5 py-2.5 text-sm transition-colors hover:bg-white/10">
          <DoorOpen size={16} /> {tr('Torna alla lobby')}
        </button>
      )}
      </>}
      </div>
    </Shell>
  );
}

function Card({ mode, active, onGo }: { mode: Mode; active: boolean; onGo: () => void }) {
  const Icon = ICON[mode.id] ?? Gamepad2;
  const full = mode.players >= mode.max;
  return (
    <button
      onClick={onGo}
      disabled={active || full}
      className={`flex h-44 flex-col rounded-xl border p-4 text-left transition-colors ${active ? 'border-emerald-400/60 bg-emerald-500/10' : 'border-white/10 bg-white/5 enabled:hover:border-emerald-400/50 enabled:hover:bg-white/10'} disabled:cursor-default`}
    >
      <Icon size={26} className="text-emerald-300" />
      <span className="mt-3 text-base font-semibold">{mode.label}</span>
      <span className="mt-1 text-xs leading-relaxed text-slate-400">{mode.desc}</span>
      <span className="mt-auto flex items-center gap-1.5 text-xs text-slate-300">
        <Users size={13} /> {mode.players}/{mode.max}
        {active && <span className="ml-auto text-emerald-300">{tr('Sei qui')}</span>}
        {full && !active && <span className="ml-auto text-amber-300">{tr('Piena')}</span>}
      </span>
    </button>
  );
}
