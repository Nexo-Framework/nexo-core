import { ArrowLeft, Bell, BriefcaseBusiness, Camera, Car, Crosshair as CrosshairIcon, Flashlight, HeartPulse, Home, Images, Landmark, Map as MapIcon, Medal, MessageSquare, Receipt, Settings, ShieldCheck, ShoppingCart, Signal, Trophy, UserRound, Users } from 'lucide-react';
import { useEffect, useState, type FocusEvent } from 'react';
import { fmt, levelOf } from '../../lib/level';
import { fetchNui, fetchRpc, isPhoneScreen, toMod } from '../../lib/nui';
import { setPhonePanel, usePhonePose } from '../../lib/phonePose';
import { photosElsewhere, takeStartApp } from '../../lib/phoneLink';
import { PhoneCursor } from './PhoneCursor';
import { PhoneRemote } from './PhoneRemote';
import { pref, setPref } from '../../lib/prefs';
import type { Boards, ChatResult, ContactList, DealerResult, GarageResult, InboxResult, InvoiceList, NoticeList, PhoneApp, PhoneAppResult, PoliceInfo } from '../../lib/types';
import { closeMenu, notify, openMenu, useUi } from '../../store/ui';
import { usePhoto, useTorch } from '../../store/phone';
import { CasaPanel } from '../casa/CasaPanel';
import { locale, tr } from '../../lib/i18n';
import { GalleryApp } from './GalleryApp';
import { GpsApp } from './GpsApp';
import { MirinoApp } from './MirinoApp';
import PhotoCamera from './PhotoCamera';
import { RaidCarApp } from './RaidCarApp';

type AppId = 'gps' | 'mirino' | 'camera' | 'gallery' | 'bank' | 'stats' | 'server' | 'char' | 'boards' | 'settings' | 'shop' | 'rent' | 'jobs' | 'garage' | 'dealer' | 'bills' | 'police' | 'sos' | 'casa' | 'messages' | 'contacts' | 'notices' | 'raidcar';
const APPS: { id: AppId; label: string; icon: typeof Landmark; color: string }[] = [
  { id: 'messages', label: tr('Messaggi'), icon: MessageSquare, color: 'from-sky-400 to-cyan-600' },
  { id: 'contacts', label: tr('Rubrica'), icon: Users, color: 'from-teal-400 to-emerald-600' },
  { id: 'notices', label: tr('Notifiche'), icon: Bell, color: 'from-amber-400 to-orange-600' },
  { id: 'gps', label: 'GPS', icon: MapIcon, color: 'from-lime-400 to-emerald-700' },
  { id: 'camera', label: tr('Fotocamera'), icon: Camera, color: 'from-zinc-400 to-zinc-700' },
  { id: 'gallery', label: tr('Galleria'), icon: Images, color: 'from-orange-400 to-rose-600' },
  { id: 'mirino', label: tr('Mirino'), icon: CrosshairIcon, color: 'from-red-400 to-red-700' },
  { id: 'bank', label: tr('Banca'), icon: Landmark, color: 'from-emerald-400 to-teal-600' },
  { id: 'stats', label: tr('Statistiche'), icon: Trophy, color: 'from-amber-400 to-orange-600' },
  { id: 'char', label: tr('Personaggio'), icon: UserRound, color: 'from-sky-400 to-blue-600' },
  { id: 'boards', label: tr('Classifiche'), icon: Medal, color: 'from-fuchsia-400 to-purple-600' },
  { id: 'settings', label: tr('Impostazioni'), icon: Settings, color: 'from-slate-400 to-slate-600' },
  { id: 'server', label: 'Server', icon: Signal, color: 'from-indigo-400 to-violet-600' },
];

// Il negozio dal telefono non c'e' nell'RP (si va di persona); il noleggio c'e' solo li'.
const appsIn = (mode: string) => [
  ...(mode === 'gangwar' ? [{ id: 'raidcar' as const, label: tr('Auto'), icon: Car, color: 'from-orange-400 to-red-600' }] : []),
  ...APPS,
  ...(mode === 'lobby' || mode === 'drift' ? [{ id: 'shop' as const, label: tr('Negozio'), icon: ShoppingCart, color: 'from-rose-400 to-pink-600' }] : []),
  ...(mode.startsWith('rp') ? [
    { id: 'garage' as const, label: tr('Garage'), icon: Car, color: 'from-sky-400 to-blue-600' },
    { id: 'dealer' as const, label: tr('Concessionario'), icon: ShoppingCart, color: 'from-amber-400 to-orange-600' },
    { id: 'bills' as const, label: tr('Fatture'), icon: Receipt, color: 'from-violet-400 to-purple-600' },
    { id: 'jobs' as const, label: tr('Lavoro'), icon: BriefcaseBusiness, color: 'from-emerald-400 to-teal-600' },
    { id: 'police' as const, label: tr('Polizia'), icon: ShieldCheck, color: 'from-blue-500 to-indigo-700' },
    { id: 'sos' as const, label: tr('Soccorso'), icon: HeartPulse, color: 'from-red-400 to-rose-600' },
    { id: 'casa' as const, label: tr('Casa'), icon: Home, color: 'from-lime-400 to-green-600' },
    { id: 'rent' as const, label: tr('Noleggio'), icon: Car, color: 'from-rose-400 to-pink-600' },
  ] : []),
];

const money = (n: number) => '$ ' + n.toLocaleString(locale());

// Icone e colori per le app aggiunte da altri script (token sicuri, vedi src/Logic/PhoneApps.cs).
const EXTRA_ICONS: Record<string, typeof Landmark> = {
  car: Car, bank: Landmark, shop: ShoppingCart, job: BriefcaseBusiness, stats: Trophy, board: Medal, settings: Settings, server: Signal, phone: UserRound,
};
const EXTRA_COLORS: Record<string, string> = {
  emerald: 'from-emerald-400 to-teal-600', rose: 'from-rose-400 to-pink-600', sky: 'from-sky-400 to-blue-600',
  amber: 'from-amber-400 to-orange-600', violet: 'from-violet-400 to-purple-600', slate: 'from-slate-400 to-slate-600',
};

