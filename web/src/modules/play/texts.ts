import { tr } from '../../lib/i18n';
import type { AimExercise, DuelQueue, Format } from '../../store/play';

export const EXERCISE: Record<AimExercise, string> = { grid: tr('Griglia'), flick: tr('Riflessi'), track: tr('Inseguimento') };
export const LEVELS = [tr('Facile'), tr('Normale'), tr('Difficile')];
export const FORMAT: Record<Format, string> = { round: tr('Duello a round'), chase: tr('Inseguimento'), arena: tr('Demolizione'), ring: tr('Gara a RB Ring') };

/** Cosa manca per cominciare. */
export function waitText(q: DuelQueue, f: Format): string {
  if (f !== 'arena' && f !== 'ring') return tr('manca un avversario');
  const left = f === 'ring' ? q.ringInMs : q.startsInMs;
  return left > 0 ? tr('si parte entro {0} s', Math.ceil(left / 1000)) : tr('servono almeno 2 giocatori');
}
