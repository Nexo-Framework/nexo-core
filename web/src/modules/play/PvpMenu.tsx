import { Crosshair, LogOut, Map as MapIcon, Swords, Users, type LucideIcon } from 'lucide-react';
import { useEffect, useState } from 'react';
import { tr } from '../../lib/i18n';
import { toMod } from '../../lib/nui';
import { uiSound } from '../../lib/uiSounds';
import { usePlay, type PvpSelected } from '../../store/play';
import { Hub } from '../modes/Hub';
import { KitPicker } from './KitPicker';
import { RoundPicker } from './RoundPicker';
import './play.css';

const SIZES: { size: number; icon: LucideIcon; text: string }[] = [
  { size: 1, icon: Swords, text: tr('Uno contro uno') },
  { size: 2, icon: Users, text: tr('Due contro due') },
  { size: 3, icon: Users, text: tr('Tre contro tre') },
];

const CATS: { id: string; label: string }[] = [
  { id: 'all', label: tr('Tutte') },
  { id: 'lungo', label: tr('Lungo raggio') },
  { id: 'corto', label: tr('Corto raggio') },
  { id: 'duello', label: tr('1v1 / 2v2') },
  { id: 'ffa', label: tr('Tutti contro tutti') },
  { id: 'gov', label: tr('Governo') },
];

const CAT_LABEL: Record<string, string> = {
  lungo: tr('Lungo raggio'),
  corto: tr('Corto raggio'),
  duello: tr('1v1 / 2v2'),
  ffa: tr('Tutti contro tutti'),
  gov: tr('Governo'),
};