/** Telefono (F3). Solo animazioni CSS: niente librerie, per restare leggero. */
export default function Phone() {
  const [app, setApp] = useState<AppId | null>(null);
  const [ext, setExt] = useState<PhoneApp | null>(null);
  const [extras, setExtras] = useState<PhoneApp[]>([]);
  const [chatWith, setChatWith] = useState('');
  const mode = useUi((s) => s.stats.mode);
  const msgUnread = useUi((s) => s.stats.msgUnread);
  const noticesUnread = useUi((s) => s.stats.noticesUnread);
  const current = appsIn(mode).find((a) => a.id === app); // anche le app che ci sono solo nell'RP
  useEffect(() => {
    fetchRpc<PhoneApp[]>('phone:apps').then((list) => setExtras(Array.isArray(list) ? list : []), () => {});
  }, []);
  // Avvisi per chi tiene il telefono in mano al personaggio (modulo a parte): telefono aperto, si sta scrivendo.
  const pose = usePhonePose();
  useEffect(() => { if (!isPhoneScreen) void toMod('telefono', 'pronto'); }, []);
  useEffect(() => { const a = takeStartApp(); if (a) setApp(a as AppId); }, [pose]);
  const typing = (on: boolean) => (e: FocusEvent) => {
    if (!isPhoneScreen && (e.target as HTMLElement).matches('input, textarea')) void toMod('telefono', 'scrive', on ? '1' : '0');
  };
  const openApp = (id: AppId) => {
    if (id === 'messages') setChatWith('');
    if (!(id === 'gallery' && photosElsewhere())) setApp(id);
  };
  const place = isPhoneScreen ? 'left-0 top-0 h-[640px]' : pose === 'hand' ? 'left-0 top-0 h-[640px] origin-top-left [will-change:transform]'
    : `menu-enter bottom-8 right-10 h-[min(640px,calc(100vh-80px))] ${pose === 'wait' ? 'invisible' : ''}`;
  const frame = isPhoneScreen ? '' : 'rounded-[2.4rem] border-[5px] border-slate-900 shadow-[0_20px_60px_rgba(0,0,0,0.7),0_0_0_1px_rgba(255,255,255,0.08)]';
  const photo = usePhoto((s) => s.on);
  const torch = useTorch((s) => s.on);
  const flip = () => fetchNui<{ on?: boolean }>('torch', { on: !torch }).then((r) => useTorch.setState({ on: !!r.on }), () => undefined);
  if (photo) return <PhotoCamera />; // il telefono torna dov'era quando si esce dalla fotocamera
  if (pose === 'model' && !isPhoneScreen) return <><PhoneCursor /><PhoneRemote /></>; // lo disegna il gioco sul modello: da qui solo mouse e tastiera
  const mine = extras.filter((a) => !APPS.some((b) => b.id === a.id) && (!a.modes || a.modes.split(',').includes(mode)));
  return (
    <div ref={setPhonePanel} onFocus={typing(true)} onBlur={typing(false)} className={`phone fixed ${place} flex w-[308px] flex-col overflow-hidden ${frame} bg-[radial-gradient(ellipse_at_top,#1e3a5f_0%,#0b1220_55%,#05070d_100%)] font-sans text-white`}>
      {!isPhoneScreen && <PhoneCursor />}
      <div className="flex items-center justify-between px-5 pt-3 text-xs text-white/70">
        <span>{new Date().toLocaleTimeString(locale(), { hour: '2-digit', minute: '2-digit' })}</span>
        <button onClick={() => void flip()} aria-pressed={torch} aria-label={torch ? tr('Spegni la torcia') : tr('Accendi la torcia')}
          className={`relative -my-1.5 ml-auto mr-1 flex h-7 w-9 items-center justify-center rounded-lg after:absolute after:-bottom-1.5 after:-left-2 after:right-0 after:-top-3 ${torch ? 'bg-amber-300 text-slate-900' : 'hover:bg-slot-hover'}`}>
          <Flashlight size={16} />
        </button>
        <button onClick={closeMenu} className="relative -my-1.5 -mr-2 flex h-7 w-9 items-center justify-center rounded-lg text-base after:absolute after:-inset-x-3 after:-bottom-1.5 after:-top-3 hover:bg-slot-hover" aria-label={tr('Chiudi')}>✕</button>
      </div>
      <div className="flex-1 overflow-auto p-5">
        {ext ? (
          <>
            <button data-pad-back onClick={() => setExt(null)} className="mb-4 flex items-center gap-2 text-sm font-semibold hover:text-accent-300">
              <ArrowLeft size={16} /> {ext.label}
            </button>
            <ExternalApp app={ext} />
          </>
        ) : current ? (
          <>
            <button data-pad-back onClick={() => setApp(null)} className="mb-4 flex items-center gap-2 text-sm font-semibold hover:text-accent-300">
              <ArrowLeft size={16} /> {current.label}
            </button>
            {app === 'gps' && <div className="absolute inset-x-0 bottom-0 top-20 overflow-hidden rounded-b-[2.1rem]"><GpsApp /></div>}
            {app === 'camera' && <CameraApp />}
            {app === 'gallery' && <GalleryApp />}
            {app === 'mirino' && <MirinoApp />}
            {app === 'bank' && <Bank />}
            {app === 'stats' && <StatsApp />}
            {app === 'char' && <CharacterApp />}
            {app === 'boards' && <BoardsApp />}
            {app === 'settings' && <SettingsApp />}
            {app === 'server' && <Server />}
            {app === 'raidcar' && <RaidCarApp />}
            {app === 'garage' && <GarageApp />}
            {app === 'dealer' && <DealerApp />}
            {app === 'bills' && <BillsApp />}
            {app === 'police' && <PoliceApp />}
            {app === 'sos' && <SosApp />}
            {app === 'casa' && <CasaPanel />}
            {app === 'messages' && <MessagesApp initial={chatWith} />}
            {app === 'contacts' && <ContactsApp onChat={(cid) => { setChatWith(cid); setApp('messages'); }} />}
            {app === 'notices' && <NoticesApp />}
          </>
        ) : (
          <div className="grid grid-cols-3 gap-4 pt-3">
            {appsIn(mode).map((a) => {
              const badge = a.id === 'messages' ? msgUnread : a.id === 'notices' ? noticesUnread : 0;
              return (
                <button key={a.id} onClick={() => {
                  if (a.id === 'shop' || a.id === 'jobs') openMenu(a.id);
                  else if (a.id === 'rent') rent();
                  else openApp(a.id);
                }} className="flex flex-col items-center gap-1.5">
                  <span className={`relative flex h-13 w-13 items-center justify-center rounded-2xl bg-gradient-to-br ${a.color}`}>
                    <a.icon size={24} />
                    {badge > 0 && <span className="absolute -right-1 -top-1 flex h-5 min-w-5 items-center justify-center rounded-full bg-rose-500 px-1 text-[10px] font-bold text-white">{badge > 99 ? '99+' : badge}</span>}
                  </span>
                  <span className="text-[11px] text-white/80">{a.label}</span>
                </button>
              );
            })}
            <button onClick={() => void flip()} aria-pressed={torch} className="flex flex-col items-center gap-1.5">
              <span className={`flex h-13 w-13 items-center justify-center rounded-2xl ${torch ? 'bg-amber-300 text-slate-900 shadow-[0_0_22px_rgba(252,211,77,0.75)]' : 'bg-gradient-to-br from-yellow-500 to-amber-800'}`}><Flashlight size={24} /></span>
              <span className="text-[11px] text-white/80">{tr('Torcia')}</span>
            </button>
            {mine.map((a) => {
              const Icon = EXTRA_ICONS[a.icon] ?? BriefcaseBusiness;
              const color = EXTRA_COLORS[a.color] ?? EXTRA_COLORS.slate;
              return (
                <button key={a.id} onClick={() => { setApp(null); setExt(a); }} className="flex flex-col items-center gap-1.5">
                  <span className={`flex h-13 w-13 items-center justify-center rounded-2xl bg-gradient-to-br ${color}`}><Icon size={24} /></span>
                  <span className="text-[11px] text-white/80">{a.label}</span>
                </button>
              );
            })}
          </div>
        )}
      </div>
    </div>
  );
}

