import { stackDef } from './lib/items';
import { fetchNui, fetchRpc, onNuiMessage } from './lib/nui';
import type { AnnounceKind, ChatLine, Drift, HudValues, Kill, Match, MenuName, NoticeKind, Stats, Welcome } from './lib/types';
import { hudStore } from './store/hud';
import { addChat, addKill, gainXp, notify, showAnnounce, useUi } from './store/ui';
import { tr } from './lib/i18n';

/** Collega i messaggi C# -> NUI agli store, fuori da React. */
export function startBridge(): void {
  onNuiMessage<{ menu: MenuName | null }>('setMenu', (m) => useUi.setState({ menu: m.menu }));
  onNuiMessage<{ visible: boolean }>('hudVisible', (m) => useUi.setState({ hudVisible: m.visible }));
  onNuiMessage<HudValues>('hud', (m) => hudStore.setState(m));
  onNuiMessage<Stats>('stats', (m) => useUi.setState({ stats: m }));
  onNuiMessage<{ match: Match | null }>('match', (m) => useUi.setState({ match: m.match }));
  onNuiMessage<{ kind: NoticeKind; text: string }>('notify', (m) => notify(m.kind, m.text));
  onNuiMessage<Omit<Kill, 'key'>>('kill', addKill);
  onNuiMessage<{ title: string; sub: string; ms: number; kind: AnnounceKind }>('announce', (m) => showAnnounce(m.title, m.sub, m.ms, m.kind));
  onNuiMessage<{ amount: number; why: string }>('xp', (m) => gainXp(m.amount, m.why));
  onNuiMessage<Welcome>('welcome', (m) => useUi.setState({ welcome: m }));
  onNuiMessage<{ by: string | null }>('death', (m) => useUi.setState({ death: m.by ?? '' }));
  onNuiMessage('spawned', () => useUi.setState({ death: null }));
  onNuiMessage<Drift>('drift', (m) => useUi.setState({ drift: m.active ? m : null }));
  onNuiMessage<Omit<ChatLine, 'key'>>('chat', addChat);
  onNuiMessage('chatClear', () => useUi.setState({ chat: [] }));
  onNuiMessage<{ name: string; help: string | null }>('chatHint', (m) => useUi.setState((s) => ({
    chatHints: [...s.chatHints.filter((h) => h.name !== m.name), ...(m.help === null ? [] : [{ name: m.name, help: m.help }])],
  })));
  onNuiMessage<{ sex: number; look?: string; max: number[] }>('lookLimits', (m) => useUi.setState({ lookMax: m.max, lookFor: m.look ?? '' }));
  onNuiMessage<{ name: string; count: number; label?: string }>('gotItem', (m) => notify('ok', tr('Ricevuto: {0} x{1}', stackDef(m).label, m.count)));
  onNuiMessage<{ slot: number }>('quickUse', (m) => void fetchRpc('inv:use', '', m.slot).catch((e: Error) => notify('warn', e.message)));
  // Da qui in poi la pagina riceve: il client ripete menu e statistiche mandati prima.
  fetchNui('ready').catch(() => undefined);
}
