/**
 * Lingua dell'interfaccia. Nel codice si scrive in italiano: tr('Livello {0}', n). Con "setr ench_lang en" si usa en.ts;
 * un testo senza traduzione resta in italiano. La lingua si sceglie una volta sola, prima di caricare il resto della pagina.
 */
export type Lang = 'it' | 'en';

let current: Lang = 'it';
let words: Record<string, string> = {};

/** Tutto ciò che comincia per "en" è inglese, il resto italiano (come L.Use in src/Logic/Lang.cs). */
export function setLang(value: unknown, english: Record<string, string>): void {
  current = String(value ?? '').trim().toLowerCase().startsWith('en') ? 'en' : 'it';
  words = current === 'en' ? english : {};
  document.documentElement.lang = current;
}

export const lang = (): Lang => current;
/** Per numeri e date: 1.250 in italiano, 1,250 in inglese. */
export const locale = (): string => (current === 'en' ? 'en-US' : 'it-IT');

export function tr(italian: string, ...args: unknown[]): string {
  const text = words[italian] ?? italian;
  return args.length ? text.replace(/\{(\d)\}/g, (all, i: string) => (Number(i) < args.length ? String(args[Number(i)]) : all)) : text;
}
