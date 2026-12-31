import { Crosshair, Grid3x3, Move, type LucideIcon } from 'lucide-react';
import { useState, type CSSProperties } from 'react';
import { tr } from '../../lib/i18n';
import { toMod } from '../../lib/nui';
import { uiSound } from '../../lib/uiSounds';
import { usePlay, type AimExercise } from '../../store/play';
import { Hub } from '../modes/Hub';
import { EXERCISE, LEVELS } from './texts';
import './play.css';

const EXERCISES: { id: AimExercise; icon: LucideIcon; skill: string; accent: string; text: string; win: string }[] = [
  { id: 'grid', icon: Grid3x3, skill: tr('Velocità'), accent: '#22d3ee', text: tr('Tre bersagli sempre accesi: ne colpisci uno e ne spunta un altro. Vai più veloce che puoi.'), win: tr('+100 a centro, −25 a vuoto') },
  { id: 'flick', icon: Crosshair, skill: tr('Reazione'), accent: '#f59e0b', text: tr('Un bersaglio alla volta, sempre in un punto diverso. Se tardi, sparisce.'), win: tr('Più sei rapido, più punti') },
  { id: 'track', icon: Move, skill: tr('Controllo'), accent: '#22c55e', text: tr('Il bersaglio non sta mai fermo: tienici sopra il mirino, senza sparare.'), win: tr('Punti per il tempo sul bersaglio') },
];

/** Menu di Aim Lab (F6): difficoltà ed esercizio. Alla partenza lo chiude il gioco. */
export default function AimlabMenu() {
  const state = usePlay((s) => s.aimlab);
  const [level, setLevel] = useState(state.level);
  return (
    <Hub className="ipw-shell" title={<>{tr('Allena la')} <em>{tr('mira')}</em></>} sub={tr('Ogni esercizio dura 60 secondi. Sei da solo: nessuno ti vede e nessuno può colpirti.')}>
      <div className="ipw-grid">
        {EXERCISES.map(({ icon: Icon, ...e }) => {
          const best = state.bests[`${e.id}:${level}`] ?? 0;
          return (
            <button key={e.id} type="button" onMouseEnter={uiSound.hover} onClick={() => { uiSound.select(); void toMod('aimlab', `start:${e.id}:${level}`); }} style={{ '--accent': e.accent } as CSSProperties} className="hub-card">
              <span className="hub-card__in ipw-card">
                <span className="ipw-top"><Icon size={34} /> <b>{e.skill}</b></span>
                <strong>{EXERCISE[e.id]}</strong>
                <span className="ipw-text">{e.text}</span>
                <span className="ipw-win">{e.win}</span>
                <span className="ipw-queue">{best > 0 ? tr('Il tuo record: {0}', best) : tr('Nessun record')}</span>
                <span className="hub-play">{tr('Inizia')}</span>
              </span>
            </button>
          );
        })}
      </div>
      <Levels label={tr('Difficoltà')} value={level} onChange={setLevel} />
      <footer className="ipw-foot">
        <span>{tr('Bersagli più piccoli e più rapidi salendo di difficoltà')}</span>
        <span><kbd>F6</kbd> {tr('questo menu')} <kbd>F5</kbd> {tr('cambia modalità')}</span>
      </footer>
    </Hub>
  );
}

export function Levels({ label, value, onChange }: { label: string; value: number; onChange: (level: number) => void }) {
  return (
    <div className="ipw-level" role="radiogroup" aria-label={label}>
      <span>{label}</span>
      {LEVELS.map((name, i) => (
        <button key={name} type="button" role="radio" aria-checked={value === i + 1} className={value === i + 1 ? 'is-on' : ''} onClick={() => { uiSound.filter(); onChange(i + 1); }}>{name}</button>
      ))}
    </div>
  );
}
