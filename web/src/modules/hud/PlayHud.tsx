import { Backpack, BatteryCharging, CircleDot, Crosshair, HandCoins, HeartPulse, Swords, Trophy, Vault, type LucideIcon } from 'lucide-react';
import type { ReactNode } from 'react';
import { locale, tr } from '../../lib/i18n';
import { usePlay, type AimView, type DuelMatch } from '../../store/play';
import { useUi } from '../../store/ui';
import { EXERCISE, FORMAT, LEVELS, waitText } from '../play/texts';
import '../play/play.css';
import { useHudLayout } from '../../store/hudLayout';
import Sport from './Sport';
import { Spot } from './Spot';

const money = (n: number) => '$ ' + n.toLocaleString(locale());
const clock = (ms: number) => { const s = Math.ceil(ms / 1000); return `${Math.floor(s / 60)}:${String(s % 60).padStart(2, '0')}`; };

/** Il pannello della modalità in cui sei, sulla sinistra a metà schermo. Le altre modalità non mostrano niente. */
export default function PlayHud() {
  const mode = useUi((s) => s.stats.mode);
  switch (mode) {
    case 'aimlab': return <Aimlab />;
    case 'ipower': return <><Power /><Duel /></>;
    case 'rush': return <Rush />;
    case 'extraction': return <Raid />;
    case 'battleroyale': return <Royale />;
    case 'sport': return <Sport />;
    default: return null;
  }
}

/** Colonna di sinistra, sotto la classifica e le notifiche. */
const Side = ({ children, width = 262 }: { children?: ReactNode; width?: number }) => <Spot id="modo" className="pointer-events-none fixed left-7 top-[34%] font-sans text-main" style={{ width }} w={width} h={120}>{children}</Spot>;
const Center = ({ children, top = 22 }: { children?: ReactNode; top?: number }) => <Spot id="centro" className="pointer-events-none fixed inset-x-0 mx-auto w-fit text-center font-sans text-main" style={{ top: `${top}%` }} w={300} h={90}>{children}</Spot>;
const Head = ({ icon: Icon, children, side }: { icon: LucideIcon; children: ReactNode; side?: ReactNode }) => (
  <div className="flex items-center justify-between gap-2">
    <span className="ui-label ui-text-accent flex items-center gap-1.5 text-[11px] font-semibold"><Icon size={12} /> {children}</span>
    {side !== undefined && <span className="ui-chip text-[11px]">{side}</span>}
  </div>
);
const Row = ({ label, value, tone = '' }: { label: ReactNode; value: ReactNode; tone?: string }) => <div className="flex justify-between gap-3 text-sm"><span className="ui-text-secondary truncate">{label}</span><span className={`ui-num flex-none font-semibold ${tone}`}>{value}</span></div>;
const Bar = ({ value, fill = 'ui-bar-fill--accent' }: { value: number; fill?: string }) => <div className="ui-bar h-2"><div className={`ui-bar-fill hud-fast-dyn ${fill}`} style={{ transform: `scaleX(${Math.min(1, Math.max(0, value))})` }} /></div>;
const Hint = ({ icon: Icon, children }: { icon: LucideIcon; children: ReactNode }) => (
  <Side width={320}><span className="ui-panel ui-panel--lite inline-flex items-center gap-2 px-3 py-2 text-sm font-semibold"><Icon size={14} className="ui-text-accent" /> {children} <span className="ui-chip text-[10px]">F6</span></span></Side>
);
const Count = ({ n }: { n: number }) => <Center><span key={n} className="ui-num text-[120px] font-black leading-none" style={{ textShadow: '0 0 30px var(--accent-primary)' }}>{n}</span></Center>;

// ------------------------------------------------------------------ Aim Lab
function aimStats(s: AimView): [string, string][] {
  const accuracy: [string, string] = [tr('Precisione'), `${s.accuracy}%`];
  if (s.exercise === 'track') return [accuracy];
  return [accuracy, [tr('Colpiti'), s.exercise === 'flick' ? `${s.hits} / ${s.hits + s.lost}` : String(s.hits)], [s.exercise === 'flick' ? tr('Reazione media') : tr('Tempo tra i centri'), s.avgMs > 0 ? `${s.avgMs} ms` : '—']];
}

