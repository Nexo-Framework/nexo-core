import { Check, CircleX, Coins, Crosshair, Info, Skull, TriangleAlert, type LucideIcon } from 'lucide-react';
import { useEffect, useState } from 'react';
import type { Match, NoticeKind } from '../../lib/types';
import { useUi } from '../../store/ui';
import { tr } from '../../lib/i18n';
import { DeathCard } from './DeathCard';
import { FACTORY, placeIn, useHudLayout } from '../../store/hudLayout';
import { Spot } from './Spot';
import { DuelScore, GungameLevel, RacePanel, TurfStatus } from './MatchPanels';
import { useNotifyPrefs } from '../../store/notifyPrefs';
import { stackStyle } from '../notify/place';
import '../notify/notify.css';

const NOTICE: Record<NoticeKind, { icon: LucideIcon; title: string }> = {
  info: { icon: Info, title: tr('Avviso') },
  ok: { icon: Check, title: tr('Fatto') },
  warn: { icon: TriangleAlert, title: tr('Attenzione') },
  error: { icon: CircleX, title: tr('Errore') },
  money: { icon: Coins, title: tr('Soldi') },
};

/** Tutto cio' che compare durante la partita: classifica, uccisioni, notifiche, annunci, morte. */
export function Overlay() {
  const { match, race, notices, kills, announce, death, deathCam, stats } = useUi();
  const prefs = useNotifyPrefs();
  // Posizione di partenza: sotto il pannello della partita, così non lo coprono. Altrove: dove le ha messe il giocatore.
  const under = prefs.x === 0 && prefs.y === 0;
  const stack = stackStyle(prefs);
  // Spostate da F7 hanno un posto loro: non scendono e salgono col pannello della partita.
  const free = useHudLayout((s) => s.edit || placeIn(s.layouts, stats.mode, 'avvisi') !== FACTORY);
  const seat = !under ? { ...stack, transform: undefined } : free ? { position: 'fixed' as const, left: 28, top: stats.mode === 'gangwar' ? 290 : 170, width: 340 } : undefined;
  return (
    <div className="pointer-events-none fixed inset-0 font-sans text-main">
      {/* In alto a sinistra: la partita e, sotto, le notifiche. */}
      <div className="absolute left-7 top-7 flex w-[340px] flex-col gap-2.5">
        <Spot id="partita" className="w-fit" w={264} h={120}>{race ? <RacePanel race={race} me={stats.id} /> : match ? <MatchPanel match={match} me={stats.id} /> : null}</Spot>
        <Spot id="avvisi" style={seat} w={340} h={68}>
        <div className="notify-stack !static" style={{ transform: `scale(${prefs.scale})`, transformOrigin: stack.transformOrigin, flexDirection: stack.flexDirection }} data-dir={prefs.direction} role="status">
          {notices.map((n) => {
            const { icon: Icon, title } = NOTICE[n.kind];
            return (
              <div key={n.key} className={`notify-card notify-card--${n.kind} ${n.leaving ? 'is-leaving' : ''}`}>
                <span className={`notify-icon notify-icon--${n.kind}`}><Icon size={20} strokeWidth={2.2} /></span>
                <div className="min-w-0 flex-1">
                  <div className="notify-title">{title}</div>
                  <div className="notify-message">{n.text}</div>
                </div>
                <span className="notify-time" style={{ animationDuration: `${n.ms}ms` }} />
              </div>
            );
          })}
        </div>
        </Spot>
      </div>

      <Spot id="uccisioni" className="absolute right-7 top-7 flex w-80 flex-col items-end gap-1.5" w={320} h={34}>
        {kills.map((k) => {
          const mine = k.killerId === stats.id || k.victimId === stats.id;
          return (
            <div key={k.key} className="slide-in ui-panel ui-panel--lite relative flex max-w-full items-center gap-2 px-2.5 py-1.5 text-xs" style={mine ? { borderColor: 'var(--border-active)' } : undefined}>
              {k.killer && <span className="ui-title truncate font-semibold">{k.killer}</span>}
              <span className="ui-label flex shrink-0 items-center gap-1 text-[10px]"><Crosshair size={12} className="ui-text-accent" /> {k.weapon}{k.head && <span title={tr('Colpo alla testa')} aria-label={tr('Colpo alla testa')} className="ui-text-danger flex"><Skull size={13} /></span>}</span>
              <span className="ui-title ui-text-danger truncate font-semibold">{k.victim}</span>
            </div>
          );
        })}
      </Spot>

      <Spot id="annuncio" className="absolute inset-x-0 top-[24%] mx-auto w-fit" w={520} h={90}>{announce && (
        <div key={announce.key} className="menu-enter text-center [text-shadow:0_2px_12px_rgba(0,0,0,0.9)]">
          <div className="ui-title text-5xl font-bold tracking-tight">{announce.title}</div>
          <div className="mt-2 text-lg text-slate-200">{announce.sub}</div>
        </div>
      )}</Spot>

      {/* Nella lobby mancano polizia, case e lavori: si dice subito dove sono. */}
      {stats.mode === 'lobby' && stats.name && (
        <Spot id="aiuto" className="absolute inset-x-0 bottom-7 mx-auto w-fit"><p className="ui-panel ui-panel--lite px-4 py-2 text-sm">
          {tr('Sei nella lobby. F4 entra in città, F5 modalità, F1 guida').split(/(F\d)/).map((s, i) => (i % 2 ? <b key={i} className="text-accent-300">{s}</b> : s))}
        </p></Spot>
      )}

      {deathCam && <div className="deathcam-bars" aria-hidden />}
      <Spot id="morte" className="absolute inset-x-0 mx-auto w-fit" style={deathCam ? { bottom: '13vh' } : { top: '58%' }} w={380} h={90}>{deathCam ? <DeathCard card={deathCam} /> : death !== null && (
        <div className="menu-enter text-center [text-shadow:0_2px_12px_rgba(0,0,0,0.9)]">
          <div className="ui-title ui-text-danger text-3xl font-bold">{tr('Eliminato')}</div>
          {death && <div className="mt-1 text-sm text-slate-200">{tr('da')} <b>{death}</b></div>}
        </div>
      )}</Spot>
    </div>
  );
}

