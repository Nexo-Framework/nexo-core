import { Wallet } from 'lucide-react';
import { useEffect, useRef } from 'react';
import type { HudValues } from '../../lib/types';
import { hudStore } from '../../store/hud';
import { levelOf } from '../../lib/level';
import { useUi } from '../../store/ui';
import { RiveIcon, type IconHandle, type IconName } from './RiveIcon';
import { locale, tr } from '../../lib/i18n';
import { useDials } from '../../lib/dials';
import { useHudLayout } from '../../store/hudLayout';
import { DriftSpeedo } from './DriftSpeedo';
import { Spot } from './Spot';
import { ModeIcon } from '../modes/ModeIcon';

const RPM_ARC = 220; // lunghezza (px) dell'arco SVG dei giri

/** Riavvia un'animazione CSS "one-shot" su un elemento (hit, bump) senza React. */
function pulse(el: HTMLElement | null, cls: string) {
  if (!el) return;
  el.classList.remove(cls);
  void el.offsetWidth; // forza il reflow per far ripartire l'animazione
  el.classList.add(cls);
}

/**
 * HUD + tachimetro, uguale in ogni modalità (classe hud-nexo: non segue i temi). Nel Drift e in iPower il tachimetro è DriftSpeedo, o uno di quelli di ench_drift.
 * React disegna la struttura UNA volta; ogni update (fino a ~30/s) scrive direttamente nel DOM via ref,
 * solo per i valori cambiati. Micro-animazioni (danno, soldi, salute critica) = classi CSS one-shot.
 * Nessun backdrop-filter: e' sempre a schermo, quindi teniamo il costo GPU al minimo.
 */