function Aimlab() {
  const s = usePlay((p) => p.aimlab);
  if (s.phase === 'idle') return <><Hint icon={Crosshair}>{tr('Scegli un esercizio')}</Hint><Center /></>;
  const title = `${EXERCISE[s.exercise]} · ${LEVELS[s.level - 1]}`;
  if (s.phase === 'end') {
    return (
      <Center>
        <div className="ui-panel ui-panel--lite w-[380px] px-6 py-5">
          <span className="ui-label ui-text-accent text-xs font-semibold">{title}</span>
          <div className="ui-num mt-1 text-[64px] font-black leading-none">{s.score}</div>
          <div className="mt-2 flex items-center justify-center gap-1.5 text-sm font-semibold">
            {s.newRecord ? <><Trophy size={15} className="ui-text-accent" /> {tr('Nuovo record!')}</> : <span className="ui-text-secondary">{tr('Il tuo record: {0}', s.record)}</span>}
          </div>
          <div className="mt-3 space-y-1 border-t border-line pt-3">{aimStats(s).map(([l, v]) => <Row key={l} label={l} value={v} />)}</div>
          <div className="mt-4 text-xs"><span className="ui-chip text-[10px]">F6</span> <span className="ui-text-secondary">{tr('per riprovare o cambiare esercizio')}</span></div>
        </div>
      </Center>
    );
  }
  const running = s.phase === 'running', seconds = Math.ceil(s.timeMs / 1000);
  return (
    <>
      <Side>
        <div className="ui-panel ui-panel--lite px-3.5 py-3">
          <Head icon={Crosshair} side={running ? `${seconds} s` : tr('Pronti')}>{title}</Head>
          <div className="ui-num my-2 text-[42px] font-bold leading-none">{s.score}</div>
          <Bar value={running ? s.timeMs / 60000 : 1} />
          <div className="mt-2.5 space-y-0.5">{aimStats(s).map(([l, v]) => <Row key={l} label={l} value={v} />)}<Row label={tr('Record')} value={s.record > 0 ? s.record : '—'} /></div>
        </div>
      </Side>
      {running ? <Center /> : <Count n={Math.min(3, seconds)} />}
    </>
  );
}

// ------------------------------------------------------------------ iPower
function Power() {
  const s = usePlay((p) => p.power);
  const edit = useHudLayout((h) => h.edit);
  // Più in alto dei tachimetri, che a destra arrivano a 404 px dal fondo.
  return (
    <Spot id="energia" className="pointer-events-none fixed bottom-[420px] right-8 w-[188px] font-sans text-main">
    <div className={`ipower-panel ${s.overcharged ? 'is-over' : ''} ${s.empStunned ? 'is-stunned' : ''}`} style={{ opacity: s.active || edit ? 1 : 0 }}>
      <div className="ui-panel ui-panel--lite px-3 py-2">
        <Head icon={BatteryCharging}>{s.empStunned ? tr('Colpito da EMP') : tr('Energia')}</Head>
        <div className="ui-num my-1.5 text-[28px] font-bold leading-none">{Math.round(s.energy)}<span className="ui-text-secondary text-sm">%</span></div>
        <Bar value={s.energy / 100} />
        <div className="mt-2 flex justify-end gap-1">
          <span className={`ipower-chip ipower-chip--over ui-chip text-[9px] ${s.overcharged ? 'is-on' : ''}`}>Overcharge</span>
          <span className={`ipower-chip ui-chip text-[9px] ${s.canEmp ? 'is-on' : ''}`}>EMP [E]</span>
        </div>
      </div>
    </div>
    </Spot>
  );
}

const lapTime = (ms: number) => `${Math.floor(ms / 60000)}:${((ms % 60000) / 1000).toFixed(1).padStart(4, '0')}`;

function goal(m: DuelMatch): string {
  if (m.race) return m.race.done ? tr('Arrivato! Aspetta gli altri') : tr('Giro {0} di {1}', m.race.lap, m.race.laps);
  if (m.format === 'round') return m.step >= m.steps - 1 ? tr('Ultimo tratto: arriva per primo') : tr('Traguardo {0} di {1}', m.step + 1, m.steps);
  if (m.format === 'chase') return m.role === 'fugitive' ? tr('Scappa e resisti') : tr('Prendilo: resta a meno di 12 m');
  return m.alive ? tr('Sperona e resta nel cerchio') : tr('Eliminato: attendi la fine');
}