/** Menu di PvP Mappe (F6): mappa, formato 1v1/2v2/3v3, una sola arma e coda. Si chiude da solo quando parte il match. */
export default function PvpMenu() {
  const view = usePlay((s) => s.pvp);
  const [sel, setSel] = useState<PvpSelected>(view.selected);
  const [cat, setCat] = useState('all');
  const match = view.match;
  const locked = view.queued || match !== null;

  useEffect(() => {
    setSel(view.selected);
  }, [view.selected.map, view.selected.size, view.selected.weapon, view.selected.rounds]);

  const send = (action: string) => void toMod('pvp', action);
  const choose = (next: Partial<PvpSelected>) => {
    if (locked) return;
    const value = { ...sel, ...next };
    setSel(value);
    uiSound.click();
    send(`select|${value.map}|${value.size}|${value.weapon}|${value.rounds}`);
  };
  const join = () => {
    if (locked || !sel.map || !sel.weapon) return;
    uiSound.select();
    send(`join|${sel.map}|${sel.size}|${sel.weapon}|${sel.rounds}`);
  };
  const leave = () => {
    uiSound.click();
    send('leave');
  };

  const countFor = (mapId: string, size: number) => view.counts.find((c) => c.map === mapId && c.size === size)?.count ?? 0;
  const need = sel.size * 2;
  const queueCount = countFor(sel.map, sel.size);
  const shown = view.maps.filter((m) => cat === 'all' || m.cat === cat);
  const selMap = view.maps.find((m) => m.id === sel.map)?.name ?? '—';

  return (
    <Hub className="pvp-shell" title={<>{tr('PvP')} <em>{tr('su mappa')}</em></>} sub={tr('Scegli mappa, formato e una sola arma. Scegli anche i round: chi resta in piedi vince il round.')}>
      <div className="pvp-layout">
        <section className="pvp-maps-col" aria-label={tr('Mappe')}>
          <div className="pvp-filters" role="tablist" aria-label={tr('Filtra mappe')}>
            {CATS.filter((c) => c.id === 'all' || view.maps.some((m) => m.cat === c.id)).map((c) => (
              <button key={c.id} type="button" role="tab" aria-selected={cat === c.id} className={cat === c.id ? 'is-on' : ''} onMouseEnter={uiSound.hover} onClick={() => { uiSound.filter(); setCat(c.id); }}>
                {c.label}
              </button>
            ))}
          </div>
          <div className="pvp-maps">
            {view.maps.length === 0 && <p className="pvp-empty">{tr('Caricamento...')}</p>}
            {shown.map((m) => {
              const n = countFor(m.id, sel.size);
              const on = sel.map === m.id;
              return (
                <button key={m.id} type="button" disabled={locked} aria-pressed={on} className={`pvp-map ${on ? 'is-on' : ''}`} onMouseEnter={uiSound.hover} onClick={() => choose({ map: m.id })}>
                  <strong>{m.name}</strong>
                  <small>{CAT_LABEL[m.cat] ?? tr('Arena')}</small>
                  {n > 0 && <span className="pvp-map__n">{tr('{0} in coda', n)}</span>}
                </button>
              );
            })}
          </div>
        </section>

        <aside className="pvp-side">
          <section className="pvp-box">
            <h2>{tr('Formato')}</h2>
            <div className="pvp-sizes">
              {SIZES.map(({ size, icon: Icon, text }) => (
                <button key={size} type="button" disabled={locked} aria-pressed={sel.size === size} className={`pvp-size ${sel.size === size ? 'is-on' : ''}`} onMouseEnter={uiSound.hover} onClick={() => choose({ size })}>
                  <Icon size={20} />
                  <b>{size}v{size}</b>
                  <small>{text}</small>
                </button>
              ))}
            </div>
          </section>

          <section className="pvp-box">
            <h2>{tr('Round da vincere')}</h2>
            <RoundPicker value={sel.rounds} queueRounds={view.queueRounds} locked={locked} name="pvp-size" note="pvp-note" onPick={(rounds) => choose({ rounds })} />
          </section>

          <section className="pvp-box">
            <h2>{tr('Arma')}</h2>
            <div className="pvp-weapons">
              {view.weapons.map((w) => (
                <button key={w.id} type="button" disabled={locked} aria-pressed={sel.weapon === w.id} className={`pvp-weapon ${sel.weapon === w.id ? 'is-on' : ''}`} onMouseEnter={uiSound.hover} onClick={() => choose({ weapon: w.id })}>
                  <b>{w.label}</b>
                  {w.ammo > 1 && <span>{tr('{0} colpi', w.ammo)}</span>}
                </button>
              ))}
            </div>
            <p className="pvp-note">{tr("Un'arma sola per tutta la partita: non si cambia.")}</p>
          </section>

          <KitPicker mode="pvp" teams={[tr('Squadra {0}', 1), tr('Squadra {0}', 2)]} locked={match !== null} box="pvp-box" note="pvp-note" />

          <section className="pvp-box pvp-status">
            <h2>{match ? tr('Partita') : tr('Coda')}</h2>
            {match ? (
              <>
                <div className="pvp-score">
                  <div><span className={match.myTeam === 0 ? 'is-mine' : ''}>{tr('Squadra {0}', 1)}</span><b>{match.score0}</b></div>
                  <span>{tr('Round {0} · si arriva a {1}', match.round, match.rounds)} · {match.size}v{match.size}</span>
                  <div><span className={match.myTeam === 1 ? 'is-mine' : ''}>{tr('Squadra {0}', 2)}</span><b>{match.score1}</b></div>
                </div>
                <p>{match.map} · {match.phase === 'countdown' ? tr('Inizio tra {0} s', match.pause) : match.phase === 'live' ? tr('In corso: {0} s', match.seconds) : match.phase === 'roundend' ? tr('Prossimo round tra {0} s', match.pause) : match.winner < 0 ? tr('Pari') : match.winner === match.myTeam ? tr('Vittoria') : tr('Sconfitta')}</p>
              </>
            ) : (
              <>
                <p><MapIcon size={15} /> {tr('Mappa: {0}', selMap)}</p>
                <p className={view.queued ? 'pvp-queue' : ''}>{queueCount > 0 ? tr('In coda: {0}/{1} giocatori', queueCount, need) : tr('Nessuno in coda')}</p>
                <p>{tr('Servono {0} giocatori per il {1}v{1}', need, sel.size)}</p>
              </>
            )}
          </section>
        </aside>
      </div>

      <footer className="pvp-foot">
        <span>{match ? tr('Torna qui a fine partita per la prossima mappa') : tr('La partita parte da sola quando la coda è piena')} · <kbd>F6</kbd> {tr('questo menu')}</span>
        {match ? null : view.queued ? (
          <button type="button" className="pvp-join pvp-join--leave" onMouseEnter={uiSound.hover} onClick={leave}><LogOut size={18} /> {tr('Esci dalla coda')}</button>
        ) : (
          <button type="button" className="pvp-join" disabled={!sel.map || !sel.weapon} onMouseEnter={uiSound.hover} onClick={join}><Crosshair size={18} /> {tr('Entra in coda')}</button>
        )}
      </footer>
    </Hub>
  );
}
