import { tr } from '../../lib/i18n';
import { uiSound } from '../../lib/uiSounds';

const ROUNDS = [1, 3, 5, 7, 10];

/** Round da vincere in PvP Mappe e PvP Squadre. Se in coda c'è già qualcuno vale il numero scelto da chi è entrato per primo. */
export function RoundPicker({ value, queueRounds, locked, name, note, onPick }: { value: number; queueRounds: number; locked: boolean; name: string; note: string; onPick: (rounds: number) => void }) {
  return (
    <>
      <div className="round-picks">
        {ROUNDS.map((n) => (
          <button key={n} type="button" disabled={locked} aria-pressed={value === n} className={`${name} ${value === n ? 'is-on' : ''}`} onMouseEnter={uiSound.hover} onClick={() => onPick(n)}>
            <b>{n}</b>
          </button>
        ))}
      </div>
      <p className={note}>{queueRounds > 0 ? tr('In coda si gioca a {0}: decide chi è entrato per primo.', queueRounds) : tr('Vince chi arriva a {0}. Decide chi entra in coda per primo.', value)}</p>
    </>
  );
}
