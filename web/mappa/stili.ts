// Temi della mappa disegnata e stili di nomi e strade. | EN: drawn-map themes, name and road styles.
export interface Tema { id: string; it: string; en: string; mare: string; riva: string; terra: string; sabbia: string; verde: string; ombra: string; citta: string; strade: [string, string, string]; bordo: string; testo: string; alone: string }
export const TEMI: Tema[] = [
  { id: 'nexo', it: 'Nexo', en: 'Nexo', mare: '#0b1a2e', riva: '#1f6f78', terra: '#202e38', sabbia: '#3f4340', verde: '#24443a', ombra: '#1a262d', citta: '#33445a', strade: ['#f5b95c', '#62789a', '#7d6a50'], bordo: '#0b1220', testo: '#e2e8f0', alone: '#0b1220' },
  { id: 'neon', it: 'Neon', en: 'Neon', mare: '#05030f', riva: '#ff2e88', terra: '#0f0a24', sabbia: '#1b1233', verde: '#0c1f2e', ombra: '#0a0719', citta: '#1a1042', strade: ['#ff2e88', '#22d3ee', '#6d4bd1'], bordo: '#05030f', testo: '#f5d0fe', alone: '#12062b' },
  { id: 'carta', it: 'Atlante', en: 'Atlas', mare: '#a9cbd6', riva: '#6d9aa8', terra: '#efe6cf', sabbia: '#f4dfb0', verde: '#c9d8a8', ombra: '#dccfb2', citta: '#e2d3c4', strade: ['#d9622b', '#ffffff', '#b89b6c'], bordo: '#a08b6a', testo: '#3d3426', alone: '#f7f0dd' },
  { id: 'chiaro', it: 'Chiaro', en: 'Light', mare: '#9fc8ea', riva: '#7fb0d8', terra: '#eef1f0', sabbia: '#f3ecd8', verde: '#cfe6cc', ombra: '#dfe5e2', citta: '#dde2ea', strade: ['#f6b73c', '#ffffff', '#cdbfa6'], bordo: '#9aa7b8', testo: '#1f2937', alone: '#ffffff' },
  { id: 'notte', it: 'Notte', en: 'Night', mare: '#000000', riva: '#2b2f36', terra: '#111317', sabbia: '#1b1d21', verde: '#14181a', ombra: '#0c0e11', citta: '#1d2026', strade: ['#f4f4f5', '#71757e', '#43464d'], bordo: '#000000', testo: '#e4e4e7', alone: '#000000' },
  { id: 'militare', it: 'Militare', en: 'Military', mare: '#1b2a2a', riva: '#59694b', terra: '#3a4230', sabbia: '#6a6344', verde: '#2f3d26', ombra: '#2a3122', citta: '#4b4d3c', strade: ['#e6c14a', '#b9b88f', '#8c7a4b'], bordo: '#1a2016', testo: '#e9e6c8', alone: '#1a2016' },
];

export interface Nome { font: string; peso: number; misura: number; spazio: number; alto: boolean; colore?: string; alone?: string; largo?: number; riga?: boolean; corsivo?: boolean }
/** Nove stili per i nomi delle zone; senza colore usano quello del tema. */
export const NOMI: { it: string; en: string; s: Nome }[] = [
  { it: 'Pulito', en: 'Clean', s: { font: 'Plus Jakarta Sans Variable', peso: 700, misura: 13, spazio: 0, alto: false } },
  { it: 'Maiuscolo largo', en: 'Wide caps', s: { font: 'Plus Jakarta Sans Variable', peso: 800, misura: 11, spazio: 3, alto: true } },
  { it: 'Tecnico', en: 'Technical', s: { font: 'Orbitron Variable', peso: 700, misura: 11, spazio: 1, alto: true } },
  { it: 'Neon', en: 'Neon', s: { font: 'Exo 2 Variable', peso: 800, misura: 14, spazio: 1, alto: true, colore: '#5eead4', alone: '#0f766e', largo: 7 } },
  { it: 'Condensato', en: 'Condensed', s: { font: 'Rajdhani', peso: 700, misura: 17, spazio: 0.5, alto: true } },
  { it: 'Targa', en: 'Plate', s: { font: 'Chakra Petch', peso: 700, misura: 12, spazio: 0.5, alto: true, colore: '#f8fafc', riga: true } },
  { it: 'Strada', en: 'Street', s: { font: 'Syne Variable', peso: 800, misura: 15, spazio: 0, alto: false, colore: '#fbbf24', alone: '#000000', largo: 6 } },
  { it: 'Atlante', en: 'Atlas', s: { font: 'Georgia, serif', peso: 700, misura: 15, spazio: 1, alto: false, corsivo: true } },
  { it: 'Leggero', en: 'Subtle', s: { font: 'Rajdhani', peso: 700, misura: 14, spazio: 2, alto: false, alone: 'transparent' } },
];

export interface Strada { it: string; en: string; metri: number; minimo: number; bordo: number; tratto?: number[]; colore?: string }
/** Due stili per gruppo: autostrade, vie urbane, sterrate. */
export const STRADE: { id: 'autostrade' | 'urbane' | 'rurali'; it: string; en: string; da: number; stili: Strada[] }[] = [
  { id: 'autostrade', it: 'Autostrade', en: 'Interstates', da: 0, stili: [{ it: 'Piena', en: 'Solid', metri: 12, minimo: 1.8, bordo: 1.5 }, { it: 'Luminosa', en: 'Glowing', metri: 8, minimo: 1.4, bordo: 6 }] },
  { id: 'urbane', it: 'Percorsi urbani', en: 'City roads', da: 0.045, stili: [{ it: 'Vie larghe', en: 'Wide', metri: 9, minimo: 0.9, bordo: 1 }, { it: 'Linee sottili', en: 'Thin lines', metri: 3, minimo: 0.6, bordo: 0 }] },
  { id: 'rurali', it: 'Percorsi rurali', en: 'Rural tracks', da: 0.07, stili: [{ it: 'Sterrato', en: 'Dirt', metri: 6, minimo: 0.8, bordo: 0 }, { it: 'Tratteggiato', en: 'Dashed', metri: 5, minimo: 0.9, bordo: 0, tratto: [26, 18] }] },
];

export interface Scelte { base: 'satellite' | 'nexo'; tema: string; nomi: number; autostrade: number; urbane: number; rurali: number; postali: boolean; accento: string; sfondo: string; percorso: string; spente: string[]; suoni: boolean }
export const INIZIO: Scelte = { base: 'nexo', tema: 'nexo', nomi: 1, autostrade: 1, urbane: 1, rurali: 1, postali: false, accento: '#2dd4bf', sfondo: '#080c16', percorso: '#c084fc', spente: [], suoni: true };