export function Hud() {
  const cash = useUi((s) => s.stats.cash);
  const mode = useUi((s) => s.stats.mode);
  const food = useUi((s) => s.stats.food);
  const water = useUi((s) => s.stats.water);
  // Fame e sete non esistono nelle partite PvP: li' le icone spariscono.
  const life = useUi((s) => ['lobby', 'drift', 'rpfull', 'rpsemi'].includes(s.stats.mode));
  const drift = useUi((s) => s.stats.mode === 'drift' || s.stats.mode === 'ipower');
  const edit = useHudLayout((s) => s.edit);
  const round = useDials((s) => s.style === 'nexo'); // gli altri tachimetri li disegna ench_drift
  const r = {
    speed: useRef<HTMLSpanElement>(null),
    gear: useRef<HTMLSpanElement>(null),
    rpmArc: useRef<SVGPathElement>(null),
    health: useRef<IconHandle>(null),
    healthVal: useRef<HTMLSpanElement>(null),
    armor: useRef<IconHandle>(null),
    armorVal: useRef<HTMLSpanElement>(null),
    vehicle: useRef<HTMLDivElement>(null),
    ammo: useRef<HTMLDivElement>(null),
    clip: useRef<HTMLSpanElement>(null),
    reserve: useRef<HTMLSpanElement>(null),
  };
  const cashRef = useRef<HTMLDivElement>(null);
  const firstCash = useRef(true);

  useEffect(() => {
    const apply = (s: HudValues, prev?: HudValues) => {
      if (!prev || s.speed !== prev.speed) r.speed.current!.textContent = String(s.speed).padStart(3, '0');
      if (!prev || s.gear !== prev.gear) r.gear.current!.textContent = s.gear === 0 ? 'R' : s.gear < 0 ? 'N' : String(s.gear);
      if (!prev || s.manual !== prev.manual) r.gear.current!.style.color = s.manual ? '#22d3ee' : '';
      if (!prev || s.rpm !== prev.rpm) {
        r.rpmArc.current!.style.strokeDashoffset = String(RPM_ARC * (1 - s.rpm / 100));
        r.rpmArc.current!.style.stroke = s.rpm > 85 ? 'url(#rpm-red)' : 'url(#rpm)';
      }
      if (!prev || s.health !== prev.health) {
        r.health.current!.level(s.health);
        r.healthVal.current!.textContent = String(s.health);
        if (prev && s.health < prev.health) r.health.current!.hit();
        else if (prev && s.health > prev.health + 4) r.health.current!.gain();
      }
      if (!prev || s.armor !== prev.armor) {
        // Senza giubbotto lo scudo resta vuoto e fermo, non in allarme.
        r.armor.current!.level(s.armor > 0 ? s.armor : 0);
        r.armorVal.current!.textContent = String(s.armor);
        r.armorVal.current!.parentElement!.style.opacity = s.armor > 0 ? '1' : '0.4';
        if (prev && s.armor < prev.armor) r.armor.current!.hit();
        else if (prev && s.armor > prev.armor) r.armor.current!.gain();
      }
      if (!prev || s.clip !== prev.clip) {
        r.ammo.current!.style.display = s.clip < 0 ? 'none' : '';
        r.clip.current!.textContent = String(s.clip);
        r.clip.current!.style.color = s.clip <= 3 ? '#fda4af' : '';
      }
      if (!prev || s.reserve !== prev.reserve) r.reserve.current!.textContent = String(s.reserve);
      if (!prev || s.inVehicle !== prev.inVehicle) r.vehicle.current!.style.display = s.inVehicle ? '' : 'none';
    };
    apply(hudStore.getState());
    return hudStore.subscribe(apply);
  }, []);

  // Micro-animazione quando cambiano i soldi (non al primo render).
  useEffect(() => {
    if (firstCash.current) {
      firstCash.current = false;
      return;
    }
    pulse(cashRef.current, 'hud-bump');
  }, [cash]);

  return (
    <>
    {drift && (round || !edit) && <DriftSpeedo key={String(edit)} demo={edit} />}
    <div className="hud-nexo pointer-events-none fixed inset-0 font-sans text-slate-100">
      {/* Stato giocatore */}
      <div className="absolute bottom-6 left-7 flex flex-col gap-2">
        <div className="flex items-end gap-1.5">
          <Vital name="cuore" size={72} icon={r.health} val={r.healthVal} />
          <Vital name="scudo" size={60} icon={r.armor} val={r.armorVal} />
          {life && <Need name="cibo" value={food} />}
          {life && <Need name="acqua" value={water} />}
        </div>
        <Spot id="livello" className="w-fit"><LevelBar /></Spot>
        <div className="mt-1 flex items-center gap-2">
        <Spot id="modalita"><ModeIcon key={mode} mode={mode} size={40} className="mode-icon-hud block" /></Spot>
        <Spot id="soldi" className="relative w-fit">
        <div ref={cashRef} className="glass-lite flex w-fit items-center gap-2 rounded-xl py-1.5 pl-2 pr-3">
          <span className="flex h-6 w-6 items-center justify-center rounded-lg bg-amber-400/15 text-amber-300">
            <Wallet size={13} strokeWidth={2.5} />
          </span>
          <span className="font-mono text-sm font-semibold tabular-nums tracking-tight">
            <span className="text-slate-500">$</span> {cash.toLocaleString(locale())}
          </span>
        </div>
        <XpGain />
        </Spot>
        </div>
      </div>

      {/* Munizioni */}
      <Spot id="munizioni" className="absolute bottom-7 right-8" w={128} h={48}>
      <div ref={r.ammo} className="glass-lite flex items-baseline gap-2 rounded-2xl px-4 py-2 font-mono tabular-nums">
        <span ref={r.clip} className="text-3xl font-bold leading-none">0</span>
        <span ref={r.reserve} className="text-sm text-slate-400">0</span>
      </div>
      </Spot>

      {/* Tachimetro */}
      <div className={drift ? 'hidden' : ''}>
      <Spot id="tachimetro" className="absolute bottom-7 right-8" w={188} h={124}>
      <div ref={r.vehicle} className="glass-lite relative h-[124px] w-[188px] rounded-2xl">
        <svg viewBox="0 0 188 124" className="absolute inset-0">
          <defs>
            <linearGradient id="rpm" x1="0" x2="1">
              <stop offset="0" stopColor="#34d399" />
              <stop offset="0.7" stopColor="#fbbf24" />
              <stop offset="1" stopColor="#fb7185" />
            </linearGradient>
            <linearGradient id="rpm-red" x1="0" x2="1">
              <stop offset="0" stopColor="#fb7185" />
              <stop offset="1" stopColor="#ef4444" />
            </linearGradient>
          </defs>
          {/* arco: semicerchio r=70 (lunghezza ~220) */}
          <path d="M 24 104 A 70 70 0 0 1 164 104" fill="none" stroke="rgba(255,255,255,0.08)" strokeWidth="6" strokeLinecap="round" />
          <path
            ref={r.rpmArc}
            d="M 24 104 A 70 70 0 0 1 164 104"
            fill="none"
            stroke="url(#rpm)"
            strokeWidth="6"
            strokeLinecap="round"
            strokeDasharray={RPM_ARC}
            strokeDashoffset={RPM_ARC}
            style={{ transition: 'stroke-dashoffset 60ms linear' }}
          />
        </svg>
        <div className="absolute inset-x-0 top-[42px] flex flex-col items-center">
          <span ref={r.speed} className="font-mono text-[34px] font-bold leading-none tabular-nums tracking-tighter">000</span>
          <span className="mt-1 text-[10px] font-medium uppercase tracking-[0.2em] text-slate-400">{tr('km/h')}</span>
        </div>
        <div className="absolute bottom-2.5 right-3 flex h-7 w-7 items-center justify-center rounded-lg border border-white/10 bg-white/5">
          <span ref={r.gear} className="font-mono text-sm font-bold text-amber-300">1</span>
        </div>
      </div>
      </Spot>
      </div>
    </div>
    </>
  );
}