/** App aggiunta da un altro script: chiama la sua RPC e mostra righe etichetta/valore o un testo. */
function ExternalApp({ app }: { app: PhoneApp }) {
  const [data, setData] = useState<PhoneAppResult | null>(null);
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(true);
  useEffect(() => {
    let alive = true;
    setBusy(true);
    setError('');
    fetchRpc<PhoneAppResult>(app.rpc).then((r) => { if (alive) { setData(r ?? {}); setBusy(false); } }, (e: Error) => { if (alive) { setError(e.message); setBusy(false); } });
    return () => { alive = false; };
  }, [app.rpc]);
  if (busy) return <p className="py-6 text-center text-xs text-white/70">{tr('Caricamento…')}</p>;
  if (error) return <p className="text-xs text-rose-300">{error}</p>;
  const rows = data?.rows ?? [];
  return (
    <div className="flex flex-col gap-2">
      {data?.title && <p className="mb-1 text-lg font-semibold">{data.title}</p>}
      {data?.text && <p className="text-xs leading-relaxed text-white/80">{data.text}</p>}
      {rows.map((r, i) => <Row key={i} label={r.label} value={r.value} />)}
      {!data?.text && rows.length === 0 && <p className="py-6 text-center text-xs text-white/70">{tr('Nessun dato.')}</p>}
    </div>
  );
}

/** La fotocamera la apre il gioco: se non puo' (in auto, a terra) risponde con il motivo. */
function CameraApp() {
  const [error, setError] = useState('');
  const start = () => {
    setError('');
    fetchNui<{ ok: boolean; error?: string }>('photoMode', { on: true }).then((r) => setError(r.ok ? '' : (r.error ?? '')), (e: Error) => setError(e.message));
  };
  return (
    <div className="grid place-items-center gap-4 rounded-2xl bg-white/10 p-7 text-center text-sm">
      <Camera size={44} />
      <p className="text-xs leading-relaxed text-white/70">{tr('Le foto restano nella Galleria, solo sul tuo PC.')}</p>
      <button onClick={start} className="w-full rounded-xl bg-accent-600 py-2.5 text-sm font-medium hover:bg-accent-500">{tr('Apri la fotocamera')}</button>
      {error && <p role="alert" className="text-xs text-rose-300">{error}</p>}
    </div>
  );
}

async function rent() {
  try {
    await fetchRpc('rp:rent');
    closeMenu();
  } catch (e) {
    notify('error', (e as Error).message);
  }
}

const BOARDS: [keyof Boards, string][] = [['xp', tr('Livello')], ['kills', tr('Kill')], ['wins', tr('Vittorie')], ['drift', 'Drift']];

function BoardsApp() {
  const [data, setData] = useState<Boards | null>(null);
  const [board, setBoard] = useState<keyof Boards>('xp');
  const [error, setError] = useState('');
  const me = useUi((s) => s.stats.name);
  useEffect(() => {
    fetchRpc<Boards>('boards').then(setData, (e: Error) => setError(e.message));
  }, []);
  const rows = data?.[board] ?? [];
  return (
    <>
      <div className="mb-3 grid grid-cols-4 gap-0.5 rounded-lg bg-inset p-0.5 text-[11px]" role="tablist">
        {BOARDS.map(([id, label]) => <button key={id} role="tab" aria-selected={id === board} onClick={() => setBoard(id)} className={`rounded-md py-1.5 ${id === board ? 'bg-white/20 font-semibold' : 'text-white/70 hover:text-white'}`}>{label}</button>)}
      </div>
      {error && <p className="text-xs text-rose-300">{error}</p>}
      {data && rows.length === 0 && <p className="py-6 text-center text-xs text-white/70">{tr('Ancora nessuno in classifica.')}</p>}
      <ol className="flex flex-col gap-0.5">
        {rows.map((r, i) => (
          <li key={i} className={`flex items-baseline gap-2 rounded-lg px-2.5 py-1.5 text-sm ${r.name === me ? 'bg-white/15 font-semibold' : ''}`}>
            <span className="w-4 text-xs text-white/60">{i + 1}</span>
            <span className="min-w-0 flex-1 truncate">{r.name}</span>
            <span className="tabular-nums">{board === 'xp' ? tr('Liv. {0}', r.level) : fmt(r.value)}</span>
          </li>
        ))}
      </ol>
    </>
  );
}

function SettingsApp() {
  return (
    <div className="flex flex-col gap-2">
      <p className="mb-1 text-xs leading-relaxed text-white/70">{tr('Se il gioco va a scatti, spegni qualcosa.')}</p>
      <Toggle k="icons" label={tr('Icone animate')} />
      <Toggle k="moments" label={tr('Animazioni grandi')} />
      <Toggle k="screens" label={tr('Maxischermi')} />
    </div>
  );
}

function Toggle({ k, label }: { k: Parameters<typeof pref>[0]; label: string }) {
  const [on, setOn] = useState(pref(k));
  return (
    <button role="switch" aria-checked={on} onClick={() => { setPref(k, !on); setOn(!on); }} className="flex items-center justify-between rounded-xl bg-white/10 px-3.5 py-2.5 text-sm hover:bg-white/15">
      {label}
      <span className={`flex h-5 w-9 rounded-full p-0.5 transition-colors ${on ? 'bg-accent-500' : 'bg-black/50'}`}><i className={`h-4 w-4 rounded-full bg-white transition-transform ${on ? 'translate-x-4' : ''}`} /></span>
    </button>
  );
}

function Row({ label, value }: { label: string; value: string | number }) {
  return (
    <div className="flex items-baseline justify-between rounded-xl bg-white/10 px-3.5 py-2.5">
      <span className="text-xs text-white/70">{label}</span>
      <span className="font-mono text-base font-semibold tabular-nums">{value}</span>
    </div>
  );
}

function Bank() {
  const { cash, bank } = useUi((s) => s.stats);
  const [text, setText] = useState('');
  const amount = Number(text) || 0;
  const move = async (n: number) => {
    try {
      await fetchRpc('bank:move', '', n);
      setText('');
    } catch (e) {
      notify('error', (e as Error).message);
    }
  };
  return (
    <div className="flex flex-col gap-2">
      <Row label={tr('Banca')} value={money(bank)} />
      <Row label={tr('Contanti')} value={money(cash)} />
      <input
        value={text}
        onChange={(e) => setText(e.target.value.replace(/\D/g, '').slice(0, 9))}
        placeholder={tr('Importo')}
        className="mt-2 rounded-xl border border-line bg-inset px-3.5 py-2.5 font-mono outline-none placeholder:text-white/40 focus:border-accent-400"
      />
      <div className="grid grid-cols-2 gap-2">
        <button disabled={amount < 1 || amount > cash} onClick={() => move(amount)} className="rounded-xl bg-accent-600 py-2.5 text-sm font-medium enabled:hover:bg-accent-500 disabled:opacity-40">{tr('Versa')}</button>
        <button disabled={amount < 1 || amount > bank} onClick={() => move(-amount)} className="rounded-xl bg-white/15 py-2.5 text-sm font-medium enabled:hover:bg-white/25 disabled:opacity-40">{tr('Preleva')}</button>
      </div>
    </div>
  );
}

