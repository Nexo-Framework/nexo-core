import { Check, RefreshCw, User, X } from 'lucide-react';
import { useEffect, useState } from 'react';
import { fetchRpc } from '../../lib/nui';
import { tr } from '../../lib/i18n';
import type { Bag } from '../../lib/types';
import { catClass, ItemIcon } from './parts';
import { entries, kg } from './rules';

interface Person { id: number; name: string }

/** Semi RP: si scelgono più oggetti, quanti pezzi e a chi. Passano tutti insieme o nessuno: lo decide il server. */
export function GiveDialog({ bag, first, onClose, onDone }: { bag: Bag; first: number | null; onClose: () => void; onDone: (bag: Bag) => void }) {
  const list = entries({ ...bag, box: null }).filter((e) => !e.def.keep);
  const [picked, setPicked] = useState<Record<number, number>>(() => { const e = list.find((x) => x.i === first); return e ? { [e.i]: e.item.count } : {}; });
  const [people, setPeople] = useState<Person[] | null>(null);
  const [who, setWho] = useState(0);
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);

  const look = () => fetchRpc<{ players: Person[] }>('inv:near').then((r) => {
    setPeople(r.players);
    setWho((w) => (r.players.some((p) => p.id === w) ? w : r.players[0]?.id ?? 0));
  }).catch((e: Error) => setError(e.message));
  useEffect(() => { void look(); const t = setInterval(look, 2000); return () => clearInterval(t); }, []);

  const chosen = list.filter((e) => picked[e.i]);
  const set = (i: number, n: number, max: number) => setPicked((p) => { const next = { ...p }; if (n < 1) delete next[i]; else next[i] = Math.min(max, n); return next; });
  const send = async () => {
    setBusy(true); setError('');
    try { onDone(await fetchRpc<Bag>('inv:give', `${who}|${chosen.map((e) => `${e.i}:${Math.min(picked[e.i]!, e.item.count)}:${e.item.name}`).join(',')}`)); }
    catch (e) { setError((e as Error).message); setBusy(false); }
  };

  return (
    <div className="give-back" onClick={onClose}>
      <div className="give-box" role="dialog" aria-label={tr('Dai oggetti')} onClick={(e) => e.stopPropagation()}>
        <header><h3>{tr('Dai oggetti')}</h3><p>{tr('Scegli che cosa, quanti pezzi e a chi.')}</p><button className="detail-close" onClick={onClose} aria-label={tr('Chiudi')}><X /></button></header>
        <div className="give-cols">
          <div className="give-items">
            {list.length === 0 && <p className="give-none">{tr('Non hai niente da dare')}</p>}
            {list.map((e) => (
              <div key={e.i} className={`give-row ${catClass(e.item)} ${picked[e.i] ? 'on' : ''}`}>
                <button className="give-pick" aria-pressed={!!picked[e.i]} onClick={() => set(e.i, picked[e.i] ? 0 : e.item.count, e.item.count)}>
                  <i className="give-check">{picked[e.i] ? <Check strokeWidth={3} /> : null}</i>
                  <ItemIcon item={e.item} def={e.def} />
                  <span><b>{e.def.label}</b><small>{e.where}, {kg(e.def.grams * e.item.count)} kg</small></span>
                </button>
                {picked[e.i] && e.item.count > 1 ? (
                  <span className="qty"><button onClick={() => set(e.i, picked[e.i]! - 1, e.item.count)}>−</button><b>{picked[e.i]}<small>/{e.item.count}</small></b><button onClick={() => set(e.i, picked[e.i]! + 1, e.item.count)}>+</button></span>
                ) : <span className="give-count">x{e.item.count}</span>}
              </div>
            ))}
          </div>
          <div className="give-people">
            <h4>{tr('Vicino a te')} <button className="head-btn" onClick={() => void look()} aria-label={tr('Aggiorna')}><RefreshCw size={13} /></button></h4>
            {people?.length === 0 && <p className="give-none">{tr('Nessuno abbastanza vicino. Avvicinati e aspetta un attimo.')}</p>}
            {people?.map((p) => <button key={p.id} className={`give-person ${who === p.id ? 'on' : ''}`} aria-pressed={who === p.id} onClick={() => setWho(p.id)}><User size={16} /> {p.name}</button>)}
          </div>
        </div>
        {error && <p className="give-error" role="status">{error}</p>}
        <footer>
          <span>{tr('{0} scelti, {1} kg', chosen.length, kg(chosen.reduce((s, e) => s + e.def.grams * Math.min(picked[e.i]!, e.item.count), 0)))}</span>
          <button className="action-btn primary" disabled={busy || !who || chosen.length === 0} onClick={() => void send()}>{who && people ? tr('Dai a {0}', people.find((p) => p.id === who)?.name ?? '') : tr('Dai')}</button>
        </footer>
      </div>
    </div>
  );
}
