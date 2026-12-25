import { locale } from './i18n';

/** Stessa formula di src/Shared/Level.cs: dal livello L al successivo servono 500 + 250 x (L - 1) punti. */
export const MAX_LEVEL = 100;
const need = (level: number) => 500 + 250 * (level - 1);

export function levelOf(xp: number): { level: number; into: number; need: number } {
  let level = 1;
  while (level < MAX_LEVEL && xp >= need(level)) xp -= need(level++);
  return { level, into: xp, need: need(level) };
}

/** 9120 -> 9.120, in inglese 9,120 (toLocaleString in italiano non mette il punto sotto i diecimila). */
export const fmt = (n: number) => String(Math.round(n)).replace(/\B(?=(\d{3})+$)/g, locale() === 'it-IT' ? '.' : ',');
