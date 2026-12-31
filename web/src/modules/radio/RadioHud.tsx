import { Radio, RadioTower, Volume2, VolumeX } from 'lucide-react';
import { tr } from '../../lib/i18n';
import { Spot } from '../hud/Spot';
import { Dial } from './Dial';
import { statusOf, useRadio } from './store';

/** In auto: sintonia mentre si tiene Q, e il nome della stazione quando la si accende. */
export default function RadioHud() {
  const s = useRadio();
  return <Spot id="radio" className="pointer-events-none fixed inset-x-0 bottom-[9vh] mx-auto w-fit" w={260} h={52}>{s.tuner ? <Tuner /> : s.notice === null ? null : <Station />}</Spot>;
}

function Station() {
  const s = useRadio();
  const station = s.stations.find((x) => x.id === s.notice);
  return (
    <div className="font-sans text-main" role="status">
      <div className="menu-enter ui-panel ui-panel--lite flex items-center gap-3.5 px-5 py-3">
        {station
          ? <><RadioTower size={20} style={{ color: station.colore }} /><span className="font-semibold">{station.nome}</span><span className="ui-text-secondary text-sm">{station.genere}</span></>
          : <><Radio size={20} className="ui-text-secondary" /><span className="font-semibold">{tr('Radio spenta')}</span></>}
      </div>
    </div>
  );
}

function Tuner() {
  const s = useRadio();
  const station = s.stations.find((x) => x.id === s.selected);
  const status = statusOf(s);
  return (
    <section className="ui-panel ui-panel--lite w-[42rem] overflow-hidden pt-5 font-sans text-main" aria-label={tr('Sintonia della radio')}>
      <div className="flex items-start justify-between gap-6 px-7">
        <div className="min-w-0">
          <p className="ui-title truncate text-[2.1rem] font-semibold leading-tight">{station?.nome ?? tr('Spenta')}</p>
          <p className="ui-text-secondary mt-0.5 truncate">{station?.genere ?? tr('Gira per scegliere una stazione')}</p>
        </div>
        <span className="ui-chip mt-1.5 flex items-center gap-2 text-sm" aria-live="polite"><span className="h-2 w-2 rounded-full" style={{ background: status.live ? station?.colore : '#c9d0d8' }} />{status.text}</span>
      </div>
      <div className="mt-3"><Dial /></div>
      <div className="ui-text-secondary mt-4 flex items-center gap-4 border-t border-line px-7 py-3.5 text-sm">
        <span>{tr('Rotellina: stazione')}</span><span>{tr('Frecce su e giù: volume')}</span>
        <span className="ml-auto flex items-center gap-2.5 text-main">
          {s.prefs.volume === 0 ? <VolumeX size={16} /> : <Volume2 size={16} />}
          <span className="ui-bar h-1.5 w-28"><span className="ui-bar-fill block" style={{ transform: `scaleX(${s.prefs.volume / 100})` }} /></span>
          <span className="ui-num w-7 text-right">{s.prefs.volume}</span>
        </span>
      </div>
    </section>
  );
}
