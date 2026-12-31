import { Crosshair, Flag, Skull } from 'lucide-react';
import { useEffect, useRef } from 'react';
import type { DuelPanel, GungamePanel, RaceView, TurfPanel } from '../../lib/types';
import { tr } from '../../lib/i18n';
import { TEAM } from '../../lib/teams';

/** Gungame: livello, arma in mano e prossima arma. */
export function GungameLevel({ p }: { p: GungamePanel }) {
  return (
    <div className="mt-2">
      <div className="flex items-baseline gap-1.5">
        <span className="ui-label text-[10px]">{tr('Livello')}</span>
        <span className="ui-num text-3xl font-bold leading-none">{p.level}</span>
        <span className="ui-num ui-text-muted text-sm font-semibold">/{p.max}</span>
      </div>
      <div className="mt-2 flex items-center gap-1.5 text-sm"><Crosshair size={13} className="ui-text-accent shrink-0" /><span className="ui-title truncate font-bold">{p.weapon}</span></div>
      <div className="mt-1 flex items-center justify-between gap-2 text-xs">
        <span className="ui-text-secondary">{p.next ? tr('Prossima') : tr('Ultima arma')}</span>
        <span className="ui-text-accent truncate font-semibold">{p.next}</span>
      </div>
      <div className="ui-bar mt-2 h-1.5"><div className="ui-bar-fill ui-bar-fill--accent" style={{ transform: `scaleX(${p.level / p.max})`, transformOrigin: 'left' }} /></div>
    </div>
  );
}

/** Duello: punteggio, round e avversario. */
export function DuelScore({ p }: { p: DuelPanel }) {
  return (
    <div className="mt-2">
      <div className="flex items-end justify-between">
        <span className="ui-num flex items-baseline gap-2 text-4xl font-bold leading-none">{p.mine}<span className="ui-text-muted text-xl">-</span><span className="ui-text-secondary">{p.theirs}</span></span>
        <span className="ui-chip text-xs">{tr('Round {0}', p.round)}</span>
      </div>
      <div className="mt-2.5 flex items-center justify-between gap-3 text-xs"><span className="ui-text-secondary">{tr('Avversario')}</span><span className="ui-title truncate font-semibold">{p.enemy}</span></div>
      <div className="mt-1 text-xs ui-text-secondary">{tr('Si vince a {0}', p.to)}</div>
    </div>
  );
}


/** Gang War: a che punto e' la conquista della zona piu' vicina e quanti NPC restano. */
export function TurfStatus({ p }: { p: TurfPanel }) {
  const left = p.total - p.killed;
  const what = !p.inside ? tr('A {0} metri', p.meters) : p.state === 'gang' ? tr('Elimina i {0}', p.gang) : p.state === 'contest' ? tr('Contesa') : p.state === 'take' ? tr('Resta qui: {0} s', p.left) : p.state === 'steal' ? tr('La prendono: {0} s', p.left) : p.state === 'held' ? tr('Conquistata') : p.state === 'home' ? tr('Casa tua') : tr('Libera');
  const color = TEAM[p.taker >= 0 ? p.taker : p.owner] ?? 'var(--accent-primary)';
  const bar = p.state === 'held' || p.state === 'home' ? 100 : p.progress;
  return (
    <div className="mt-2.5">
      <div className="flex items-center justify-between gap-x-2 gap-y-0.5 flex-wrap">
        <span className="ui-title flex items-center gap-1.5 text-sm font-bold"><Flag size={14} className="shrink-0" style={{ color }} /><span className="truncate">{p.zone}</span></span>
        <span className="ui-text-secondary shrink-0 text-xs font-semibold">{what}</span>
      </div>
      {p.total > 0 && p.state === 'gang' && (
        <>
          <div className="mt-2 flex gap-1" aria-hidden>
            {Array.from({ length: p.total }, (_, i) => <i key={i} className="h-1.5 flex-1 rounded-sm" style={{ background: i < p.killed ? '#ffb020' : 'rgba(255,255,255,.18)' }} />)}
          </div>
          <div className="mt-1.5 flex items-baseline justify-between text-xs">
            <span className="flex items-center gap-1"><Skull size={12} className="shrink-0" style={{ color: '#ffb020' }} />{tr('Uccisi')} <b className="ui-num text-sm">{p.killed}</b>{p.mine > 0 && <span className="ui-text-muted">({tr('{0} tuoi', p.mine)})</span>}</span>
            <span>{tr('Rimasti')} <b className="ui-num text-sm">{left}</b></span>
          </div>
        </>
      )}
      <div className="mt-2 flex items-center gap-2">
        <div className="ui-bar h-1.5 flex-1"><div className="ui-bar-fill" style={{ background: color, transform: `scaleX(${bar / 100})`, transformOrigin: 'left', transition: 'transform 900ms linear' }} /></div>
        <span className="ui-num w-9 text-right text-xs font-semibold">{bar}%</span>
      </div>
    </div>
  );
}

