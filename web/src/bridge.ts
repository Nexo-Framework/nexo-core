import { usePvpKit, type PvpKitView } from './store/pvpKit';
import { stackDef } from './lib/items';
import { uiSound } from './lib/uiSounds';
import { setAimlab, usePlay, type AimView, type DuelMatch, type DuelQueue, type PowerView, type PvpSquadreView, type PvpView, type RaidView, type RoyaleView, type RushView, type SportView, type WheelItem } from './store/play';
import { fetchNui, fetchRpc, isPhoneScreen, onNuiMessage } from './lib/nui';
import { useHand } from './store/hand';
import type { AnnounceKind, Bag, ItemStack, ChatLine, Drift, DriftCar, HudValues, Kill, Match, MenuName, GangPickView, MotoPickView, NoticeKind, RaceView, Stats, Welcome } from './lib/types';
import { padPress, padStick } from './lib/pad';
import { setPadDevice } from './store/pad';
import { useGta, useSettings, type GtaRow, type Settings } from './store/settings';
import { gpsStore, useDealer, usePhoto, useTorch, type GpsPosition, type PhotoState } from './store/phone';
import { driftCarStore, hudStore } from './store/hud';
import { setPhonePose } from './lib/phonePose';
import { addChat, addKill, gainXp, notify, showAnnounce, useUi, type DeathCam } from './store/ui';
import { useDials, type DialId, type DialPlace } from './lib/dials';
import { sendOutside, startHudLayout, useMapInfo, type MapInfo } from './store/hudLayout';
import { useGearbox, type GearId } from './lib/gearbox';
import { useNosFx } from './lib/nosFx';
import { useKillFx } from './lib/killFx';
import { tr } from './lib/i18n';

