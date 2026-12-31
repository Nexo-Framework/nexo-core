import { Check, Plus, Search, Trash2, X } from 'lucide-react';
import { useMemo, useState } from 'react';
import { L, tattoosOf, withTattoos, type Look } from '../../lib/look';
import { MAX_TATTOOS, TATTOO_SETS, TATTOO_ZONES, TATTOOS, ZONE_CAMERA } from '../../lib/tattoos';
import { tr } from '../../lib/i18n';

const PAGE = 60;

interface Props { look: Look; bare: boolean; onBare: (on: boolean) => void; onChange: (look: Look) => void; onAim: (part: string) => void }

/** Tatuaggi del gioco: si cercano per nome, zona o raccolta e si vedono subito sul personaggio, senza vestiti. */
export function TattooTab({ look, bare, onBare, onChange, onAim }: Props) {
  const [query, setQuery] = useState('');
  const [zone, setZone] = useState(-1);
  const [set, setSet] = useState(-1);
  const [limit, setLimit] = useState(PAGE);
  const worn = tattoosOf(look);
  const body = look[L.sex] === 0 ? 1 : 2;

  const found = useMemo(() => {
    const q = query.trim().toLowerCase();
    return TATTOOS.filter((t) => t.bodies & body && (zone < 0 || t.zone === zone) && (set < 0 || t.set === set) && (!q || `${t.name} ${TATTOO_SETS[t.set]}`.toLowerCase().includes(q)));
  }, [query, zone, set, body]);

  const toggle = (id: number) => {
    onAim(ZONE_CAMERA[TATTOOS[id].zone]);
    onChange(withTattoos(look, worn.includes(id) ? worn.filter((x) => x !== id) : [...worn, id]));
  };
  const chip = (on: boolean) => `rounded-lg px-2.5 py-1 text-xs ${on ? 'bg-accent-500 font-semibold text-accent-950' : 'bg-white/10 text-slate-300 hover:bg-white/20'}`;
  const field = 'w-full rounded-lg border border-line bg-inset py-2 text-sm text-white outline-none focus:border-accent-400';

  return (
    <>
      <button role="switch" aria-checked={!bare} onClick={() => onBare(!bare)} className="flex w-full items-center justify-between rounded-lg text-sm text-slate-300 hover:text-white">
        {tr('Mostra i vestiti')}
        <span className={`flex h-5 w-9 rounded-full p-0.5 transition-colors ${bare ? 'bg-black/50' : 'bg-accent-500'}`}><i className={`h-4 w-4 rounded-full bg-white transition-transform ${bare ? '' : 'translate-x-4'}`} /></span>
      </button>

      <div>
        <div className="flex items-center justify-between text-sm">
          <h2 className="font-semibold">{tr('Sul personaggio: {0} di {1}', worn.length, MAX_TATTOOS)}</h2>
          {worn.length > 0 && <button onClick={() => onChange(withTattoos(look, []))} className="flex items-center gap-1 rounded-lg px-2 py-1 text-xs text-slate-300 hover:bg-white/10 hover:text-white"><Trash2 size={13} /> {tr('Togli tutti')}</button>}
        </div>
        {worn.length === 0
          ? <p className="mt-2 text-xs text-dim">{tr("Nessun tatuaggio: scegline uno dall'elenco.")}</p>
          : (
            <div className="mt-2 flex flex-wrap gap-1.5">
              {worn.map((id) => (
                <button key={id} onClick={() => toggle(id)} aria-label={tr('Togli {0}', TATTOOS[id].name)} className="flex items-center gap-1 rounded-lg bg-slot px-2 py-1 text-xs hover:bg-slot-hover">{TATTOOS[id].name} <X size={12} className="text-dim" /></button>
              ))}
            </div>
          )}
      </div>

      <div className="space-y-2 border-t border-line pt-4">
        <label className="relative block">
          <Search size={15} className="pointer-events-none absolute left-3 top-1/2 -translate-y-1/2 text-dim" />
          <input type="text" value={query} onChange={(e) => { setQuery(e.target.value); setLimit(PAGE); }} placeholder={tr('Cerca un tatuaggio')} aria-label={tr('Cerca un tatuaggio')} className={`${field} pl-9 pr-3`} />
        </label>
        <select value={set} onChange={(e) => { setSet(Number(e.target.value)); setLimit(PAGE); }} aria-label={tr('Raccolta')} className={`${field} px-3`}>
          <option value={-1}>{tr('Tutte le raccolte')}</option>
          {TATTOO_SETS.map((label, i) => <option key={label} value={i}>{label}</option>)}
        </select>
        <div className="flex flex-wrap gap-1.5">
          <button aria-pressed={zone < 0} onClick={() => { setZone(-1); setLimit(PAGE); onAim('body'); }} className={chip(zone < 0)}>{tr('Tutte')}</button>
          {TATTOO_ZONES.map((label, i) => <button key={label} aria-pressed={zone === i} onClick={() => { setZone(i); setLimit(PAGE); onAim(ZONE_CAMERA[i]); }} className={chip(zone === i)}>{label}</button>)}
        </div>
      </div>

      <div className="space-y-1.5">
        {found.slice(0, limit).map((t) => {
          const on = worn.includes(t.id);
          return (
            <button key={t.id} aria-pressed={on} disabled={!on && worn.length >= MAX_TATTOOS} onClick={() => toggle(t.id)} className={`flex w-full items-center gap-2 rounded-lg px-3 py-2 text-left disabled:opacity-35 ${on ? 'bg-accent-500/20' : 'bg-slot enabled:hover:bg-slot-hover'}`}>
              <span className="min-w-0 flex-1">
                <span className="block truncate text-sm">{t.name}</span>
                <span className="block text-xs text-dim">{TATTOO_SETS[t.set]} · {TATTOO_ZONES[t.zone]}</span>
              </span>
              {on ? <Check size={16} className="text-accent-300" /> : <Plus size={16} className="text-dim" />}
            </button>
          );
        })}
        {found.length === 0 && <p className="py-4 text-center text-sm text-dim">{tr('Nessun tatuaggio trovato')}</p>}
        {found.length > limit && <button onClick={() => setLimit(limit + PAGE)} className="w-full rounded-lg bg-white/10 py-2 text-sm hover:bg-white/20">{tr('Mostra altri ({0})', found.length - limit)}</button>}
      </div>
    </>
  );
}