const clock = (ms: number) => `${Math.floor(ms / 60000)}:${String(Math.floor(ms / 1000) % 60).padStart(2, '0')}.${String(Math.floor(ms / 10) % 100).padStart(2, '0')}`;

/** Gara a checkpoint: posizione, giro, tempi e classifica. Il tempo scorre qui tra un invio e l'altro. */
export function RacePanel({ race, me }: { race: RaceView; me: number }) {
  const time = useRef<HTMLSpanElement>(null);
  useEffect(() => {
    const from = performance.now();
    let frame = 0;
    const tick = () => {
      if (time.current) time.current.textContent = clock(race.lapMs + (race.phase === 'run' ? performance.now() - from : 0));
      if (race.phase === 'run') frame = requestAnimationFrame(tick);
    };
    tick();
    return () => cancelAnimationFrame(frame);
  }, [race]);
  const note = race.phase === 'choose' ? tr('Scegli la pista: F6') : race.phase === 'open' ? tr('Si parte tra {0} s', race.wait) : race.phase === 'grid' ? tr('In griglia') : race.phase === 'done' ? tr('Arrivato') : tr('Checkpoint {0} di {1}', race.checkpoint + 1, race.checkpoints);

  return (
    <div className="ui-panel ui-panel--lite relative w-[264px] px-3.5 py-3">
      <div className="flex items-center justify-between gap-3">
        <span className="ui-title flex items-center gap-1.5 text-sm font-bold"><Flag size={14} className="ui-text-accent" /> {tr('Gara')}</span>
        <span className="ui-text-secondary text-xs">{note}</span>
      </div>
      {race.track && race.phase !== 'choose' && <div className="ui-text-secondary mt-0.5 text-[11px] font-semibold uppercase tracking-wide">{tr(race.track)}</div>}
      <div className="mt-2 flex items-end justify-between">
        <span className="ui-num text-4xl font-bold leading-none">{race.position}°<span className="ui-text-muted text-lg">/{race.racers}</span></span>
        <span className="text-right">
          <span ref={time} className="ui-num ui-text-accent block text-2xl font-bold leading-none">0:00.00</span>
          <span className="ui-text-secondary mt-1 block text-xs">{tr('Giro {0} di {1}', race.lap, race.laps)}</span>
        </span>
      </div>
      {race.bestMs > 0 && <div className="mt-2 flex justify-between text-xs"><span className="ui-text-secondary">{tr('Miglior giro')}</span><span className="ui-num font-semibold">{clock(race.bestMs)}</span></div>}
      {race.rows.length > 1 && (
        <div className="mt-2 flex flex-col gap-0.5">
          {race.rows.map((r, i) => (
            <div key={r.id} className={`ui-row flex items-center gap-2 px-1.5 py-0.5 text-xs ${r.id === me ? 'is-selected font-semibold' : ''}`}>
              <span className="ui-text-muted w-3">{i + 1}</span>
              <span className="min-w-0 flex-1 truncate">{r.name}</span>
              <span className="ui-num">{r.value}</span>
            </div>
          ))}
        </div>
      )}
    </div>
  );
}