function StatsApp() {
  const { kills, deaths, xp, wins, drift } = useUi((s) => s.stats);
  const { level, into, need } = levelOf(xp);
  return (
    <div className="flex flex-col gap-2">
      <Row label={tr('Livello {0}', level)} value={`${fmt(into)}/${fmt(need)}`} />
      <Row label={tr('Eliminazioni')} value={kills} />
      <Row label={tr('Morti')} value={deaths} />
      <Row label={tr('Rapporto')} value={(kills / Math.max(1, deaths)).toFixed(2)} />
      <Row label={tr('Vittorie')} value={wins} />
      <Row label={tr('Record drift')} value={fmt(drift)} />
    </div>
  );
}

function CharacterApp() {
  const { name, mode } = useUi((s) => s.stats);
  const lobby = mode === 'lobby';
  const go = (rpc: string) => fetchRpc(rpc).catch((e: Error) => notify('error', e.message));
  return (
    <div className="flex flex-col gap-2">
      <p className="mb-2 text-lg font-semibold">{name}</p>
      <button disabled={!lobby} onClick={() => go('char:edit')} className="rounded-xl bg-white/15 py-2.5 text-sm font-medium enabled:hover:bg-white/25 disabled:opacity-40">{tr('Modifica aspetto')}</button>
      <button disabled={!lobby} onClick={() => go('char:switch')} className="rounded-xl bg-white/15 py-2.5 text-sm font-medium enabled:hover:bg-white/25 disabled:opacity-40">{tr('Cambia personaggio')}</button>
      {!lobby && <p className="text-xs leading-relaxed text-white/70">{tr('Puoi farlo solo nella lobby.')}</p>}
    </div>
  );
}

const CAR_STATE: Record<string, string> = { parked: tr('In garage'), out: tr('Fuori'), impounded: tr('Sequestrata') };

const timeLeft = (s: number) => (s <= 0 ? '0 s' : s >= 60 ? tr('{0} min {1} s', Math.floor(s / 60), String(s % 60).padStart(2, '0')) : `${s} s`);

/** Polizia (RP): arresto in cella, multa e scarcerazione anticipata per i gradi superiori; tutti vedono il proprio timer in cella. */
function PoliceApp() {
  const [data, setData] = useState<PoliceInfo | null>(null);
  const [msg, setMsg] = useState<{ ok: boolean; text: string } | null>(null);
  const [target, setTarget] = useState<number | null>(null);
  const [seconds, setSeconds] = useState('300');
  const [jailReason, setJailReason] = useState('');
  const [fineAmount, setFineAmount] = useState('500');
  const [fineReason, setFineReason] = useState('');
  useEffect(() => {
    fetchRpc<PoliceInfo>('police:info').then(setData, (e: Error) => setMsg({ ok: false, text: e.message }));
  }, []);
  const act = async (rpc: string, s: string, done: string) => {
    if (!target) return;
    setMsg(null);
    try {
      setData(await fetchRpc<PoliceInfo>(rpc, s, target));
      setMsg({ ok: true, text: done });
    } catch (e) {
      setMsg({ ok: false, text: (e as Error).message });
    }
  };
  if (!data) return <p className="py-6 text-center text-xs text-white/70">{tr('Caricamento…')}</p>;
  const picked = data.near.find((p) => p.id === target);
  return (
    <div className="flex flex-col gap-2">
      {data.jailed && <p className="rounded-lg bg-rose-500/15 px-2.5 py-2 text-xs text-rose-200">{tr('In cella: {0} rimasti{1}', timeLeft(data.jailLeft), data.jailReason ? ` — ${data.jailReason}` : '')}</p>}
      {!data.open && !data.jailed && <p className="rounded-lg bg-amber-500/15 px-2.5 py-2 text-xs text-amber-200">{data.why}</p>}
      {data.open && (
        <>
          <p className="text-[11px] text-white/60">{tr('Giocatori vicini (entro 25 m):')}</p>
          {data.near.length === 0 && <p className="py-4 text-center text-xs text-white/70">{tr('Nessuno nei paraggi.')}</p>}
          {data.near.map((p) => (
            <button key={p.id} onClick={() => { setTarget(p.id); setMsg(null); }} className={`flex items-center justify-between rounded-lg px-2.5 py-1.5 text-left text-xs ${target === p.id ? 'bg-white/20' : 'bg-white/10 hover:bg-white/15'}`}>
              <span className="truncate">{p.name} <span className="text-white/50">#{p.id}</span></span>
              <span className="shrink-0 pl-2 text-[11px] text-white/60">{p.jailed ? tr('cella {0}', timeLeft(p.jailLeft)) : `${p.distance} m`}</span>
            </button>
          ))}
          {picked && (
            <div className="mt-1 flex flex-col gap-2 rounded-xl bg-white/10 p-2.5 text-xs">
              <p className="truncate text-sm font-semibold">{picked.name}</p>
              {picked.jailed ? (
                <>
                  <p className="text-[11px] text-rose-200">{tr('In cella: {0} rimasti', timeLeft(picked.jailLeft))}</p>
                  {picked.canRelease && <button onClick={() => act('police:release', '', tr('Scarcerato'))} className="rounded-lg bg-amber-500 py-1.5 text-[11px] font-semibold text-amber-950 hover:bg-amber-400">{tr('Scarcera (grado superiore)')}</button>}
                </>
              ) : (
                <>
                  {!picked.near && <p className="text-[11px] text-amber-200">{tr('Avvicinati entro 6 m per agire.')}</p>}
                  <div className="border-t border-line pt-2">
                    <p className="mb-1 text-[11px] font-semibold">{tr('Arresta')}</p>
                    <div className="flex gap-1.5">
                      <input value={seconds} onChange={(e) => setSeconds(e.target.value.replace(/\D/g, '').slice(0, 4))} placeholder={tr('Secondi')} aria-label={tr('Secondi in cella')} className="w-20 rounded-lg border border-line bg-inset px-2 py-1.5 text-xs outline-none focus:border-blue-400" />
                      <input value={jailReason} onChange={(e) => setJailReason(e.target.value.slice(0, 160))} placeholder={tr('Motivo')} aria-label={tr('Motivo arresto')} className="min-w-0 flex-1 rounded-lg border border-line bg-inset px-2 py-1.5 text-xs outline-none focus:border-blue-400" />
                    </div>
                    <button disabled={!picked.near} onClick={() => act('police:arrest', `${seconds}|${jailReason}`, tr('Arrestato'))} className="mt-1.5 w-full rounded-lg bg-blue-500 py-1.5 text-[11px] font-semibold text-blue-950 enabled:hover:bg-blue-400 disabled:bg-white/10 disabled:text-dim">{tr('Arresta')}</button>
                  </div>
                  <div className="border-t border-line pt-2">
                    <p className="mb-1 text-[11px] font-semibold">{tr('Multa')}</p>
                    <div className="flex gap-1.5">
                      <input value={fineAmount} onChange={(e) => setFineAmount(e.target.value.replace(/\D/g, '').slice(0, 7))} placeholder={tr('Importo')} aria-label={tr('Importo multa')} className="w-20 rounded-lg border border-line bg-inset px-2 py-1.5 font-mono text-xs outline-none focus:border-blue-400" />
                      <input value={fineReason} onChange={(e) => setFineReason(e.target.value.slice(0, 80))} placeholder={tr('Motivo')} aria-label={tr('Motivo multa')} className="min-w-0 flex-1 rounded-lg border border-line bg-inset px-2 py-1.5 text-xs outline-none focus:border-blue-400" />
                    </div>
                    <button disabled={!picked.near} onClick={() => act('police:fine', `${fineAmount}|${fineReason}`, tr('Multa emessa'))} className="mt-1.5 w-full rounded-lg bg-amber-500 py-1.5 text-[11px] font-semibold text-amber-950 enabled:hover:bg-amber-400 disabled:bg-white/10 disabled:text-dim">{tr('Multa')}</button>
                  </div>
                </>
              )}
            </div>
          )}
        </>
      )}
      {msg && <p className={`min-h-4 text-[11px] ${msg.ok ? 'text-emerald-300' : 'text-rose-300'}`} role="status">{msg.text}</p>}
    </div>
  );
}

