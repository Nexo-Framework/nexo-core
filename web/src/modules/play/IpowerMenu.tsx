import { Car, Flag, Flame, LogOut, Route, Siren, Users, type LucideIcon } from 'lucide-react';
import { useState, type CSSProperties } from 'react';
import { tr } from '../../lib/i18n';
import { toMod } from '../../lib/nui';
import { uiSound } from '../../lib/uiSounds';
import { usePlay, type Format } from '../../store/play';
import { Hub } from '../modes/Hub';
import { Levels } from './AimlabMenu';
import { GearSwitch } from './GearSwitch';
import { FORMAT, waitText } from './texts';
import './play.css';

const FORMATS: { id: Format; icon: LucideIcon; players: string; accent: string; text: string; win: string }[] = [
  { id: 'round', icon: Flag, players: tr('1 contro 1'), accent: '#06b6d4', text: tr('Gara breve: fino in fondo alla pista e ritorno. EMP a metà barra o Overcharge alla fine?'), win: tr('Vince chi arriva a 2 manche') },
  { id: 'chase', icon: Siren, players: tr('1 contro 1'), accent: '#f59e0b', text: tr("Uno scappa, l'altro deve stargli addosso per 3 secondi. Poi ci si scambia."), win: tr('Vince chi resiste di più') },
  { id: 'arena', icon: Flame, players: tr('Da 2 a 8'), accent: '#ec4899', text: tr("Sperona gli altri con velocità. Il cerchio si stringe: fuori, l'auto si consuma."), win: tr("Vince l'ultima auto in piedi") },
  { id: 'ring', icon: Route, players: tr('Da 2 a 8'), accent: '#84f03c', text: tr('Due giri del circuito, 4,3 km a giro, con energia ed EMP. Da soli corri contro tre bot.'), win: tr('Vince il primo al traguardo') },
];

/** Menu delle sfide di iPower (F6): formato, coda, bot, ritiro e un'auto per girare liberi. */
export default function IpowerMenu() {
  const queue = usePlay((s) => s.queue);
  const busy = usePlay((s) => s.duel !== null);
  const [level, setLevel] = useState(1);
  const send = (action: string) => { uiSound.select(); void toMod('ipower', action); };
  return (
    <Hub className="ipw-shell" title={<>{tr('Sfide')} <em>{tr('in macchina')}</em></>} sub={busy ? tr('Sei in una sfida.') : tr("Scegli una sfida e si parte: se non c'è nessuno giochi contro i bot.")}>
      <div className="ipw-grid">
        {FORMATS.map(({ icon: Icon, ...f }) => {
          const joined = queue.joined === f.id, waiting = queue[f.id] > 0 && !joined;
          const bots = f.id === 'ring' ? 3 : f.id === 'arena' ? level : 1;
          // Il pulsante grande fa partire subito: contro chi aspetta, o contro i bot se non c'e' nessuno.
          const play = joined ? 'leave' : waiting ? `join:${f.id}` : `bot:${f.id}:${level}`;
          return (
            <div key={f.id} className="ipw-col">
              <button type="button" disabled={busy} aria-pressed={joined} onMouseEnter={uiSound.hover} onClick={() => send(play)} style={{ '--accent': f.accent } as CSSProperties} className={`hub-card ${joined ? 'is-active' : ''} ${busy ? 'is-locked' : ''}`}>
                <span className="hub-card__in ipw-card">
                  <span className="ipw-top"><Icon size={34} /> <b>{f.players}</b></span>
                  <strong>{FORMAT[f.id]}</strong>
                  <span className="ipw-text">{f.text}</span>
                  <span className="ipw-win">{f.win}</span>
                  <span className="ipw-queue">{joined ? tr('Sei in coda: {0}', waitText(queue, f.id)) : queue[f.id] > 0 ? tr('{0} in attesa', queue[f.id]) : tr('Nessuno in attesa')}</span>
                  <span className="hub-play">{joined ? tr('Esci dalla coda') : waiting ? tr('Gioca con loro') : bots > 1 ? tr('Gioca contro {0} bot', bots) : tr('Gioca contro un bot')}</span>
                </span>
              </button>
              <button type="button" className="ipw-car ipw-bot" disabled={busy} onMouseEnter={uiSound.hover} onClick={() => send(waiting || joined ? `bot:${f.id}:${level}` : `join:${f.id}`)}>
                {waiting || joined ? tr('Gioca contro i bot') : <><Users size={18} /> {tr('Aspetta altri giocatori')}</>}
              </button>
            </div>
          );
        })}
      </div>
      <div className="ipw-opts">
        <Levels label="Bot" value={level} onChange={setLevel} />
        <GearSwitch id="ipower" />
      </div>
      <footer className="ipw-foot">
        {busy
          ? <button type="button" className="hub-close" onClick={() => send('leave')}><LogOut size={18} /> {tr('Ritirati dalla sfida')}</button>
          : <button type="button" className="ipw-car" onMouseEnter={uiSound.hover} onClick={() => send('car')}><Car size={18} /> {tr("Dammi un'auto per girare")}</button>}
        <span><kbd>E</kbd> {tr('impulso EMP')} <kbd>F6</kbd> {tr('questo menu')}</span>
      </footer>
    </Hub>
  );
}
