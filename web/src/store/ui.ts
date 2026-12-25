import { create } from 'zustand';
import { fetchNui } from '../lib/nui';
import { pref } from '../lib/prefs';
import type { Announce, AnnounceKind, ChatLine, Drift, Kill, Match, MenuName, Notice, NoticeKind, Stats, Welcome } from '../lib/types';

interface UiState {
  menu: MenuName | null;
  hudVisible: boolean;
  stats: Stats;
  match: Match | null;
  notices: Notice[];
  kills: Kill[];
  announce: Announce | null;
  /** animazioni grandi (vittoria, livello, ingresso): una alla volta, le altre aspettano */
  moments: Announce[];
  welcome: Welcome | null;
  xpGain: { key: number; amount: number; why: string } | null;
  /** nome di chi ti ha eliminato, '' = da solo, null = sei vivo */
  death: string | null;
  drift: Drift | null;
  chat: ChatLine[];
  /** comandi aggiunti da altri script con chat:addSuggestion */
  chatHints: { name: string; help: string }[];
  /** valori massimi dei cursori dell'aspetto, letti dal gioco (stesso ordine di lib/look.ts) */
  lookMax: number[];
  /** aspetto a cui si riferiscono: quante varianti ci sono dipende dal modello indossato */
  lookFor: string;
}

export const useUi = create<UiState>(() => ({
  menu: null,
  hudVisible: false,
  stats: { id: 0, cash: 0, bank: 0, kills: 0, deaths: 0, mode: 'lobby', name: '', xp: 0, wins: 0, drift: 0, food: 100, water: 100, job: '', msgUnread: 0, noticesUnread: 0 },
  match: null,
  notices: [],
  kills: [],
  announce: null,
  moments: [],
  welcome: null,
  xpGain: null,
  death: null,
  drift: null,
  chat: [],
  chatHints: [],
  lookMax: [],
  lookFor: '',
}));

let nextKey = 0;

export function notify(kind: NoticeKind, text: string): void {
  const key = ++nextKey;
  useUi.setState((s) => ({ notices: [...s.notices.slice(-4), { key, kind, text }] }));
  setTimeout(() => useUi.setState((s) => ({ notices: s.notices.filter((n) => n.key !== key) })), kind === 'info' ? 7000 : 4500);
}

export function addKill(kill: Omit<Kill, 'key'>): void {
  const key = ++nextKey;
  useUi.setState((s) => ({ kills: [...s.kills.slice(-4), { ...kill, key }] }));
  setTimeout(() => useUi.setState((s) => ({ kills: s.kills.filter((k) => k.key !== key) })), 6000);
}

export function showAnnounce(title: string, sub: string, ms: number, kind: AnnounceKind = 'info'): void {
  const key = ++nextKey;
  const item = { key, title, sub, ms, kind };
  if (kind !== 'info' && pref('moments')) {
    useUi.setState((s) => ({ moments: [...s.moments.slice(0, 3), item] }));
    return;
  }
  useUi.setState({ announce: item });
  setTimeout(() => useUi.setState((s) => (s.announce?.key === key ? { announce: null } : s)), ms);
}

export const momentDone = (key: number) => useUi.setState((s) => ({ moments: s.moments.filter((m) => m.key !== key) }));

export function gainXp(amount: number, why: string): void {
  const key = ++nextKey;
  useUi.setState({ xpGain: { key, amount, why } });
  setTimeout(() => useUi.setState((s) => (s.xpGain?.key === key ? { xpGain: null } : s)), 2600);
}

/** Passa da un menu all'altro avvisando il gioco. */
export function openMenu(menu: MenuName): void {
  useUi.setState({ menu });
  fetchNui('open', { menu }).catch(() => undefined);
}

export function addChat(line: Omit<ChatLine, 'key'>): void {
  useUi.setState((s) => ({ chat: [...s.chat.slice(-59), { ...line, key: ++nextKey }] }));
}

/** Chiude il menu attivo e rilascia il mouse lato C#. */
export function closeMenu(): void {
  useUi.setState({ menu: null });
  fetchNui('close').catch(() => undefined);
}