/** Soccorso (RP): chiama i medici in turno, che ricevono la posizione sulla mappa. */
function SosApp() {
  const [msg, setMsg] = useState<{ ok: boolean; text: string } | null>(null);
  const call = async () => {
    setMsg(null);
    try {
      await fetchRpc('ems:call');
      setMsg({ ok: true, text: tr('Soccorso chiamato: i medici in turno sono stati avvisati') });
    } catch (e) {
      setMsg({ ok: false, text: (e as Error).message });
    }
  };
  return (
    <div className="flex flex-col gap-3">
      <p className="text-xs leading-relaxed text-white/70">{tr('Chiama un medico in turno: riceve la tua posizione segnata sulla mappa.')}</p>
      <button onClick={call} className="w-full rounded-xl bg-rose-500 py-2.5 text-sm font-semibold text-rose-950 hover:bg-rose-400">{tr('Chiama soccorso')}</button>
      {msg && <p className={`text-[11px] ${msg.ok ? 'text-emerald-300' : 'text-rose-300'}`} role="status">{msg.text}</p>}
    </div>
  );
}

const INVOICE_STATE: Record<string, { label: string; cls: string }> = {
  open: { label: tr('Aperta'), cls: 'bg-amber-500/20 text-amber-200' },
  expired: { label: tr('Scaduta'), cls: 'bg-rose-500/20 text-rose-200' },
  paid: { label: tr('Pagata'), cls: 'bg-emerald-500/20 text-emerald-200' },
};

/** Fatture e multe (RP): elenco del personaggio, pagamento con conferma (prima contanti, poi banca). */
function BillsApp() {
  const [data, setData] = useState<InvoiceList | null>(null);
  const [msg, setMsg] = useState<{ ok: boolean; text: string } | null>(null);
  const [confirm, setConfirm] = useState(0);
  useEffect(() => {
    fetchRpc<InvoiceList>('invoice:list').then(setData, (e: Error) => setMsg({ ok: false, text: e.message }));
  }, []);
  const pay = async (id: number, amount: number) => {
    setConfirm(0);
    try {
      setData(await fetchRpc<InvoiceList>('invoice:pay', '', id));
      setMsg({ ok: true, text: tr('Fattura #{0} pagata: -$ {1}', id, fmt(amount)) });
    } catch (e) {
      setMsg({ ok: false, text: (e as Error).message });
    }
  };
  if (!data) return <p className="py-6 text-center text-xs text-white/70">{tr('Caricamento…')}</p>;
  return (
    <div className="flex flex-col gap-2">
      <div className="flex items-center justify-between text-[11px] text-white/60">
        <span>{tr('Da pagare:')} <span className="font-mono text-amber-200">$ {fmt(data.openTotal)}</span></span>
        <span className="font-mono">$ {fmt(data.money)}</span>
      </div>
      {data.invoices.length === 0 && <p className="py-6 text-center text-xs text-white/70">{tr('Nessuna fattura.')}</p>}
      {data.invoices.map((i) => {
        const st = INVOICE_STATE[i.state] ?? INVOICE_STATE.open;
        return (
          <div key={i.id} className="rounded-xl bg-white/10 p-2.5 text-xs">
            <div className="flex items-baseline justify-between gap-2">
              <span className="truncate text-sm font-semibold">#{i.id} · {i.reason}</span>
              <span className={`rounded px-1.5 py-0.5 text-[10px] ${st.cls}`}>{st.label}</span>
            </div>
            <div className="mt-0.5 flex justify-between text-[11px] text-white/60">
              <span>{i.issuerLabel}</span>
              <span className="font-mono text-white/90">$ {fmt(i.amount)}</span>
            </div>
            {i.due > 0 && i.state !== 'paid' && <p className="mt-1 text-[11px] text-white/50">{tr('Scade il {0}', new Date(i.due * 1000).toLocaleDateString(locale()))}</p>}
            {i.state === 'paid' && <p className="mt-1 text-[11px] text-emerald-300/80">{tr('Pagata il {0}', new Date(i.paidAt * 1000).toLocaleDateString(locale()))}</p>}
            {i.state !== 'paid' && (
              <div className="mt-2">
                {confirm === i.id
                  ? <button onClick={() => pay(i.id, i.amount)} className="w-full rounded-lg bg-rose-500 py-1.5 text-[11px] font-semibold text-rose-950">{tr('Confermi il pagamento di $ {0}?', fmt(i.amount))}</button>
                  : <button disabled={data.money < i.amount} onClick={() => setConfirm(i.id)} className="w-full rounded-lg bg-accent-500 py-1.5 text-[11px] font-semibold text-accent-950 enabled:hover:bg-accent-400 disabled:bg-white/10 disabled:text-dim">{tr('Paga ($ {0})', fmt(i.amount))}</button>}
              </div>
            )}
          </div>
        );
      })}
      {msg && <p className={`min-h-4 text-[11px] ${msg.ok ? 'text-emerald-300' : 'text-rose-300'}`} role="status">{msg.text}</p>}
    </div>
  );
}