function Duel() {
  const m = usePlay((p) => p.duel);
  const queue = usePlay((p) => p.queue);
  if (!m) return <><Hint icon={Swords}>{queue.joined ? `${FORMAT[queue.joined]}: ${waitText(queue, queue.joined)}` : tr('Sfide in macchina')}</Hint><Center /></>;
  if (m.race) return <><RingRace m={m} race={m.race} /><DuelBanner m={m} /></>;
  const arena = m.format === 'arena', chase = m.format === 'chase', running = m.phase === 'running';
  const bar = arena ? m.health / 100 : chase ? m.progress : m.steps ? m.step / m.steps : 0;
  const unit = chase ? ' s' : '';
  return (
    <>
      <Side width={290}>
        <div className="ui-panel ui-panel--lite px-3.5 py-3">
          <Head icon={Swords} side={running ? clock(m.timeMs) : tr('Manche {0}', m.round)}>{FORMAT[m.format]}</Head>
          <div className="mb-2 mt-2 text-base font-semibold leading-tight">{goal(m)}</div>
          <Row label={arena ? tr('La tua auto') : chase ? tr('Cattura') : tr('Percorso')} value={arena ? `${Math.round(m.health)}%` : `${m.distance} m`} />
          <div className="mt-1"><Bar value={bar} fill={(arena && m.health < 35) || (m.role === 'fugitive' && m.progress > 0) ? 'ui-bar-fill--danger' : undefined} /></div>
          <div className="mt-2.5 border-t border-line pt-2">
            {arena ? <Row label={tr('Auto in gioco')} value={`${m.aliveCount} / ${m.total}`} /> : <Row label={m.enemy || tr('Avversario')} value={`${tr('Tu')} ${m.myScore}${unit} · ${m.enemyScore}${unit}`} />}
          </div>
        </div>
      </Side>
      <DuelBanner m={m} />
    </>
  );
}

/** Conto alla rovescia, attesa e risultato, uguali per tutte le sfide. */
function DuelBanner({ m }: { m: DuelMatch }) {
  const left = Math.ceil(m.timeMs / 1000);
  if (m.phase === 'running') return <Center />;
  if (m.phase === 'countdown' && left <= 3) return <Count n={Math.max(1, left)} />;
  return <Center top={26}><span className="ui-panel ui-panel--lite px-7 py-4 text-2xl font-bold">{m.phase === 'setup' ? tr('Preparo le auto…') : m.phase === 'countdown' ? tr('Pronti…') : m.result}</span></Center>;
}

/** Gara a RB Ring: posizione, giro, tempo e chi si ha davanti. */
function RingRace({ m, race }: { m: DuelMatch; race: NonNullable<DuelMatch['race']> }) {
  return (
    <Side width={290}>
      <div className="ui-panel ui-panel--lite px-3.5 py-3">
        <Head icon={Trophy} side={m.phase === 'running' ? lapTime(race.timeMs) : undefined}>{FORMAT.ring}</Head>
        <div className="mt-1.5 flex items-end justify-between gap-3">
          <div className="ui-num text-[44px] font-black leading-none">{race.place}°<span className="ui-text-secondary text-base font-semibold"> / {m.total}</span></div>
          <div className="text-right text-base font-semibold leading-tight">{goal(m)}</div>
        </div>
        <div className="mt-2"><Bar value={race.done ? 1 : (race.lap - 1 + (m.steps ? m.step / m.steps : 0)) / race.laps} /></div>
        <div className="mt-2.5 space-y-0.5 border-t border-line pt-2">
          {m.enemy && <Row label={race.place > 1 ? tr('Davanti a te') : tr('Dietro di te')} value={m.enemy} />}
          <Row label={tr('Giro migliore')} value={race.bestMs > 0 ? lapTime(race.bestMs) : '—'} />
        </div>
      </div>
    </Side>
  );
}

