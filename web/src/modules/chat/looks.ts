export interface ChatLook {
  /** quanto restano a schermo gli ultimi messaggi */
  visibleMs: number;
  /** quanti se ne vedono a chat chiusa */
  lines: number;
  compact: boolean;
  /** numero del giocatore accanto al nome */
  ids: boolean;
  /** ora del messaggio */
  time: boolean;
  /** righe nude, vetro oppure tacca laterale del colore della modalita' */
  skin: 'plain' | 'glass' | 'tactical' | 'neon';
}

const RP: ChatLook = { visibleMs: 9000, lines: 6, compact: false, ids: false, time: false, skin: 'plain' };
const VERSUS: ChatLook = { visibleMs: 6000, lines: 5, compact: true, ids: true, time: true, skin: 'tactical' };
const LITE: ChatLook = { visibleMs: 4500, lines: 4, compact: true, ids: false, time: false, skin: 'glass' };

/** Aspetto della chat per modalita', dai profili di ENCH 2. Le regole (distanza, attesa, filtro) le decide il server: ChatRules.cs. */
const LOOKS: Record<string, ChatLook> = {
  lobby: { visibleMs: 15000, lines: 6, compact: true, ids: false, time: true, skin: 'glass' },
  rpfull: { ...RP, visibleMs: 12000 },
  rpsemi: RP,
  drift: { ...LITE, skin: 'neon' },
  sport: { ...LITE, visibleMs: 6000, ids: true },
  gta1: { ...LITE, skin: 'neon' },
  arena: VERSUS, gungame: VERSUS, duello: VERSUS, gangwar: VERSUS, extraction: VERSUS, rush: VERSUS, battleroyale: VERSUS, survival: VERSUS,
};
export const chatLook = (mode: string): ChatLook => LOOKS[mode] ?? LITE;
/** Modalita' in cui si puo' parlare solo a chi e' vicino. */
export const hasNear = (mode: string): boolean => mode.startsWith('rp') || mode === 'extraction' || mode === 'rush';