/** Garage (RP): elenco delle auto di proprietà, richiama al garage vicino, parcheggia, vendi o ritira dal sequestro. */
function GarageApp() {
  const [data, setData] = useState<GarageResult | null>(null);
  const [msg, setMsg] = useState<{ ok: boolean; text: string } | null>(null);
  const [confirm, setConfirm] = useState('');
  useEffect(() => {
    fetchRpc<GarageResult>('garage:list').then(setData, (e: Error) => setMsg({ ok: false, text: e.message }));
  }, []);
  const act = async (rpc: string, plate: string, done: string) => {
    setConfirm('');
    try {
      setData(await fetchRpc<GarageResult>(rpc, plate));
      setMsg({ ok: true, text: done });
    } catch (e) {
      setMsg({ ok: false, text: (e as Error).message });
    }
  };
  if (!data) return <p className="py-6 text-center text-xs text-white/70">{tr('Caricamento…')}</p>;
  const near = data.garages.find((g) => g.near);
  return (
    <div className="flex flex-col gap-2">
      <div className="flex items-center justify-between text-[11px] text-white/60"><span>{tr('Posti auto: {0}/{1}', data.used, data.max)}</span><span className="font-mono">$ {fmt(data.money)}</span></div>
      {!data.open && <p className="rounded-lg bg-amber-500/15 px-2.5 py-2 text-xs text-amber-200">{data.why}</p>}
      {near && <p className="text-[11px] text-accent-300">{tr('Sei al {0}', near.label)}</p>}
      {data.cars.length === 0 && <p className="py-6 text-center text-xs text-white/70">{tr('Nessun veicolo. Compra qualcosa dal Concessionario.')}</p>}
      {data.cars.map((v) => {
        const g = data.garages.find((x) => x.id === v.garage);
        const canSummon = data.open && v.state === 'parked' && !!g?.near;
        const canPark = data.open && v.state === 'out' && !!near;
        return (
          <div key={v.plate} className="rounded-xl bg-white/10 p-2.5 text-xs">
            <div className="flex items-baseline justify-between gap-2">
              <span className="truncate text-sm font-semibold">{v.name}</span>
              <span className={`rounded px-1.5 py-0.5 text-[10px] ${v.state === 'parked' ? 'bg-emerald-500/20 text-emerald-200' : v.state === 'out' ? 'bg-sky-500/20 text-sky-200' : 'bg-rose-500/20 text-rose-200'}`}>{CAR_STATE[v.state] ?? v.state}</span>
            </div>
            <div className="mt-0.5 flex justify-between text-[11px] text-white/60"><span>{v.brand} · {v.plate}</span><span>{v.garageLabel || '—'}</span></div>
            {v.state === 'impounded' && <p className="mt-1 text-[11px] text-rose-200">{tr('Sequestrata ({0}): $ {1} per il ritiro', v.reason === 'distrutta' ? tr('distrutta') : v.reason === 'abbandonata' ? tr('abbandonata') : tr('sequestrata'), fmt(v.fee))}</p>}
            {v.state === 'parked' && g && !g.near && <p className="mt-1 text-[11px] text-white/50">{tr('Vai al {0} per ritirarla', g.label)}</p>}
            <div className="mt-2 flex flex-wrap gap-1.5">
              {v.state === 'parked' && <button disabled={!canSummon} onClick={() => act('garage:summon', v.plate, tr('Auto ritirata'))} className="rounded-lg bg-accent-500 px-2.5 py-1.5 text-[11px] font-semibold text-accent-950 enabled:hover:bg-accent-400 disabled:bg-white/10 disabled:text-dim">{tr('Richiama')}</button>}
              {v.state === 'out' && <button disabled={!canPark} onClick={() => act('garage:park', v.plate, tr('Auto parcheggiata'))} className="rounded-lg bg-sky-500 px-2.5 py-1.5 text-[11px] font-semibold text-sky-950 enabled:hover:bg-sky-400 disabled:bg-white/10 disabled:text-dim">{tr('Parcheggia')}</button>}
              {v.state === 'impounded' && <button disabled={!data.open || data.money < v.fee} onClick={() => act('garage:release', v.plate, tr('Auto ritirata dal sequestro'))} className="rounded-lg bg-amber-500 px-2.5 py-1.5 text-[11px] font-semibold text-amber-950 enabled:hover:bg-amber-400 disabled:bg-white/10 disabled:text-dim">{tr('Ritira ($ {0})', fmt(v.fee))}</button>}
              {v.state === 'parked' && (confirm === v.plate
                ? <button onClick={() => act('garage:sell', v.plate, tr('Venduta per $ {0}', fmt(v.resale)))} className="rounded-lg bg-rose-500 px-2.5 py-1.5 text-[11px] font-semibold text-rose-950">{tr('Confermi?')}</button>
                : <button onClick={() => setConfirm(v.plate)} className="rounded-lg bg-white/10 px-2.5 py-1.5 text-[11px] hover:bg-white/20">{tr('Vendi ($ {0})', fmt(v.resale))}</button>)}
            </div>
          </div>
        );
      })}
      {msg && <p className={`min-h-4 text-[11px] ${msg.ok ? 'text-emerald-300' : 'text-rose-300'}`} role="status">{msg.text}</p>}
    </div>
  );
}

/** Concessionario (RP): catalogo veicoli con acquisto confermato; soldi e posti li controlla il server. */
function DealerApp() {
  const [data, setData] = useState<DealerResult | null>(null);
  const [msg, setMsg] = useState<{ ok: boolean; text: string } | null>(null);
  const [confirm, setConfirm] = useState('');
  useEffect(() => {
    fetchRpc<DealerResult>('dealer:list').then(setData, (e: Error) => setMsg({ ok: false, text: e.message }));
  }, []);
  const buy = async (model: string) => {
    setConfirm('');
    try {
      setData(await fetchRpc<DealerResult>('dealer:buy', model));
      setMsg({ ok: true, text: tr('Acquisto fatto: lo trovi in garage') });
    } catch (e) {
      setMsg({ ok: false, text: (e as Error).message });
    }
  };
  if (!data) return <p className="py-6 text-center text-xs text-white/70">{tr('Caricamento…')}</p>;
  const noSlot = data.full || data.used >= data.max;
  return (
    <div className="flex flex-col gap-2">
      <div className="flex items-center justify-between text-[11px] text-white/60"><span>{tr('Posti auto: {0}/{1}', data.used, data.max)}</span><span className="font-mono">$ {fmt(data.money)}</span></div>
      {!data.open && <p className="rounded-lg bg-amber-500/15 px-2.5 py-2 text-xs text-amber-200">{data.why}</p>}
      {data.open && noSlot && <p className="rounded-lg bg-amber-500/15 px-2.5 py-2 text-xs text-amber-200">{data.full ? tr('Tutti i garage sono pieni.') : tr('Hai finito i posti auto: vendine uno.')}</p>}
      {data.items.map((i) => (
        <div key={i.model} className="rounded-xl bg-white/10 p-2.5 text-xs">
          <div className="flex items-baseline justify-between gap-2"><span className="truncate text-sm font-semibold">{i.name}</span><span className="font-mono text-accent-300">$ {fmt(i.price)}</span></div>
          <div className="mt-0.5 text-[11px] text-white/60">{i.brand} · {tr(i.category)}</div>
          <div className="mt-2">
            {confirm === i.model
              ? <button onClick={() => buy(i.model)} className="w-full rounded-lg bg-rose-500 py-1.5 text-[11px] font-semibold text-rose-950">{tr("Confermi l'acquisto?")}</button>
              : <button disabled={!data.open || noSlot || data.money < i.price} onClick={() => setConfirm(i.model)} className="w-full rounded-lg bg-accent-500 py-1.5 text-[11px] font-semibold text-accent-950 enabled:hover:bg-accent-400 disabled:bg-white/10 disabled:text-dim">{tr('Compra')}</button>}
          </div>
        </div>
      ))}
      {msg && <p className={`min-h-4 text-[11px] ${msg.ok ? 'text-emerald-300' : 'text-rose-300'}`} role="status">{msg.text}</p>}
    </div>
  );
}

