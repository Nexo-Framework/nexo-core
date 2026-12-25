import { Building2, DoorOpen, Users } from 'lucide-react';
import { useEffect, useState } from 'react';
import { fetchRpc } from '../../lib/nui';
import type { ModesResult } from '../../lib/types';
import { closeMenu, notify } from '../../store/ui';
import { Shell } from '../Shell';
import { tr } from '../../lib/i18n';

// I numeri veri stanno in src/ench_rp/Server/RpModes.cs e src/ench_core/Server/Items.cs.
const CITY = [
  { id: 'rpfull', title: 'Full RP', lead: tr('Sei il tuo personaggio, sempre.'), tone: 'border-amber-300/40 hover:border-amber-300', chip: 'text-amber-300', rows: [[tr('Regole'), tr('Severe')], [tr('Pistola'), '$ 1.500'], [tr('Se muori'), tr('30 secondi a terra, ospedale $ 100')], [tr('Perdi'), tr('Metà contanti e le armi')], [tr('Fame e sete'), tr('Possono ucciderti')]] },
  { id: 'rpsemi', title: 'Semi RP', lead: tr('La stessa città, con meno pensieri.'), tone: 'border-sky-300/40 hover:border-sky-300', chip: 'text-sky-300', rows: [[tr('Regole'), tr('Libere')], [tr('Pistola'), '$ 400'], [tr('Se muori'), tr('5 secondi, ospedale $ 25')], [tr('Perdi'), tr('Niente altro')], [tr('Fame e sete'), tr('Ti indeboliscono soltanto')]] },
];

/** Pagina a parte per l'RP (F4): due città separate con le stesse strade e regole diverse. */
export default function Rp() {
  const [data, setData] = useState<ModesResult | null>(null);
  const [error, setError] = useState('');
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
    <Shell title="Roleplay" subtitle={tr('Soldi, oggetti e fame del tuo personaggio ti seguono in città')} icon={<Building2 size={18} />} className="w-[820px]">
      {error && <p className="mb-3 text-sm text-rose-300">{error}</p>}
      <div className="grid grid-cols-2 gap-4">
        {CITY.map((c) => {
          const m = data?.modes.find((x) => x.id === c.id);
          const here = data?.current === c.id;
          return (
            <section key={c.id} className={`flex flex-col rounded-2xl border bg-white/5 p-5 transition-colors ${c.tone}`}>
              <div className="flex items-baseline justify-between">
                <h2 className="text-3xl font-bold tracking-tight">{c.title}</h2>
                <span className={`flex items-center gap-1.5 text-sm tabular-nums ${c.chip}`}><Users size={14} /> {m ? `${m.players}/${m.max}` : '...'}</span>
              </div>
              <p className="mt-1 text-sm text-slate-300">{c.lead}</p>
              <dl className="mt-5 flex-1 divide-y divide-white/10 text-sm">
                {c.rows.map(([k, v]) => <div key={k} className="flex justify-between gap-4 py-2"><dt className="shrink-0 text-slate-400">{k}</dt><dd className="text-right font-medium">{v}</dd></div>)}
              </dl>
              <button disabled={!m || here || m.players >= m.max} onClick={() => go(c.id)} className="mt-5 rounded-xl bg-white py-2.5 text-sm font-semibold text-slate-950 enabled:hover:bg-slate-200 disabled:bg-white/15 disabled:text-slate-300">
                {here ? tr('Sei qui') : !m && data ? tr('Spento sul server') : tr('Entra in città')}
              </button>
            </section>
          );
        })}
      </div>
      {data?.current.startsWith('rp') && (
        <button onClick={() => go('lobby')} className="mt-4 flex w-full items-center justify-center gap-2 rounded-xl border border-white/10 bg-white/5 py-2.5 text-sm hover:bg-white/10"><DoorOpen size={16} /> {tr('Torna alla lobby')}</button>
      )}
    </Shell>
  );
}