function MatchPanel({ match, me }: { match: Match; me: number }) {
  // Il server manda i secondi ogni tanto; tra un invio e l'altro il conto scende qui.
  const [left, setLeft] = useState(match.seconds);
  useEffect(() => {
    setLeft(match.seconds);
    if (match.seconds < 0) return;
    const t = setInterval(() => setLeft((s) => Math.max(0, s - 1)), 1000);
    return () => clearInterval(t);
  }, [match]);

  return (
    <div className="ui-panel ui-panel--lite relative w-[264px] px-3.5 py-3">
      <div className="flex items-baseline justify-between gap-3">
        <span className="ui-title truncate text-sm font-bold">{match.title}</span>
        {left >= 0 && <span className="ui-num ui-text-accent text-lg font-bold leading-none">{Math.floor(left / 60)}:{String(left % 60).padStart(2, '0')}</span>}
      </div>
      <div className="ui-text-secondary text-xs">{match.sub}</div>
      {match.panel?.kind === 'gungame' && <GungameLevel p={match.panel} />}
      {match.panel?.kind === 'duel' && <DuelScore p={match.panel} />}
      {match.panel?.kind === 'gangwar' && <TurfStatus p={match.panel} />}
      {match.rows.length > 0 && (
        <div className="mt-2 flex flex-col gap-0.5">
          {match.rows.map((r, i) => (
            <div key={r.id} className={`ui-row flex items-center gap-2 px-1.5 py-0.5 text-xs ${r.id === me ? 'is-selected font-semibold' : ''}`}>
              <span className="ui-text-muted w-3">{i + 1}</span>
              <span className="min-w-0 flex-1 truncate">{r.name}</span>
              <span className="ui-num font-semibold">{r.value}</span>
            </div>
          ))}
        </div>
      )}
    </div>
  );
}