/** Collega i messaggi C# -> NUI agli store, fuori da React. */
export function startBridge(): void {
  onNuiMessage<{ menu: MenuName | null }>('setMenu', (m) => {
    if (m.menu !== 'phone') setPhonePose({ pose: 'center' });
    useUi.setState({ menu: m.menu });
  });
  onNuiMessage<{ pose: string; p?: number[] }>('phonePose', setPhonePose);
  onNuiMessage<{ visible: boolean }>('hudVisible', (m) => useUi.setState({ hudVisible: m.visible }));
  onNuiMessage<Partial<HudValues>>('hud', (m) => hudStore.setState({ angle: 0, handbrake: false, ...m }));
  onNuiMessage<Stats>('stats', (m) => useUi.setState(['drift', 'moto', 'motocross'].includes(m.mode) ? { stats: m, ...(m.mode === 'moto' ? {} : { motoPick: null }) } : { stats: m, race: null, motoPick: null }));
  onNuiMessage<{ match: Match | null }>('match', (m) => useUi.setState({ match: m.match }));
  onNuiMessage<{ kind: NoticeKind; text: string }>('notify', (m) => notify(m.kind, m.text));
  onNuiMessage<Omit<Kill, 'key'>>('kill', addKill);
  onNuiMessage<{ title: string; sub: string; ms: number; kind: AnnounceKind }>('announce', (m) => showAnnounce(m.title, m.sub, m.ms, m.kind));
  onNuiMessage<{ amount: number; why: string }>('xp', (m) => gainXp(m.amount, m.why));
  onNuiMessage<Welcome>('welcome', (m) => useUi.setState({ welcome: m }));
  onNuiMessage<{ by: string | null }>('death', (m) => useUi.setState({ death: m.by ?? '' }));
  onNuiMessage('spawned', () => useUi.setState({ death: null, deathCam: null }));
  onNuiMessage<{ card: DeathCam | null }>('deathCam', (m) => useUi.setState({ deathCam: m.card }));
  onNuiMessage<ReturnType<typeof useKillFx.getState>>('killFx', ({ style, on }) => useKillFx.setState({ style, on }));
  onNuiMessage<Drift>('drift', (m) => useUi.setState({ drift: m.active ? m : null }));
  onNuiMessage<DriftCar>('driftCar', ({ nos, boost, turbo, tyres }) => driftCarStore.setState({ nos, boost, turbo, tyres }));
  onNuiMessage<{ style: DialId; places: Record<DialId, DialPlace | null> }>('dials', ({ style, places }) => useDials.setState({ style, places }));
  onNuiMessage<{ id: GearId; manual: boolean; clutch: boolean }>('gearbox', ({ id, manual, clutch }) => useGearbox.setState({ [id]: { manual, clutch } }));
  onNuiMessage<ReturnType<typeof useNosFx.getState>>('nosFx', ({ style, looks }) => useNosFx.setState({ style, looks }));
  // Un'altra risorsa e' ripartita e chiede dove sta il suo pezzo; la minimappa dice anche quanto e' grande.
  onNuiMessage<{ map?: MapInfo }>('hudAsk', (m) => { if (m.map) useMapInfo.setState({ info: m.map }); sendOutside(true); });
  onNuiMessage<{ race: RaceView | null }>('race', (m) => useUi.setState({ race: m.race }));
  onNuiMessage<{ gangPick: GangPickView | null }>('gangPick', (m) => useUi.setState({ gangPick: m.gangPick }));
  onNuiMessage<{ motoPick: MotoPickView | null }>('motoPick', (m) => useUi.setState({ motoPick: m.motoPick }));
  onNuiMessage<Omit<ChatLine, 'key' | 'at'>>('chat', addChat);
  onNuiMessage('chatClear', () => useUi.setState({ chat: [] }));
  onNuiMessage<{ on: boolean; step: number; max: number; speed: number }>('noclip', ({ on, step, max, speed }) => useUi.setState({ noclip: on ? { step, max, speed } : null }));
  onNuiMessage<{ name: string; help: string | null }>('chatHint', (m) => useUi.setState((s) => ({
    chatHints: [...s.chatHints.filter((h) => h.name !== m.name), ...(m.help === null ? [] : [{ name: m.name, help: m.help }])],
  })));
  onNuiMessage<{ sex: number; look?: string; max: number[]; bodies?: number[] }>('lookLimits', (m) => useUi.setState({ lookMax: m.max, lookFor: m.look ?? '', bodies: { sex: m.sex, at: m.bodies ?? [] } }));
  onNuiMessage<{ name: string; count: number; label?: string }>('gotItem', (m) => notify('ok', tr('Ricevuto: {0} x{1}', stackDef(m).label, m.count)));
  onNuiMessage<Partial<AimView>>('aimlab', setAimlab);
  onNuiMessage<{ hud: RushView }>('rush', (m) => usePlay.setState({ rush: m.hud?.show ? m.hud : null }));
  onNuiMessage<RaidView>('raid', (m) => usePlay.setState({ raid: m.show ? m : null }));
  onNuiMessage<RoyaleView>('royale', (m) => usePlay.setState({ royale: m.show ? m : null }));
  onNuiMessage<SportView>('sport', (m) => usePlay.setState({ sport: m.show ? m : null }));
  onNuiMessage<{ data: PowerView }>('ipower', (m) => usePlay.setState({ power: m.data }));
  onNuiMessage<{ data: { queue?: DuelQueue; match?: DuelMatch | null } }>('ipowerDuel', (m) => usePlay.setState({ ...(m.data.queue && { queue: m.data.queue }), duel: m.data.match ?? null }));
  onNuiMessage<{ data: PvpView }>('pvp', (m) => usePlay.setState({ pvp: m.data }));
  onNuiMessage<{ data: PvpKitView }>('pvpKit', (m) => usePvpKit.setState(m.data));
  onNuiMessage<{ data: PvpSquadreView }>('pvpsquadre', (m) => usePlay.setState({ pvpsquadre: m.data }));
  onNuiMessage<{ items: WheelItem[] }>('wheel', (m) => usePlay.setState({ wheel: m.items, wheelAt: -1 }));
  onNuiMessage<{ at: number }>('wheelAt', (m) => { if (m.at >= 0) uiSound.hover(); usePlay.setState({ wheelAt: m.at }); });
  onNuiMessage<{ show: boolean; scope: boolean; spread: number; enemy: boolean }>('aim', (m) => usePlay.setState({ aim: m }));
  onNuiMessage<{ item: ItemStack[] | null; giving: boolean }>('hand', (m) => useHand.setState({ item: m.item?.[0] ?? null, giving: m.giving }));
  // Ruota rapida dell'inventario (G): il gioco dice quando aprirla e dove si punta, qui si sa che cosa c'e' in borsa.
  onNuiMessage('bagWheel', () => void fetchRpc<Bag>('inv:get').then((bag) => {
    const seen = new Set<string>();
    const wheel = bag.slots.flatMap((stack, slot): WheelItem[] => {
      if (!stack || !stackDef(stack).usable || stack.wear === 0 || seen.has(stack.name) || seen.size >= 8) return [];
      seen.add(stack.name);
      return [{ icon: 'inventory', label: stackDef(stack).label, ammo: -1, stack, slot }];
    });
    usePlay.setState({ wheel, wheelAt: -1 });
    if (wheel.length === 0) notify('info', tr('Non hai oggetti da usare'));
    void fetchNui('bagWheel', { n: wheel.length });
  }).catch((e: Error) => notify('warn', e.message)));
  onNuiMessage<{ at: number }>('bagWheelEnd', (m) => {
    const slot = usePlay.getState().wheel[m.at]?.slot;
    usePlay.setState({ wheel: [], wheelAt: -1 });
    if (slot !== undefined) void fetchRpc('inv:use', '', slot).catch((e: Error) => notify('warn', e.message));
  });
  onNuiMessage<{ slot: number }>('quickUse', (m) => void fetchRpc('inv:use', '', m.slot).catch((e: Error) => notify('warn', e.message)));
  onNuiMessage<GpsPosition>('gps', ({ x, y, heading, pin, pinX, pinY }) => gpsStore.setState({ me: { x, y, heading, pin, pinX, pinY } }));
  onNuiMessage<PhotoState>('photo', ({ on, selfie, zoom, shots }) => usePhoto.setState({ on, selfie, zoom, shots }));
  onNuiMessage<{ on: boolean }>('torch', (m) => useTorch.setState({ on: m.on }));
  onNuiMessage<{ model: string }>('dealerCar', (m) => useDealer.setState({ model: m.model }));
  onNuiMessage<{ on: boolean; only?: boolean }>('padDevice', (m) => setPadDevice(m.on, m.only === true));
  onNuiMessage<Settings>('settings', ({ boost, lod, showFps, fps, hud, view, voice, gta, gtaFailed }) => useSettings.setState({ boost, lod, showFps, fps, hud, view, voice, gta: gta === true, gtaFailed: gtaFailed === true }));
  onNuiMessage<{ page: string; dirty: boolean; rows: GtaRow[] }>('gtaRows', ({ page, dirty, rows }) => useGta.setState({ page, dirty, rows }));
  onNuiMessage<{ fps: number }>('fps', (m) => useSettings.setState({ fps: m.fps }));
  onNuiMessage<{ key: string }>('pad', (m) => padPress(m.key));
  onNuiMessage<{ x: number; y: number; zoom: number }>('padStick', (m) => padStick(m.x / 100, m.y / 100, m.zoom / 100));
  // Da qui in poi la pagina riceve: il client ripete menu e statistiche mandati prima.
  if (!isPhoneScreen) { fetchNui('ready').catch(() => undefined); startHudLayout(); }
}
