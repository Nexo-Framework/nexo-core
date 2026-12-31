import { Crosshair, LogOut, RotateCcw, Shield, Swords, type LucideIcon } from 'lucide-react';
import { useEffect, useState, type CSSProperties } from 'react';
import { tr } from '../../lib/i18n';
import { toMod } from '../../lib/nui';
import { uiSound } from '../../lib/uiSounds';
import { usePlay, type PvpSquadreSelected } from '../../store/play';
import { Hub } from '../modes/Hub';
import { KitPicker } from './KitPicker';
import { RoundPicker } from './RoundPicker';
import './play.css';

const SIZES = [3, 4, 5];
const TEAMS: { team: number; name: string; hint: string; icon: LucideIcon; className: string; accent: string }[] = [
  { team: 0, name: tr('Squadra A'), hint: tr('Blu'), icon: Shield, className: 'pvs-team--a', accent: '#38bdf8' },
  { team: 1, name: tr('Squadra B'), hint: tr('Fucsia'), icon: Swords, className: 'pvs-team--b', accent: '#e879f9' },
];

/** Menu di PvP Squadre (F6): 3v3/4v4/5v5, squadra A o B, una sola arma, mappa votata o in rotazione. Si chiude quando parte la partita. */
export default function PvpSquadreMenu() {
  const view = usePlay((s) => s.pvpsquadre);
  const [sel, setSel] = useState<PvpSquadreSelected>(view.selected);
  const match = view.match;
  const locked = view.queued || match !== null;

  useEffect(() => {
    setSel(view.selected);
  }, [view.selected.size, view.selected.team, view.selected.weapon, view.selected.map, view.selected.rounds]);

  const send = (action: string) => void toMod('pvpsquadre', action);
  const choose = (next: Partial<PvpSquadreSelected>) => {
    if (locked) return;
    const value = { ...sel, ...next };
    setSel(value);
    uiSound.click();
    send(`select|${value.size}|${value.team}|${value.weapon}|${value.map}|${value.rounds}`);
  };
  const pickMap = (mapId: string) => {
    if (match) return;
    const value = { ...sel, map: mapId };
    setSel(value);
    uiSound.click();
    send(`vote|${mapId}`);
  };
  const join = () => {
    if (locked || !sel.weapon) return;
    uiSound.select();
    send(`join|${sel.size}|${sel.team}|${sel.weapon}|${sel.map}|${sel.rounds}`);
  };
  const leave = () => {
    uiSound.click();
    send('leave');
  };

  const counts = view.counts.find((c) => c.size === sel.size) ?? { size: sel.size, a: 0, b: 0 };
  const votesFor = (mapId: string) => view.votes.find((v) => v.size === sel.size && v.map === mapId)?.count ?? 0;
  const nextRotation = view.maps.find((m) => m.id === view.rotation);
  const selectedMap = view.maps.find((m) => m.id === sel.map)?.name ?? tr('Rotazione automatica');

  return (
    <Hub className="pvs-shell" title={<>{tr('PvP')} <em>{tr('Squadre')}</em></>} sub={tr('3v3, 4v4 e 5v5 a squadre. Scegli la squadra A o B, una sola arma, la mappa e i round da vincere.')}>
      <div className="pvs-layout">
        <section className="pvs-maps-col">
          <section className="pvs-box">
            <h2>{tr('Mappa')}</h2>
            <p className="pvs-note">{tr('Le mappe ruotano da sole. Se qualcuno vota, parte la mappa più votata tra i giocatori in coda.')}</p>
            <div className="pvs-maps">
              <button type="button" disabled={match !== null} aria-pressed={sel.map === ''} className={`pvs-map pvs-map--auto ${sel.map === '' ? 'is-on' : ''}`} onMouseEnter={uiSound.hover} onClick={() => pickMap('')}>
                <span className="pvs-map__in">
                  <RotateCcw size={18} />
                  <span>
                    <b>{tr('Rotazione automatica')}</b>
                    <small>{nextRotation ? tr('Prossima: {0}', nextRotation.name) : tr('In ordine')}</small>
                  </span>
                  {!view.queued && sel.map === '' && <span className="pvs-map__pick">{tr('Scelta')}</span>}
                </span>
              </button>
              {view.maps.map((m) => {
                const votes = votesFor(m.id);
                const on = sel.map === m.id;
                return (
                  <button key={m.id} type="button" disabled={match !== null} aria-pressed={on} className={`pvs-map ${on ? 'is-on' : ''}`} onMouseEnter={uiSound.hover} onClick={() => pickMap(m.id)}>
                    <span className="pvs-map__in">
                      <span>
                        <b>{m.name}</b>
                        {m.id === view.rotation && <small>{tr('In rotazione')}</small>}
                      </span>
                      {votes > 0 && <span className="pvs-map__votes">{votes} {votes === 1 ? tr('voto') : tr('voti')}</span>}
                      {on && <span className="pvs-map__pick">{sel.map === '' ? tr('Auto') : tr('Scelta')}</span>}
                    </span>
                  </button>
                );
              })}
            </div>
          </section>

          <section className="pvs-box pvs-status">
            <h2>{match ? tr('Partita') : tr('Coda')}</h2>
            {match ? (
              <>
                <div className="pvs-score">
                  <div><span className={match.myTeam === 0 ? 'is-mine pvs-a' : 'pvs-a'}>{tr('Squadra A')}</span><b>{match.scoreA}</b></div>
                  <span>{tr('Round {0} · si arriva a {1}', match.round, match.rounds)} · {match.size}v{match.size}</span>
                  <div><span className={match.myTeam === 1 ? 'is-mine pvs-b' : 'pvs-b'}>{tr('Squadra B')}</span><b>{match.scoreB}</b></div>
                </div>
                <p>{match.map} · {match.phase === 'countdown' ? tr('Inizio tra {0} s', match.pause) : match.phase === 'live' ? tr('In corso: {0} s', match.seconds) : match.phase === 'roundend' ? tr('Prossimo round tra {0} s', match.pause) : match.winner < 0 ? tr('Pari') : match.winner === match.myTeam ? tr('Vittoria') : tr('Sconfitta')}</p>
                <p className="pvs-muted">{tr('Stai giocando nella {0}', match.myTeam === 0 ? tr('Squadra A') : tr('Squadra B'))}</p>
              </>
            ) : (
              <>
                <p>{tr('Formato: {0}v{0}', sel.size)} · {tr('Squadra: {0}', sel.team === 0 ? tr('Squadra A') : tr('Squadra B'))}</p>
                <p>{tr('Mappa: {0}', sel.map === '' ? tr('Rotazione automatica') : selectedMap)}</p>
                <p className={view.queued ? 'pvs-queued' : ''}>
                  {view.queued
                    ? tr('In coda: Squadra A {0}/{1} · Squadra B {2}/{1}', counts.a, sel.size, counts.b)
                    : tr('In attesa: Squadra A {0}/{1} · Squadra B {2}/{1}', counts.a, sel.size, counts.b)}
                </p>
                {!view.queued && <p className="pvs-muted">{tr('La partita parte quando entrambe le squadre sono complete.')}</p>}
              </>
            )}
          </section>
        </section>

        <aside className="pvs-side">
          <section className="pvs-box">
            <h2>{tr('Formato')}</h2>
            <div className="pvs-sizes">
              {SIZES.map((size) => (
                <button key={size} type="button" disabled={locked} aria-pressed={sel.size === size} className={`pvs-size ${sel.size === size ? 'is-on' : ''}`} onMouseEnter={uiSound.hover} onClick={() => choose({ size })}>
                  <b>{size}v{size}</b>
                  <small>{tr('{0} contro {0}', size)}</small>
                </button>
              ))}
            </div>
            <p className="pvs-note">{tr('Servono {0} giocatori per squadra.', sel.size)}</p>
          </section>

          <section className="pvs-box">
            <h2>{tr('Squadra')}</h2>
            <div className="pvs-teams">
              {TEAMS.map(({ team, name, hint, icon: Icon, className, accent }) => {
                const n = team === 0 ? counts.a : counts.b;
                return (
                  <button key={team} type="button" disabled={locked} aria-pressed={sel.team === team} className={`pvs-team ${className} ${sel.team === team ? 'is-on' : ''}`} onMouseEnter={uiSound.hover} onClick={() => choose({ team })} style={{ '--accent': accent } as CSSProperties}>
                    <Icon size={22} />
                    <span className="pvs-team__name"><b>{name}</b><small>{hint}</small></span>
                    <span className="pvs-team__count">{n}/{sel.size}</span>
                  </button>
                );
              })}
            </div>
            <p className="pvs-note">{tr('Chi entra sceglie la sua squadra: la coda di A e quella di B partono quando sono piene.')}</p>
          </section>

          <KitPicker mode="pvpsquadre" teams={[tr('Squadra A'), tr('Squadra B')]} mine={sel.team} locked={match !== null} box="pvs-box" note="pvs-note" />

          <section className="pvs-box">
            <h2>{tr('Round da vincere')}</h2>
            <RoundPicker value={sel.rounds} queueRounds={view.queueRounds} locked={locked} name="pvs-size" note="pvs-note" onPick={(rounds) => choose({ rounds })} />
          </section>

          <section className="pvs-box">
            <h2>{tr('Arma')}</h2>
            <div className="pvs-weapons">
              {view.weapons.map((w) => (
                <button key={w.id} type="button" disabled={locked} aria-pressed={sel.weapon === w.id} className={`pvs-weapon ${sel.weapon === w.id ? 'is-on' : ''}`} onMouseEnter={uiSound.hover} onClick={() => choose({ weapon: w.id })}>
                  <b>{w.label}</b>
                  {w.ammo > 1 && <span>{tr('{0} colpi', w.ammo)}</span>}
                </button>
              ))}
            </div>
            <p className="pvs-note">{tr("Un'arma sola per tutta la partita: non si cambia.")}</p>
          </section>
        </aside>
      </div>

      <footer className="pvs-foot">
        <span>{match ? tr('Torna qui a fine partita per la prossima mappa') : tr('La partita parte da sola quando le due squadre sono complete')} · <kbd>F6</kbd> {tr('questo menu')}</span>
        {match ? null : view.queued ? (
          <button type="button" className="pvs-join pvs-join--leave" onMouseEnter={uiSound.hover} onClick={leave}><LogOut size={18} /> {tr('Esci dalla coda')}</button>
        ) : (
          <button type="button" className="pvs-join" disabled={!sel.weapon} onMouseEnter={uiSound.hover} onClick={join}><Crosshair size={18} /> {tr('Entra in coda')}</button>
        )}
      </footer>
    </Hub>
  );
}
