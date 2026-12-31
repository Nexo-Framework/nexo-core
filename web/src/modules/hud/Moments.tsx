import { useLayoutEffect, useRef } from 'react';
import { fmt, levelOf } from '../../lib/level';
import type { Announce, AnnounceKind, Welcome } from '../../lib/types';
import { momentDone, useUi } from '../../store/ui';
import { tr } from '../../lib/i18n';
import { Spot } from './Spot';
import { ModeIcon } from '../modes/ModeIcon';
import { EASE, Sequence, bounceFrames, random } from '../../lib/motion';

/** Momenti animati: ingresso nelle modalità, vittoria, sconfitta, record, livello e scheda di benvenuto. */
export default function Moments() {
  const moment = useUi((s) => s.moments[0]);
  const welcome = useUi((s) => s.welcome);
  const mode = useUi((s) => s.stats.mode);
  return (
    <div className="pointer-events-none fixed inset-0 overflow-hidden font-sans text-white">
      <Spot id="benvenuto" className="absolute left-0 top-[14%]" w={340} h={330}>{welcome && mode === 'lobby' && <WelcomeCard key={welcome.name + welcome.xp} w={welcome} />}</Spot>
      <Spot id="titoli" className="absolute inset-x-0 top-[24%] h-44">{moment ? <Big key={moment.key} m={moment} /> : null}</Spot>
    </div>
  );
}

const LOOK: Record<Exclude<AnnounceKind, 'info'>, { band: string; back: string; ink: string }> = {
  enter: { band: 'var(--accent-primary)', back: 'var(--bg-panel-solid)', ink: '#ffffff' },
  win: { band: '#fbbf24', back: '#3b1d02', ink: '#fff3d1' },
  lose: { band: '#64748b', back: '#0f172a', ink: '#cbd5e1' },
  record: { band: '#22d3ee', back: '#042430', ink: '#ffffff' },
  level: { band: '#a78bfa', back: '#1c1042', ink: '#ffffff' },
};
const BITS = 26;

function Big({ m }: { m: Announce }) {
  const root = useRef<HTMLDivElement>(null);
  const kind = m.kind as Exclude<AnnounceKind, 'info'>;
  const look = LOOK[kind];
  const mode = useUi.getState().stats.mode; // l'icona della modalità in cui si entra
  const party = kind === 'win' || kind === 'level' || kind === 'record';

  useLayoutEffect(() => {
    const hold = Math.max(0.8, Math.min(m.ms, 6000) / 1000 - 1.6);
    const seq = new Sequence(root.current!);
    const skew = 'skewX(-12deg)'; // la stessa inclinazione della classe della banda
    // Due bande oblique attraversano lo schermo, il titolo resta sulla seconda.
    seq.play('.band', [{ transform: `translateX(-115%) ${skew}` }, { transform: `translateX(0) ${skew}` }], { duration: 0.45, ease: EASE.strongOut })
      .play('.back', [{ transform: 'translateX(115%)' }, { transform: 'translateX(0)' }], { at: 0.06, duration: 0.45, ease: EASE.strongOut });
    if (kind === 'lose') seq.play('.ch', () => { const turn = random(-14, 14); return bounceFrames((left) => ({ transform: `translateY(${-60 * left}%) rotate(${turn * left}deg)`, opacity: 1 - left })); }, { at: 0.25, duration: 0.7, stagger: 0.03 });
    else if (party) seq.play('.ch', [{ transform: 'scale(3.2)', opacity: 0 }, { transform: 'scale(1)', opacity: 1 }], { at: 0.25, duration: 0.32, ease: EASE.back, stagger: 0.035 });
    else seq.play('.ch', [{ transform: 'translateY(110%)' }, { transform: 'translateY(0)' }], { at: 0.25, duration: 0.5, ease: EASE.strongOut, stagger: 0.022 });
    seq.play('.sub', [{ transform: 'translateX(50px)', opacity: 0 }, { transform: 'translateX(0)', opacity: 1 }], { at: 0.6, duration: 0.4, ease: EASE.out });
    if (party) {
      seq.play('.back', [{ transform: 'scale(1)' }, { transform: 'scale(1.04)' }, { transform: 'scale(1)' }], { at: 0.55, duration: 0.18 }, false)
        .play('.bit', () => {
          const x = random(-640, 640), y = random(-330, 260), rest = ` rotate(${random(-540, 540)}deg) scale(${random(0.5, 1.5)})`;
          return [
            { transform: 'translate(0, 0) rotate(0deg) scale(1)', opacity: 1, easing: EASE.out },
            { transform: `translate(${x}px, ${y}px)${rest}`, opacity: 1, offset: 0.55, easing: EASE.in },
            { transform: `translate(${x}px, ${y + 260}px)${rest}`, opacity: 0 },
          ];
        }, { at: 0.5, duration: 2.1, stagger: 0.01 });
    }
    const exit = seq.end + (party ? Math.max(0, hold - 1.6) : hold);
    seq.play('.back', [{ transform: 'translateX(0)' }, { transform: 'translateX(-115%)' }], { at: exit, duration: 0.4, ease: EASE.strongIn }, false)
      .play('.band', [{ transform: `translateX(0) ${skew}` }, { transform: `translateX(115%) ${skew}` }], { at: exit + 0.05, duration: 0.4, ease: EASE.strongIn }, false)
      .done(() => momentDone(m.key));
    return () => seq.stop();
  }, [m, kind, party]);

  return (
    <div ref={root} className="relative h-full">
      <div className="band absolute -inset-x-24 top-0 h-full -skew-x-12" style={{ background: look.band }} />
      <div className="back absolute -inset-x-24 top-2.5 flex h-[calc(100%-20px)] flex-col items-center justify-center" style={{ background: look.back, color: look.ink }}>
        {kind === 'enter' && <ModeIcon mode={mode} size={190} live className="sub !absolute left-[calc(50%-46vw)] top-1/2 -mt-[95px]" />}
        <div className="flex overflow-hidden whitespace-pre ui-title pb-1 text-7xl font-extrabold leading-none tracking-tight" aria-label={m.title}>
          {[...m.title].map((c, i) => <span key={i} className="ch inline-block" aria-hidden="true">{c}</span>)}
        </div>
        <div className="sub mt-3 text-xl font-medium">{m.sub}</div>
      </div>
      {party && Array.from({ length: BITS }, (_, i) => (
        <i key={i} className="bit absolute left-1/2 top-1/2 h-3.5 w-2.5" style={{ background: i % 3 ? look.band : '#ffffff', borderRadius: i % 4 ? 2 : 99 }} />
      ))}
    </div>
  );
}