/** Messaggi (M7.2): elenco conversazioni, nuovo messaggio per numero (codice personaggio), storico e invio. */
function MessagesApp({ initial }: { initial: string }) {
  const [inbox, setInbox] = useState<InboxResult | null>(null);
  const [other, setOther] = useState('');
  const [chat, setChat] = useState<ChatResult | null>(null);
  const [code, setCode] = useState('');
  const [text, setText] = useState('');
  const [msg, setMsg] = useState<{ ok: boolean; text: string } | null>(null);
  const [busy, setBusy] = useState(false);

  const loadInbox = () => fetchRpc<InboxResult>('msg:inbox').then(setInbox, (e: Error) => setMsg({ ok: false, text: e.message }));
  const openChat = async (cid: string) => {
    if (!cid) return;
    setOther(cid);
    setChat(null);
    setMsg(null);
    try {
      setChat(await fetchRpc<ChatResult>('msg:chat', cid));
      void loadInbox();
    } catch (e) {
      setMsg({ ok: false, text: (e as Error).message });
      setOther('');
    }
  };
  useEffect(() => {
    void loadInbox();
    if (initial) void openChat(initial);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  const send = async () => {
    if (!other || !text.trim() || busy) return;
    setBusy(true);
    setMsg(null);
    try {
      setChat(await fetchRpc<ChatResult>('msg:send', `${other}|${text}`));
      setText('');
      void loadInbox();
    } catch (e) {
      setMsg({ ok: false, text: (e as Error).message });
    } finally {
      setBusy(false);
    }
  };
  const call = async () => {
    if (!other) return;
    setMsg(null);
    try {
      await fetchRpc('phone:call', other);
      setMsg({ ok: true, text: tr('Squillo inviato: la voce la gestisce lo script voce esterno') });
    } catch (e) {
      setMsg({ ok: false, text: (e as Error).message });
    }
  };
  const saveContact = async () => {
    if (!other) return;
    setMsg(null);
    try {
      await fetchRpc('contact:add', other);
      setMsg({ ok: true, text: tr('Salvato in rubrica') });
    } catch (e) {
      setMsg({ ok: false, text: (e as Error).message });
    }
  };

  if (other) {
    return (
      <div className="flex flex-col gap-2">
        <div className="flex items-center gap-1.5">
          <button onClick={() => { setOther(''); setChat(null); setMsg(null); void loadInbox(); }} className="rounded-lg bg-white/10 px-2 py-1 text-[11px] hover:bg-white/20">{tr('← Chat')}</button>
          <span className="min-w-0 flex-1 truncate text-sm font-semibold">{chat ? chat.name : other}</span>
          <button onClick={call} className="rounded-lg bg-white/10 px-2 py-1 text-[11px] hover:bg-white/20">{tr('Chiama')}</button>
          <button onClick={saveContact} className="rounded-lg bg-white/10 px-2 py-1 text-[11px] hover:bg-white/20">{tr('+Rubrica')}</button>
        </div>
        <div className="flex max-h-60 min-h-24 flex-col gap-1.5 overflow-y-auto">
          {!chat && <p className="py-6 text-center text-xs text-white/70">{tr('Caricamento…')}</p>}
          {chat && chat.messages.length === 0 && <p className="py-6 text-center text-xs text-white/70">{tr('Nessun messaggio. Scrivi tu il primo.')}</p>}
          {chat && chat.messages.map((m) => (
            <div key={m.id} className={`max-w-[85%] rounded-xl px-2.5 py-1.5 text-xs ${m.from === chat.me ? 'self-end bg-accent-600/70' : 'self-start bg-white/10'}`}>
              <p className="break-words">{m.text}</p>
              <p className="mt-0.5 text-[10px] text-white/50">{new Date(m.time * 1000).toLocaleTimeString(locale(), { hour: '2-digit', minute: '2-digit' })}</p>
            </div>
          ))}
        </div>
        <div className="flex gap-1.5">
          <input value={text} onChange={(e) => setText(e.target.value.slice(0, 160))} onKeyDown={(e) => { if (e.key === 'Enter') void send(); }} placeholder={tr('Messaggio')} aria-label={tr('Messaggio')} className="min-w-0 flex-1 rounded-lg border border-line bg-inset px-2.5 py-1.5 text-xs outline-none focus:border-accent-400" />
          <button disabled={busy || !text.trim()} onClick={send} className="rounded-lg bg-accent-500 px-3 py-1.5 text-[11px] font-semibold text-accent-950 enabled:hover:bg-accent-400 disabled:opacity-40">{tr('Invia')}</button>
        </div>
        {msg && <p className={`min-h-4 text-[11px] ${msg.ok ? 'text-emerald-300' : 'text-rose-300'}`} role="status">{msg.text}</p>}
      </div>
    );
  }
  return (
    <div className="flex flex-col gap-2">
      {inbox && <p className="text-[11px] text-white/60">{tr('Il tuo numero:')} <span className="font-mono text-white/90">{inbox.me}</span></p>}
      {inbox && inbox.chats.length === 0 && <p className="py-4 text-center text-xs text-white/70">{tr('Nessuna conversazione.')}</p>}
      {inbox?.chats.map((c) => (
        <button key={c.cid} onClick={() => void openChat(c.cid)} className="flex items-center gap-2 rounded-xl bg-white/10 px-2.5 py-2 text-left hover:bg-white/15">
          <span className="min-w-0 flex-1">
            <span className="flex items-baseline justify-between gap-2">
              <span className="truncate text-sm font-semibold">{c.name}</span>
              <span className="shrink-0 text-[10px] text-white/45">{new Date(c.time * 1000).toLocaleTimeString(locale(), { hour: '2-digit', minute: '2-digit' })}</span>
            </span>
            <span className="block truncate text-[11px] text-white/60">{c.last}</span>
          </span>
          {c.unread > 0 && <span className="flex h-5 min-w-5 shrink-0 items-center justify-center rounded-full bg-rose-500 px-1 text-[10px] font-bold">{c.unread}</span>}
        </button>
      ))}
      <div className="mt-1 flex gap-1.5">
        <input value={code} onChange={(e) => setCode(e.target.value.toUpperCase().replace(/[^A-Z0-9]/g, '').slice(0, 8))} placeholder={tr('Numero (es. ABC12345)')} aria-label={tr('Numero destinatario')} className="min-w-0 flex-1 rounded-lg border border-line bg-inset px-2.5 py-1.5 font-mono text-xs outline-none focus:border-accent-400" />
        <button disabled={code.length < 4} onClick={() => void openChat(code)} className="rounded-lg bg-sky-500 px-3 py-1.5 text-[11px] font-semibold text-sky-950 enabled:hover:bg-sky-400 disabled:opacity-40">{tr('Scrivi')}</button>
      </div>
      {msg && <p className={`min-h-4 text-[11px] ${msg.ok ? 'text-emerald-300' : 'text-rose-300'}`} role="status">{msg.text}</p>}
    </div>
  );
}

/** Rubrica (M7.3): contatti salvati con numero (codice personaggio), online/offline, scrivi e rimuovi. */
function ContactsApp({ onChat }: { onChat: (cid: string) => void }) {
  const [data, setData] = useState<ContactList | null>(null);
  const [code, setCode] = useState('');
  const [name, setName] = useState('');
  const [msg, setMsg] = useState<{ ok: boolean; text: string } | null>(null);
  useEffect(() => { fetchRpc<ContactList>('contact:list').then(setData, (e: Error) => setMsg({ ok: false, text: e.message })); }, []);
  const act = async (rpc: string, s: string, done: string) => {
    setMsg(null);
    try {
      setData(await fetchRpc<ContactList>(rpc, s));
      setMsg({ ok: true, text: done });
    } catch (e) {
      setMsg({ ok: false, text: (e as Error).message });
    }
  };
  const add = async () => {
    if (code.length < 4) return;
    const label = name.trim();
    await act('contact:add', label ? `${code}|${label}` : code, tr('Contatto salvato'));
    setCode('');
    setName('');
  };
  return (
    <div className="flex flex-col gap-2">
      {data && <p className="text-[11px] text-white/60">{tr('Il tuo numero:')} <span className="font-mono text-white/90">{data.me}</span></p>}
      {data && data.contacts.length === 0 && <p className="py-4 text-center text-xs text-white/70">{tr('Rubrica vuota: aggiungi un numero qui sotto.')}</p>}
      {data?.contacts.map((c) => (
        <div key={c.cid} className="flex items-center gap-2 rounded-xl bg-white/10 px-2.5 py-2">
          <span className={`h-2 w-2 shrink-0 rounded-full ${c.online ? 'bg-emerald-400' : 'bg-white/25'}`} title={c.online ? tr('Online') : tr('Offline')} />
          <span className="min-w-0 flex-1">
            <span className="block truncate text-sm font-semibold">{c.name}</span>
            <span className="block truncate font-mono text-[10px] text-white/50">{c.cid}</span>
          </span>
          <button onClick={() => onChat(c.cid)} className="rounded-lg bg-sky-500 px-2 py-1 text-[10px] font-semibold text-sky-950 hover:bg-sky-400">{tr('Scrivi')}</button>
          <button onClick={() => void act('contact:remove', c.cid, tr('Contatto rimosso'))} aria-label={tr('Togli {0}', c.name)} className="rounded-lg bg-white/10 px-2 py-1 text-[10px] hover:bg-white/20">✕</button>
        </div>
      ))}
      <div className="mt-1 flex flex-col gap-1.5">
        <input value={code} onChange={(e) => setCode(e.target.value.toUpperCase().replace(/[^A-Z0-9]/g, '').slice(0, 8))} placeholder={tr('Numero (es. ABC12345)')} aria-label={tr('Numero contatto')} className="rounded-lg border border-line bg-inset px-2.5 py-1.5 font-mono text-xs outline-none focus:border-accent-400" />
        <div className="flex gap-1.5">
          <input value={name} onChange={(e) => setName(e.target.value.slice(0, 24))} placeholder={tr('Nome (facoltativo)')} aria-label={tr('Nome contatto')} className="min-w-0 flex-1 rounded-lg border border-line bg-inset px-2.5 py-1.5 text-xs outline-none focus:border-accent-400" />
          <button disabled={code.length < 4} onClick={add} className="rounded-lg bg-accent-500 px-3 py-1.5 text-[11px] font-semibold text-accent-950 enabled:hover:bg-accent-400 disabled:opacity-40">{tr('Aggiungi')}</button>
        </div>
      </div>
      {msg && <p className={`min-h-4 text-[11px] ${msg.ok ? 'text-emerald-300' : 'text-rose-300'}`} role="status">{msg.text}</p>}
    </div>
  );
}

const NOTICE_STYLE: Record<string, string> = { info: 'bg-sky-400', ok: 'bg-emerald-400', warn: 'bg-amber-400', error: 'bg-rose-400', money: 'bg-emerald-300' };

/** Centro notifiche (M7.3): messaggi, fatture, stipendi, sequestri, casa e avvisi; tocca per segnare letta. */
function NoticesApp() {
  const [data, setData] = useState<NoticeList | null>(null);
  const [msg, setMsg] = useState('');
  useEffect(() => { fetchRpc<NoticeList>('phone:notices').then(setData, (e: Error) => setMsg(e.message)); }, []);
  const mark = async (id: number) => {
    setMsg('');
    try {
      setData(await fetchRpc<NoticeList>('phone:noticesRead', '', id));
    } catch (e) {
      setMsg((e as Error).message);
    }
  };
  if (!data) return <p className="py-6 text-center text-xs text-white/70">{msg || tr('Caricamento…')}</p>;
  return (
    <div className="flex flex-col gap-2">
      <div className="flex items-center justify-between text-[11px] text-white/60">
        <span>{data.notices.length === 0 ? tr('Nessuna notifica') : tr('{0} non lette su {1}', data.unread, data.notices.length)}</span>
        {data.unread > 0 && <button onClick={() => void mark(0)} className="rounded-lg bg-white/10 px-2 py-1 text-[10px] hover:bg-white/20">{tr('Segna tutte lette')}</button>}
      </div>
      {data.notices.length === 0 && <p className="py-6 text-center text-xs text-white/70">{tr('Qui arrivano messaggi, fatture, stipendi, sequestri e avvisi della casa.')}</p>}
      {data.notices.map((n) => (
        <button key={n.id} onClick={() => { if (!n.read) void mark(n.id); }} className={`flex items-start gap-2 rounded-xl px-2.5 py-2 text-left text-xs ${n.read ? 'bg-slot' : 'bg-white/15'}`}>
          <span className={`mt-1 h-2 w-2 shrink-0 rounded-full ${NOTICE_STYLE[n.kind] ?? 'bg-slate-300'}`} />
          <span className="min-w-0 flex-1">
            <span className={`block break-words ${n.read ? 'text-white/60' : 'font-medium text-white/90'}`}>{n.text}</span>
            <span className="mt-0.5 block text-[10px] text-white/45">{new Date(n.time * 1000).toLocaleString(locale(), { day: '2-digit', month: '2-digit', hour: '2-digit', minute: '2-digit' })}</span>
          </span>
          {!n.read && <span className="mt-1 h-2 w-2 shrink-0 rounded-full bg-rose-400" />}
        </button>
      ))}
      {msg && <p className="text-[11px] text-rose-300" role="status">{msg}</p>}
    </div>
  );
}

function Server() {
  const [result, setResult] = useState('');
  const ping = async () => {
    const t = performance.now();
    try {
      await fetchRpc('ping');
      setResult(tr('Risposta in {0} ms', Math.round(performance.now() - t)));
    } catch (e) {
      setResult((e as Error).message);
    }
  };
  return (
    <>
      <button onClick={ping} className="w-full rounded-xl bg-indigo-500 py-2.5 text-sm font-medium hover:bg-indigo-400">{tr('Prova la connessione')}</button>
      {result && <p className="mt-3 text-center text-xs text-white/70">{result}</p>}
    </>
  );
}
