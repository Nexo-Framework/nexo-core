export interface Station {
  id: string;
  nome: string;
  genere: string;
  colore: string;
  url: string;
}

export interface Prefs {
  volume: number;
  resume: boolean;
  outside: boolean;
  duck: boolean;
  hiss: boolean;
  last: string;
}

/** Una stazione che si sente adesso: volume, lato e quanto e' ovattata li calcola il gioco. */
export interface Source {
  id: string;
  gain: number;
  pan: number;
  cutoff: number;
}

export interface Mix {
  own: string;
  duck: number;
  sources: Source[];
}

export type DeckState = 'loading' | 'playing' | 'error';

export type GameMessage =
  | { action: 'init'; stations: Station[]; prefs: Prefs }
  | ({ action: 'mix' } & Mix)
  | { action: 'tuner'; open: boolean; id: string; volume: number }
  | { action: 'tuned'; id: string }
  | { action: 'prefs'; open: boolean; id: string; prefs: Prefs };
