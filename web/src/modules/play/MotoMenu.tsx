import { Bike, Flag, Mountain, Route, Waves, type LucideIcon } from 'lucide-react';
import type { CSSProperties } from 'react';
import { tr } from '../../lib/i18n';
import { toMod } from '../../lib/nui';
import { uiSound } from '../../lib/uiSounds';
import { useUi } from '../../store/ui';
import { Hub } from '../modes/Hub';
import { GearSwitch } from './GearSwitch';
import './play.css';

const ICONS: Record<string, LucideIcon> = { moto: Mountain, moto_ponte: Waves, moto_calafia: Route, moto_rbring: Flag };
const ACCENTS: Record<string, string> = { moto: '#84f03c', moto_ponte: '#22d3ee', moto_calafia: '#ffb020', moto_rbring: '#ef4444' };
// Le foto sono facoltative: senza il file si vede l'icona.
const ART = import.meta.glob<string>('../../assets/moto/*.webp', { eager: true, query: '?url', import: 'default' });
const PHOTOS: Record<string, string | undefined> = Object.fromEntries(Object.entries(ART).map(([path, url]) => [path.slice(path.lastIndexOf('/') + 1, -5), url]));
const clock = (ms: number) => `${Math.floor(ms / 60000)}:${String(Math.floor(ms / 1000) % 60).padStart(2, '0')}.${String(Math.floor(ms / 10) % 100).padStart(2, '0')}`;

/** Scelta della moto e della pista di Moto Sprint (menu "motopick"). Si apre da solo all'ingresso; la pista scelta fa partire l'attesa. */
export default function MotoMenu() {
  const data = useUi((s) => s.motoPick);
  const choose = (id: string) => { uiSound.select(); void toMod('moto', 'pick', id); };
  const ride = (id: string) => { uiSound.select(); void toMod('moto', 'bike', id); };
  const tracks = data?.tracks ?? [];
  const bikes = data?.bikes ?? [];
  const current = data?.current ?? '';
  return (
    <Hub className="ipw-shell" title={<>{tr('Scegli')} <em>{tr('moto e pista')}</em></>} sub={tr('Prima la moto, poi la pista: scelta la pista la gara parte dopo 20 secondi. Con F6 cambi idea finché non si parte.')}>
      {bikes.length > 0 && (
        <div className="moto-bikes">
          {bikes.map((b) => (
            <button key={b.id} type="button" aria-pressed={data?.bike === b.id} onMouseEnter={uiSound.hover} onClick={() => ride(b.id)} className={`moto-bike ${data?.bike === b.id ? 'is-on' : ''}`}>
              {PHOTOS[b.id] ? <img src={PHOTOS[b.id]} alt="" /> : <Bike size={72} />}
              <strong>{b.name}</strong>
              <span className="moto-bike__text">{tr(b.desc)}</span>
              <span className="moto-bike__spec">{tr('{0} CV · {1} kg', b.horses, b.weight)}</span>
              <span className="moto-bike__spec">{tr('{0} km/h · {1} giri', b.top, b.rpm.toLocaleString('it-IT'))}</span>
            </button>
          ))}
        </div>
      )}
      <div className="ipw-grid moto-grid">
        {tracks.map((t) => {
          const Icon = ICONS[t.id] ?? Bike;
          const active = current === t.id;
          return (
            <button key={t.id} type="button" onMouseEnter={uiSound.hover} onClick={() => choose(t.id)} style={{ '--accent': ACCENTS[t.id] ?? '#84f03c' } as CSSProperties} className={`hub-card ${active ? 'is-active' : ''}`}>
              <span className="hub-card__in ipw-card">
                <span className="ipw-top"><Icon size={34} /> <b><Flag size={14} /> {t.laps === 1 ? tr('1 giro') : tr('{0} giri', t.laps)}</b></span>
                <strong>{tr(t.name)}</strong>
                <span className="ipw-text">{tr(t.desc)}</span>
                <span className="ipw-win">{t.recordMs > 0 ? tr('Record: {0} di {1}', clock(t.recordMs), t.recordName) : tr('Nessun record: fallo tu')}</span>
                <span className="hub-play">{active ? tr('Scelta') : tr('Scegli')}</span>
              </span>
            </button>
          );
        })}
        {tracks.length === 0 && <p className="hub-empty">{tr('Attendi un attimo...')}</p>}
      </div>
      <GearSwitch id="moto" />
      <footer className="ipw-foot">
        <span>{tr('Ognuno corre con la sua moto. I record sono della pista, con qualsiasi moto.')}</span>
        <span><kbd>F6</kbd> {tr('questo menu')} <kbd>F5</kbd> {tr('cambia modalità')}</span>
      </footer>
    </Hub>
  );
}