/** Statistiche del personaggio quando entra nella lobby. */
function WelcomeCard({ w }: { w: Welcome }) {
  const root = useRef<HTMLDivElement>(null);
  const { level, into, need } = levelOf(w.xp);
  const rows: [string, number, string?][] = [[tr('Eliminazioni'), w.kills], [tr('Morti'), w.deaths], [tr('Vittorie'), w.wins], [tr('Record drift'), w.drift]];

  useLayoutEffect(() => {
    const seq = new Sequence(root.current!);
    const nums = [...root.current!.querySelectorAll<HTMLElement>('.num')];
    seq.play('.card', [{ transform: 'translateX(-120%)' }, { transform: 'translateX(0)' }], { at: 0.4, duration: 0.7, ease: EASE.strongOut })
      .play('.row', [{ transform: 'translateX(-24px)', opacity: 0 }, { transform: 'translateX(0)', opacity: 1 }], { at: 0.8, duration: 0.35, ease: EASE.soft, stagger: 0.07 })
      .play('.xp', [{ transform: 'scaleX(0)' }, { transform: `scaleX(${into / need})` }], { at: 0.9, duration: 1, ease: EASE.out })
      .count(0.8, 1.1, (part) => nums.forEach((el) => { el.textContent = fmt(Math.round(Number(el.dataset.v) * part)); }));
    seq.play('.card', [{ transform: 'translateX(0)' }, { transform: 'translateX(-120%)' }], { at: seq.end + 8, duration: 0.5, ease: EASE.strongIn }, false)
      .done(() => useUi.setState({ welcome: null }));
    return () => seq.stop();
  }, [w, into, need]);

  return (
    <div ref={root}>
      <div className="card w-[340px] rounded-r-2xl border border-l-0 border-line bg-[#090e1c] py-6 pl-7 pr-6 shadow-2xl" style={{ borderRight: '4px solid var(--accent-primary)' }}>
        <div className="row text-2xl font-bold tracking-tight">{w.name}</div>
        <div className="row mt-0.5 text-sm ui-text-secondary">{tr('{0}º su {1} nella classifica', w.rank, fmt(w.of))}</div>
        <div className="row mt-4 flex items-end justify-between"><span className="text-4xl font-extrabold">{tr('Livello {0}', level)}</span><span className="text-xs tabular-nums ui-text-secondary">{fmt(into)} / {fmt(need)}</span></div>
        <div className="row mt-2 h-2 overflow-hidden rounded-full bg-white/15"><div className="xp h-full origin-left rounded-full bg-accent-400" /></div>
        <dl className="mt-5 grid grid-cols-2 gap-x-6 gap-y-3">
          {rows.map(([k, v]) => <div key={k} className="row"><dt className="text-xs ui-text-secondary">{k}</dt><dd className="num text-2xl font-bold tabular-nums" data-v={v}>0</dd></div>)}
        </dl>
      </div>
    </div>
  );
}