function Vital({ name, size, icon, val }: { name: IconName; size: number; icon: React.Ref<IconHandle>; val: React.Ref<HTMLSpanElement> }) {
  return (
    <Spot id={name} className="flex flex-col items-center">
      <RiveIcon name={name} size={size} ref={icon} />
      <span ref={val} className="-mt-0.5 text-sm font-bold tabular-nums [text-shadow:0_1px_4px_#000]">100</span>
    </Spot>
  );
}

/** Fame e sete cambiano di rado: qui basta React. */
function Need({ name, value }: { name: IconName; value: number }) {
  const icon = useRef<IconHandle>(null);
  const val = useRef<HTMLSpanElement>(null);
  const prev = useRef<number | null>(null);
  useEffect(() => {
    icon.current!.level(value);
    val.current!.textContent = String(value);
    if (prev.current !== null && value > prev.current) icon.current!.gain();
    prev.current = value;
  }, [value]);
  return <Vital name={name} size={54} icon={icon} val={val} />;
}

function LevelBar() {
  const xp = useUi((s) => s.stats.xp);
  const { level, into, need } = levelOf(xp);
  return (
    <div className="relative flex w-60 items-center gap-2 text-xs font-semibold [text-shadow:0_1px_4px_#000]">
      <span className="whitespace-nowrap">{tr('Liv. {0}', level)}</span>
      <div className="h-1.5 flex-1 overflow-hidden rounded-full bg-black/60">
        <div className="hud-bar h-full w-full rounded-full bg-violet-400" style={{ transform: `scaleX(${into / need})` }} />
      </div>
    </div>
  );
}

/** Accanto ai soldi e non accanto al livello: li' c'e' la minimappa (nexo_minimappa). */
function XpGain() {
  const gain = useUi((s) => s.xpGain);
  if (!gain) return null;
  return <span key={gain.key} className="slide-in absolute left-full top-1.5 ml-3 whitespace-nowrap text-sm font-semibold text-violet-300 [text-shadow:0_1px_4px_#000]">{tr('+{0} xp', gain.amount)} <span className="font-medium text-white/80">{gain.why}</span></span>;
}
