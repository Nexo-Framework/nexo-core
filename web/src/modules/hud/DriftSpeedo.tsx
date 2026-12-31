import { useEffect, useLayoutEffect, useRef, useState } from 'react';
import { dialRect, useDials } from '../../lib/dials';
import { locale, tr } from '../../lib/i18n';
import type { DriftCar, HudValues } from '../../lib/types';
import { driftCarStore, hudStore } from '../../store/hud';
import { useUi } from '../../store/ui';
import { Spot } from './Spot';
import './drift.css';

const RADIUS = 119;
const CIRCLE = 2 * Math.PI * RADIUS;
const RPM_LEN = CIRCLE * (240 / 360);
const RED_LEN = RPM_LEN * 0.15; // zona rossa: ultimo 15% del contagiri
const ANGLE_LEN = CIRCLE * (120 / 360);
/** Freddo azzurro, giusto verde, caldo giallo, troppo caldo rosso. */
const tyreColor = (t: number) => (t < 50 ? '#38bdf8' : t < 90 ? '#10b981' : t < 110 ? '#f59e0b' : '#ef4444');
const TYRES = [0, 1, 2, 3];
const LEDS = [55, 62, 69, 76, 83];

/** Verde = traverso pulito, giallo e rosso = troppo largo. */
const angleColor = (a: number) => (a < 12 ? '#64748b' : a > 75 ? '#ef4444' : a > 55 ? '#f59e0b' : '#34d399');

/** Tachimetro del Drift di ENCH 2: giri, zona rossa, marcia, freno a mano, angolo e punti della serie. */
const DEMO: HudValues = { health: 100, armor: 0, clip: -1, reserve: 0, inVehicle: true, speed: 96, rpm: 68, gear: 3, angle: 38, handbrake: true };
const DEMO_CAR: DriftCar = { nos: 67, boost: false, turbo: true, tyres: [62, 66, 98, 112] };

