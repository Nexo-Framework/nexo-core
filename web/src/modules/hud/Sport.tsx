import { Target, Timer, Trophy, Zap } from 'lucide-react';
import { tr } from '../../lib/i18n';
import { usePlay, type SportView } from '../../store/play';
import { useHudLayout } from '../../store/hudLayout';
import { Spot } from './Spot';
import './sport.css';

const clock = (s: number) => `${Math.floor(s / 60)}:${String(s % 60).padStart(2, '0')}`;
const DOT = { me: 9, red: 9, blue: 9, ball: 7 };
const KEYS: [string, string][] = [['E', tr('passa')], [tr('Tasto destro'), tr('tira')], ['Shift', tr('pallonetto')], ['Q', tr('para')], ['F', tr('contrasta')], ['H', tr('scatto')]];

/** Calcio: tabellone in alto, potenza del tiro sotto e campo visto dall'alto, come in ENCH 2. */
export default function Sport() {
  const s = usePlay((p) => p.sport);
  const edit = useHudLayout((h) => h.edit);
  if (!s) return null;
  const training = s.phase === 'training';
  return (
    <div className="sport-root pointer-events-none fixed inset-0">
      <div className="absolute inset-x-0 top-6 flex flex-col items-center gap-2">
        <Spot id="tabellone">{training ? <Series s={s} /> : <Board s={s} />}</Spot>
        <Spot id="nota" w={260} h={42}>{!training && s.note ? (
          <span className={`ui-panel ui-panel--lite px-5 py-2 text-base font-semibold ${s.mine ? 'ui-text-accent' : ''}`}>
            {s.note}{s.wait > 0 && s.phase !== 'goal' && <span className="ui-num ml-2.5">{s.wait}</span>}
          </span>
        ) : null}</Spot>
      </div>

      <div className="absolute bottom-6 left-1/2 flex -translate-x-1/2 flex-col items-center gap-2.5">
        <Spot id="tiro"><div className="ui-panel ui-panel--lite w-[232px] px-3 py-2" style={{ opacity: s.power >= 0 || edit ? 1 : 0 }}>
          <div className="mb-1.5 flex items-center justify-between">
            <span className="ui-label flex items-center gap-1.5 text-[11px] font-semibold"><Target size={12} className="ui-text-warn" /> {tr('Potenza tiro')}</span>
            <span className="ui-num text-xs font-semibold">{Math.round(Math.max(0, s.power) * 100)}%</span>
          </div>
          <div className="ui-bar h-2.5"><div className={`ui-bar-fill ${s.power > 0.85 ? 'ui-bar-fill--danger' : 'ui-bar-fill--warn'}`} style={{ transform: `scaleX(${Math.max(0, s.power)})` }} /></div>
        </div></Spot>
        <Spot id="campo"><Radar dots={s.radar} /></Spot>
        <Spot id="scatto"><span className="ui-label flex items-center gap-1.5 text-[11px] font-semibold">
          <Zap size={12} className={s.boost <= 0 ? 'ui-text-accent' : ''} /> {s.boost < 0 ? tr('Scatto e tiro potente') : s.boost === 0 ? tr('H: scatto pronto') : tr('Scatto tra {0} s', s.boost)}
        </span></Spot>
      </div>

      <Spot id="modo" className="absolute left-7 top-[34%] w-[236px]" w={236} h={190}>{training && (
        <div>
          <div className="ui-panel ui-panel--lite space-y-1.5 px-3.5 py-3">
            <span className="ui-label ui-text-accent text-[11px] font-semibold">{tr('Comandi')}</span>
            {KEYS.map(([key, what]) => <div key={key} className="flex items-center justify-between text-sm"><span className="ui-chip text-[11px]">{key}</span><span className="ui-text-secondary">{what}</span></div>)}
          </div>
        </div>
      )}</Spot>
    </div>
  );
}

function Board({ s }: { s: SportView }) {
  return (
    <div className="ui-panel ui-panel--lite flex items-stretch overflow-hidden">
      <div className="sport-team-strip sport-team-strip--red" />
      <Team name={tr('Rossi')} mine={s.team === 0} score={s.red} />
      <div className="ui-divider w-px self-stretch" />
      <div className="flex w-[92px] flex-col items-center justify-center gap-1 px-3 py-2">
        <span className="flex items-center gap-1.5"><Timer size={12} className="ui-text-accent" /><span className="sport-timer text-xl font-bold leading-none">{s.seconds > 0 ? clock(s.seconds) : tr('Oltre')}</span></span>
        <span className="ui-label ui-text-accent text-[10px] font-semibold">{tr('{0} contro {0}', s.size)}</span>
      </div>
      <div className="ui-divider w-px self-stretch" />
      <Team name={tr('Blu')} mine={s.team === 1} score={s.blue} right />
      <div className="sport-team-strip sport-team-strip--blue" />
    </div>
  );
}

const Team = ({ name, mine, score, right }: { name: string; mine: boolean; score: number; right?: boolean }) => (
  <div className={`flex w-[132px] items-center justify-between gap-2.5 px-3.5 py-2 ${right ? 'flex-row-reverse text-right' : ''}`}>
    <div className="leading-none"><div className="ui-title text-xl font-bold">{name}</div><div className="ui-label mt-1 h-3 text-[9px]">{mine ? tr('La tua squadra') : ''}</div></div>
    <span className="sport-score text-[34px] font-bold">{score}</span>
  </div>
);

function Series({ s }: { s: SportView }) {
  return (
    <div className="ui-panel ui-panel--lite flex items-center gap-6 px-6 py-3">
      <div><div className="ui-label ui-text-accent text-[10px] font-semibold">{tr('Allenamento')}</div><div className="ui-num text-xl font-bold leading-tight">{tr('Tiro {0} di 10', Math.min(10, s.shots + 1))}</div></div>
      <div className="text-center"><div className="ui-label text-[10px] font-semibold">{tr('Punti')}</div><div className="ui-num text-3xl font-bold leading-none">{s.points}</div></div>
      <div className="flex items-center gap-1.5 text-sm"><Trophy size={14} className="ui-text-accent" /><span className="ui-num font-semibold">{s.record}</span></div>
    </div>
  );
}

/** Porta rossa a sinistra, blu a destra. */
function Radar({ dots }: { dots: SportView['radar'] }) {
  return (
    <div className="sport-radar">
      <div className="sport-radar__line" style={{ left: '50%', top: 0, bottom: 0, width: 1 }} />
      <div className="sport-radar__circle" />
      <div className="sport-radar__box sport-radar__box--left" />
      <div className="sport-radar__box sport-radar__box--right" />
      <div className="sport-radar__dots">{dots.map((d, i) => <div key={i} className={`radar-dot radar-dot--${d.k}`} style={{ width: DOT[d.k], height: DOT[d.k], transform: `translate3d(${d.x * 2.3}px, ${d.y * 1.48}px, 0)` }} />)}</div>
    </div>
  );
}
