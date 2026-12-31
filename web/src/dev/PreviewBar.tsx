import { ChevronDown, ChevronLeft, ChevronRight } from 'lucide-react';
import { useEffect, useRef, useState } from 'react';
import { mount, unmount } from 'svelte';
import Loading from '../../loading/Loading.svelte';
import Screen from '../../screen/Screen.svelte';
import { boards, showScene, type Scene } from './mocks';

const GROUPS: [string, [Scene, string][]][] = [
  ['Ingresso', [['loading', 'Caricamento con logo 3D'], ['characters', 'Personaggi'], ['creator', 'Creatore'], ['lobby', 'Statistiche nella lobby'], ['screens', 'Maxischermi']]],
  ['Menu', [['modes', 'Modalità (F5)'], ['rp', 'Full RP e Semi RP (F4)'], ['shop', 'Negozio'], ['inventory', 'Inventario (TAB)'], ['trunk', 'Baule dell\'auto (K)'], ['deposit', 'Deposito (RP)'], ['lab', 'Laboratorio inventario'], ['handedit', 'Oggetti in mano'], ['phone', 'Telefono (F3)'], ['chat', 'Chat (T)'], ['pause', 'Pausa (ESC)'], ['notify', 'Notifiche (posizione)'], ['jobs', 'Lavori (RP)'], ['admin', 'Admin (F10)'], ['guide', 'Guida (F1)']]],
  ['Altre modalità', [['adminquick', 'Admin rapido e noclip (F11)'], ['aimlab', 'Aim Lab, menu'], ['aimrun', 'Aim Lab'], ['ipower', 'iPower, sfide'], ['ipowerring', 'iPower, gara a RB Ring'], ['ipowerguide', 'iPower, guida F1'], ['ipowerrun', 'iPower, inseguimento'], ['rush', 'Rush District'], ['raid', 'Extraction'], ['royale', 'Battle Royale'], ['zombie', 'Zombie'], ['zombieguide', 'Zombie, guida'], ['sport', 'Calcio'], ['sporttrain', 'Calcio, allenamento'], ['radio', 'Radio'], ['tuner', 'Radio in auto'], ['mirino', 'Mirino'], ['wheel', 'Ruota delle armi'], ['scope', 'Ottica'], ['gps', 'Telefono, GPS'], ['photo', 'Telefono, fotocamera'], ['gallery', 'Telefono, galleria'], ['mirapp', 'Telefono, mirino'], ['dealer', 'Concessionario'], ['visuals', 'Admin, visuali'], ['hub', 'Controller, ruota dei menu'], ['pad', 'Controller, selezione']]],
  ['In gioco', [['enter', 'Ingresso in Arena'], ['pvp', 'PvP Mappe'], ['pvpsquadre', 'PvP Squadre'], ['game', 'In partita'], ['hurt', 'Colpi e poca vita'], ['win', 'Vittoria'], ['level', 'Nuovo livello'], ['drift', 'Drift'], ['driftguide', 'Guida del Drift'], ['race', 'Gara'], ['gungame', 'Gungame'], ['duel', 'Duello'], ['city', 'In città (RP)'], ['work', 'Al lavoro (RP)'], ['dead', 'Eliminato'], ['deathcam', 'Gang War, cam di morte'], ['killguide', 'Gang War, guida ed effetti'], ['raidphone', 'Gang War, telefono'], ['wheelmany', 'Gang War, ruota'], ['gangpick', 'Gang War, scelta gang'], ['turf', 'Gang War, Ballas'], ['turftake', 'Gang War, conquista']]],
];
const SCENES = GROUPS.flatMap(([, s]) => s);
const read = () => SCENES.find(([id]) => '#' + id === location.hash)?.[0] ?? 'loading';

/** Solo anteprima nel browser: barra per passare da una schermata all'altra. Non entra nel pacchetto per il gioco. */
export function PreviewBar() {
  const [scene, setScene] = useState<Scene>(read);
  const [open, setOpen] = useState(false);
  const index = SCENES.findIndex(([id]) => id === scene);
  const go = (id: Scene) => {
    setOpen(false);
    if (id === scene) showScene(id);
    else location.hash = id;
  };
  const step = (by: number) => go(SCENES[(index + by + SCENES.length) % SCENES.length][0]);
  useEffect(() => showScene(scene), [scene]);
  useEffect(() => {
    const fit = () => (document.documentElement.style.zoom = String(Math.min(1, innerWidth / 1180)));
    const hash = () => setScene(read());
    fit();
    addEventListener('resize', fit);
    addEventListener('hashchange', hash);
    return () => {
      removeEventListener('resize', fit);
      removeEventListener('hashchange', hash);
    };
  }, []);
  return (
    <>
      {scene === 'loading' && <LoadingScreen />}
      {(scene === 'characters' || scene === 'creator') && <Dummy />}
      {scene === 'screens' && <Screens />}
      <nav className="fixed left-1/2 top-3 z-50 -translate-x-1/2 rounded-xl bg-white p-1 font-sans text-[13px] font-medium text-slate-900 shadow-lg">
        <div className="flex items-center justify-between gap-1">
          <button aria-label="Schermata precedente" onClick={() => step(-1)} className="rounded-lg p-1.5 hover:bg-slate-200"><ChevronLeft size={18} /></button>
          <button aria-expanded={open} onClick={() => setOpen(!open)} className="flex w-64 items-center justify-center gap-1.5 rounded-lg px-2 py-1.5 hover:bg-slate-200">
            {SCENES[index][1]} <span className="font-normal text-slate-500">{index + 1} di {SCENES.length}</span> <ChevronDown size={15} />
          </button>
          <button aria-label="Schermata successiva" onClick={() => step(1)} className="rounded-lg p-1.5 hover:bg-slate-200"><ChevronRight size={18} /></button>
        </div>
        {open && (
          <div className="grid grid-cols-3 gap-2 border-t border-slate-200 p-2">
            {GROUPS.map(([title, list]) => (
              <div key={title} className="flex w-48 flex-col">
                <span className="px-2.5 pb-1 text-xs text-slate-500">{title}</span>
                {list.map(([id, label]) => <button key={id} onClick={() => go(id)} className={`rounded-lg px-2.5 py-1.5 text-left ${scene === id ? 'bg-slate-900 text-white' : 'hover:bg-slate-200'}`}>{label}</button>)}
              </div>
            ))}
          </div>
        )}
      </nav>
    </>
  );
}