/** demo = valori finti mentre lo si sposta da F7. */
export function DriftSpeedo({ demo = false }: { demo?: boolean }) {
  const live = useUi((s) => s.drift);
  const drift = demo ? { score: 4820, mult: 3 } : live;
  const place = useDials((s) => s.places.nexo);
  const [size, setSize] = useState<[number, number]>([402, 380]); // misura a grandezza 100
  const [, redraw] = useState(0);
  const root = useRef<HTMLDivElement>(null);
  const rpm = useRef<SVGCircleElement>(null);
  const red = useRef<SVGCircleElement>(null);
  const arc = useRef<SVGCircleElement>(null);
  const leds = useRef<HTMLDivElement>(null);
  const speed = useRef<HTMLSpanElement>(null);
  const gear = useRef<HTMLSpanElement>(null);
  const hand = useRef<HTMLSpanElement>(null);
  const angle = useRef<HTMLElement>(null);
  const turbo = useRef<HTMLSpanElement>(null);
  const nos = useRef<HTMLDivElement>(null);
  const nosText = useRef<HTMLSpanElement>(null);
  const tyres = useRef<HTMLDivElement>(null);

  useLayoutEffect(() => {
    const el = root.current!;
    if (el.offsetWidth !== size[0] || el.offsetHeight !== size[1]) setSize([el.offsetWidth, el.offsetHeight]);
  });
  // Posto scelto in passato da F1; senza, in basso a destra. Quello di F7 si aggiunge.
  const seat = place && dialRect(place, size);
  useEffect(() => {
    const onResize = () => redraw((n) => n + 1);
    window.addEventListener('resize', onResize);
    return () => window.removeEventListener('resize', onResize);
  }, []);

  useEffect(() => {
    const apply = (s: HudValues) => {
      const el = root.current!;
      el.classList.toggle('is-visible', s.inVehicle);
      if (!s.inVehicle) return;
      const hot = s.rpm >= 90;
      el.classList.toggle('is-redline', hot);
      el.classList.toggle('is-drifting', s.angle >= 12);
      speed.current!.textContent = String(s.speed).padStart(3, '0');
      rpm.current!.style.strokeDashoffset = String(RPM_LEN * (1 - s.rpm / 100));
      red.current!.style.strokeDashoffset = String(RED_LEN * (1 - Math.max(0, (s.rpm - 85) / 15)));
      [...leds.current!.children].forEach((led, i) => led.classList.toggle('is-on', s.rpm >= LEDS[i]));
      const text = s.speed < 3 && s.rpm < 25 ? 'N' : s.gear <= 0 ? 'R' : String(s.gear);
      gear.current!.textContent = text;
      gear.current!.classList.toggle('is-reverse', text === 'R');
      gear.current!.classList.toggle('is-redline', hot);
      hand.current!.classList.toggle('is-on', s.handbrake);
      arc.current!.style.strokeDashoffset = String(ANGLE_LEN * (1 - Math.min(1, s.angle / 90)));
      arc.current!.style.stroke = angleColor(s.angle);
      angle.current!.textContent = `${s.angle}°`;
    };
    if (demo) return apply(DEMO);
    apply(hudStore.getState());
    return hudStore.subscribe(apply);
  }, [demo]);

  useEffect(() => {
    const apply = (s: DriftCar) => {
      root.current!.classList.toggle('is-boosting', s.boost);
      turbo.current!.classList.toggle('is-on', s.turbo);
      nos.current!.style.transform = `scaleX(${Math.min(1, Math.max(0, s.nos / 100))})`;
      nosText.current!.textContent = `${s.nos}%`;
      [...tyres.current!.children].forEach((el, i) => {
        const bar = el.firstElementChild as HTMLElement, color = tyreColor(s.tyres[i]);
        bar.style.background = color;
        bar.style.boxShadow = `0 0 8px ${color}`;
        el.lastElementChild!.textContent = `${s.tyres[i]}°`;
      });
    };
    if (demo) return apply(DEMO_CAR);
    apply(driftCarStore.getState());
    return driftCarStore.subscribe(apply);
  }, [demo]);

  const circle = { cx: 150, cy: 150, r: RADIUS };
  return (
    <Spot id="quadrante" className="pointer-events-none fixed" style={seat ? { ...seat } : { right: 28, bottom: 24 }}>
    <div ref={root} className="drift-speedo" style={seat ? { transform: `scale(${place[2] / 100})` } : undefined}>
      <div className={`drift-banner ${drift ? '' : 'is-hidden'}`}>
        <span className="drift-banner__combo">x{drift?.mult ?? 1}</span>
        <span className="drift-banner__points">{tr('{0} punti', (drift?.score ?? 0).toLocaleString(locale()))}</span>
      </div>
      <div className="drift-hud-row">
      <div className="drift-tires" title={tr('Temperatura delle gomme')}>
        <div className="drift-tires__title">{tr('Gomme')}</div>
        <div ref={tyres} className="drift-tires__grid">{TYRES.map((i) => <div key={i} className="drift-tire"><div className="drift-tire__bar" /><span className="drift-tire__temp" /></div>)}</div>
      </div>
      <div className="drift-dial-col">
      <div className="drift-dial">
        <svg viewBox="0 0 300 300" className="drift-dial__svg" aria-hidden="true">
          <defs>
            <linearGradient id="ds-rpm-grad" x1="0%" y1="100%" x2="100%" y2="0%">
              <stop offset="0%" style={{ stopColor: 'var(--ds-secondary)' }} />
              <stop offset="72%" style={{ stopColor: 'var(--ds-primary)' }} />
              <stop offset="100%" stopColor="#ff1e42" />
            </linearGradient>
          </defs>
          <circle cx="150" cy="150" r="136" className="drift-dial__ring" />
          {/* Contagiri: arco di 240° */}
          <circle {...circle} className="drift-arc-track" strokeDasharray={`${RPM_LEN} ${CIRCLE}`} transform="rotate(150 150 150)" />
          <circle {...circle} className="drift-redzone" strokeDasharray={`${RED_LEN} ${CIRCLE}`} transform="rotate(354 150 150)" />
          <circle {...circle} ref={rpm} className="drift-arc-rpm" stroke="url(#ds-rpm-grad)" strokeDasharray={`${RPM_LEN} ${CIRCLE}`} strokeDashoffset={RPM_LEN} transform="rotate(150 150 150)" />
          <circle {...circle} ref={red} className="drift-redzone-active" strokeDasharray={`${RED_LEN} ${CIRCLE}`} strokeDashoffset={RED_LEN} transform="rotate(354 150 150)" />
          {/* Angolo di derapata: arco di 120° nel varco in basso */}
          <circle {...circle} className="drift-arc-angle-track" strokeDasharray={`${ANGLE_LEN} ${CIRCLE}`} transform="rotate(30 150 150)" />
          <circle {...circle} ref={arc} className="drift-arc-angle" strokeDasharray={`${ANGLE_LEN} ${CIRCLE}`} strokeDashoffset={ANGLE_LEN} transform="rotate(30 150 150)" />
          {Array.from({ length: 9 }, (_, i) => (
            <line key={i} x1="150" y1="20" x2="150" y2={i >= 7 ? 33 : 29} className={`drift-tick${i >= 7 ? ' is-red' : ''}`} transform={`rotate(${240 + i * 30} 150 150)`} />
          ))}
        </svg>
        <div className="drift-dial__center">
          <div ref={leds} className="drift-leds">{LEDS.map((n, i) => <span key={n} className={`drift-led${i >= 3 ? ' is-red' : ''}`} />)}</div>
          <span ref={speed} className="drift-speed__value">000</span>
          <span className="drift-speed__unit">{tr('km/h')}</span>
          <div className="drift-badges">
            <span ref={gear} className="drift-gear">1</span>
            <span ref={hand} className="drift-flag drift-flag--hb" title={tr('Freno a mano')}>HB</span>
            <span ref={turbo} className="drift-flag drift-flag--bst" title={tr('Turbo')}>BST</span>
          </div>
        </div>
        <div className="drift-angle-readout">{tr('Angolo')} <strong ref={angle}>0°</strong></div>
      </div>
      <div className="drift-nos">
        <span className="drift-nos__label">NOS</span>
        <div className="drift-nos__bar"><div ref={nos} className="drift-nos__fill" /></div>
        <span ref={nosText} className="drift-nos__val">100%</span>
      </div>
      </div>
      </div>
    </div>
    </Spot>
  );
}