// ------------------------------------------------------------------ Rush District
function Rush() {
  const s = usePlay((p) => p.rush);
  if (!s) return <Side />;
  return (
    <Side>
      <div className="ui-panel ui-panel--lite space-y-1.5 px-3.5 py-3">
        <Row label={<span className="flex items-center gap-1.5"><HandCoins size={13} /> {tr('Bottino sporco')}</span>} value={money(s.dirty)} tone={s.dirty > 0 ? 'ui-text-danger' : ''} />
        <Row label={<span className="flex items-center gap-1.5"><Vault size={13} /> {tr('Cassaforte')}</span>} value={s.vault < 0 ? '…' : money(s.vault)} tone="ui-text-health" />
        {s.spot
          ? <div className="mt-2 flex items-center justify-between rounded-md bg-red-500/25 px-2.5 py-2 text-sm font-semibold"><span>{s.spot}</span><span className="ui-num text-xl">{s.seconds} s</span></div>
          : s.goal && <div className="border-t border-line pt-1.5"><Row label={s.goal} value={s.meters >= 1000 ? `${(s.meters / 1000).toLocaleString(locale(), { maximumFractionDigits: 1 })} km` : `${s.meters} m`} /></div>}
      </div>
    </Side>
  );
}

// ------------------------------------------------------------------ Extraction
function Raid() {
  const s = usePlay((p) => p.raid);
  if (!s) return <><Side width={236} /><Spot id="corpo" className="pointer-events-none fixed left-7 top-[52%]" w={236} h={130} /><Center top={16} /></>;
  const limbs: [string, number][] = [[tr('Testa'), s.limbs.head], [tr('Torso'), s.limbs.torso], [tr('Braccia'), s.limbs.arms], [tr('Gambe'), s.limbs.legs]];
  return (
    <>
      <div className="pointer-events-none fixed left-7 top-[34%] w-[236px] font-sans text-main">
        <Spot id="modo"><div className="ui-panel ui-panel--lite px-3.5 py-3">
          <Head icon={Backpack} side={`${s.items} / ${s.max}`}>{tr('Zaino')}</Head>
          <div className="mt-2"><Bar value={s.items / s.max} /></div>
          <div className="mt-2 space-y-0.5"><Row label={tr('Peso')} value={`${s.kg.toLocaleString(locale())} / ${s.maxKg} kg`} /><Row label={tr('In deposito')} value={s.stash} /></div>
        </div></Spot>
        <Spot id="corpo" className="mt-2"><div className="ui-panel ui-panel--lite space-y-1.5 px-3.5 py-3">
          <Head icon={HeartPulse} side={s.limbs.legs < 30 ? tr('Zoppichi') : undefined}>{tr('Condizione fisica')}</Head>
          {limbs.map(([label, v]) => (
            <div key={label} className="flex items-center gap-2">
              <span className="ui-label w-14 flex-none text-[10px]">{label}</span>
              <div className="flex-1"><Bar value={v / 100} fill={v < 30 ? 'ui-bar-fill--danger' : 'ui-bar-fill--health'} /></div>
              <span className="ui-num w-9 flex-none text-right text-[11px] font-semibold">{v}%</span>
            </div>
          ))}
        </div></Spot>
      </div>
      {s.left < 0 ? <Center top={16} /> : (
        <Center top={16}>
          <div className="ui-panel ui-panel--lite w-[300px] px-5 py-3.5">
            <div className="ui-label ui-text-accent text-xs font-semibold">{tr('Estrazione in corso')}</div>
            <div className="ui-num my-1 text-4xl font-bold">{s.left.toFixed(1)}</div>
            <Bar value={1 - s.left / s.total} fill="ui-bar-fill--warn" />
          </div>
        </Center>
      )}
    </>
  );
}

// ------------------------------------------------------------------ Battle Royale
function Royale() {
  const s = usePlay((p) => p.royale);
  if (!s) return <><Side /><Center top={16} /></>;
  return (
    <>
      <Side>
        <div className="ui-panel ui-panel--lite px-3.5 py-3">
          <Head icon={CircleDot} side={clock(s.seconds * 1000)}>{s.closing ? tr('Il cerchio si stringe') : tr('Prossima stretta')}</Head>
          <div className="mt-1.5 flex items-baseline gap-2"><span className="ui-num text-4xl font-bold leading-none">{s.alive}</span><span className="ui-text-secondary text-sm">{tr('ancora in gioco')}</span></div>
        </div>
      </Side>
      {s.outside <= 0 ? <Center top={16} /> : <Center top={16}><span className="ui-panel ui-panel--lite ui-text-danger px-5 py-2.5 text-xl font-bold">{tr('Fuori dal cerchio: {0} m', s.outside)}</span></Center>}
    </>
  );
}