function LoadingScreen() {
  const ref = useRef<HTMLDivElement>(null);
  useEffect(() => {
    const app = mount(Loading, { target: ref.current!, props: { demo: true } });
    return () => void unmount(app);
  }, []);
  return <div ref={ref} className="fixed inset-0 z-40" />;
}

/** I tre maxischermi come si vedono nel gioco: gli stessi dati, tre pagine diverse. */
function Screens() {
  const ref = useRef<HTMLDivElement>(null);
  const [mode, setMode] = useState('lobby');
  useEffect(() => {
    const app = mount(Screen, { target: ref.current! });
    return () => void unmount(app);
  }, []);
  useEffect(() => {
    const send = (kind: string, data: unknown) => window.postMessage({ kind, data }, '*');
    const match = (a: number, b: number) => ({ match: { title: mode === 'arena' ? 'Arena PvP' : 'Drift', sub: '', seconds: -1, rows: [{ id: 1, name: 'Nico', value: String(a) }, { id: 2, name: 'Giulia', value: String(b) }, { id: 3, name: 'Kevin', value: '4' }].sort((x, y) => +y.value - +x.value) } });
    const t = window.setTimeout(() => {
      send('mode', mode);
      send('stats', { name: 'Tony Marini', xp: 9120, kills: 31, wins: 4, drift: 7725 });
      send('boards', boards);
      if (mode !== 'lobby') send('match', mode === 'arena' ? match(11, 14) : match(3120, 4875));
    }, 50);
    // Qualcuno supera il primo: la riga sale da sola.
    const u = window.setTimeout(() => {
      if (mode !== 'lobby') send('match', mode === 'arena' ? match(15, 14) : match(10240, 4875));
      if (mode === 'drift') send('boards', { ...boards, drift: [{ name: 'Tony Marini', value: 10240, level: 8 }, ...boards.drift] });
    }, 2500);
    return () => { clearTimeout(t); clearTimeout(u); };
  }, [mode]);
  return (
    <div className="fixed inset-0 z-40 flex flex-col items-center justify-center gap-6 bg-[#1a2230] font-sans text-white">
      <div className="mt-10 bg-black p-3 shadow-2xl" style={{ zoom: 0.8 }}><div ref={ref} /></div>
      <div className="flex gap-1 rounded-xl bg-black/30 p-1 text-sm">
        {[['lobby', 'Lobby'], ['drift', 'Partenza del Drift'], ['arena', 'Arena']].map(([id, label]) => <button key={id} aria-pressed={id === mode} onClick={() => setMode(id)} className={`rounded-lg px-4 py-2 ${id === mode ? 'bg-white font-semibold text-slate-900' : 'hover:bg-white/10'}`}>{label}</button>)}
      </div>
    </div>
  );
}

/** Sagoma al posto del personaggio vero, che si vede solo nel gioco. */
function Dummy() {
  const [look, setLook] = useState<number[]>([]);
  const [part, setPart] = useState('body');
  useEffect(() => {
    const l = (e: Event) => setLook((e as CustomEvent<string>).detail.split(',').map(Number));
    const c = (e: Event) => setPart((e as CustomEvent<string>).detail);
    addEventListener('dev-look', l);
    addEventListener('dev-camera', c);
    return () => {
      removeEventListener('dev-look', l);
      removeEventListener('dev-camera', c);
    };
  }, []);
  const view = part === 'face' ? '60 0 80 100' : part === 'chest' ? '30 50 140 170' : part === 'legs' ? '30 190 140 170' : '0 -10 200 390';
  const female = look[0] === 1;
  return (
    <div className="pointer-events-none fixed inset-0 -z-10 flex flex-col items-center justify-end pb-14 pr-[150px] font-sans">
      <svg viewBox={view} className="h-[78%]" fill={`hsl(22 32% ${64 - (look[4] ?? 50) * 0.3}%)`}>
        <ellipse cx="100" cy="42" rx="21" ry="27" />
        <path d="M78 40q-2-32 22-32t22 32q-6-14-22-14T78 40Z" fill={`hsl(${20 + (look[26] ?? 0)} 35% ${14 + (look[26] ?? 0) * 0.6}%)`} />
        <rect x="91" y="64" width="18" height="18" />
        <path d={female ? 'M66 92q34-18 68 0l-8 48 6 56H68l6-56Z' : 'M56 92q44-18 88 0l-10 104H66Z'} fill="#dfe5ea" />
        <path d={female ? 'M66 92l-14 92h12l14-62ZM134 92l14 92h-12l-14-62Z' : 'M56 92 44 186h13l13-62ZM144 92l12 94h-13l-13-62Z'} />
        <path d="M67 196h66l-6 150h-21l-6-112-6 112H73Z" fill="#33445c" />
        <path d="M69 346h27v14H62ZM104 346h27l7 14h-34Z" fill="#e8e8e8" />
      </svg>
      <p className="mt-2 text-xs text-white/60">Sagoma: nel gioco qui c'è il personaggio vero</p>
    </div>
  );
}
