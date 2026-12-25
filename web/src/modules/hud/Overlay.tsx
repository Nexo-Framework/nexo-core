import { Coins, Crosshair, Info, TriangleAlert, CircleCheck, CircleX } from 'lucide-react';
import { useEffect, useState } from 'react';
import type { Match, NoticeKind } from '../../lib/types';
import { useUi } from '../../store/ui';
import { locale, tr } from '../../lib/i18n';

const NOTICE: Record<NoticeKind, { icon: React.ReactNode; tone: string }> = {
  info: { icon: <Info size={15} />, tone: 'text-sky-300' },
  ok: { icon: <CircleCheck size={15} />, tone: 'text-emerald-300' },
  warn: { icon: <TriangleAlert size={15} />, tone: 'text-amber-300' },
  error: { icon: <CircleX size={15} />, tone: 'text-rose-300' },
  money: { icon: <Coins size={15} />, tone: 'text-emerald-300' },
};

/** Tutto cio' che compare durante la partita: classifica, uccisioni, notifiche, annunci, morte, drift. */
export function Overlay() {
  const { match, notices, kills, announce, death, drift, stats } = useUi();
  return (
    <div className="pointer-events-none fixed inset-0 font-sans text-slate-100">
      {match && <MatchPanel match={match} me={stats.id} />}

      <div className="absolute right-7 top-7 flex w-80 flex-col items-end gap-1.5">
        {kills.map((k) => {
          const mine = k.killerId === stats.id || k.victimId === stats.id;
          return (
            <div key={k.key} className={`slide-in glass-lite flex max-w-full items-center gap-2 rounded-lg px-2.5 py-1 text-xs ${mine ? 'ring-1 ring-amber-300/60' : ''}`}>
              {k.killer && <span className="truncate font-semibold text-emerald-300">{k.killer}</span>}
              <span className="flex shrink-0 items-center gap-1 text-slate-400"><Crosshair size={12} /> {k.weapon}</span>
              <span className="truncate font-semibold text-rose-300">{k.victim}</span>
            </div>
          );
        })}
      </div>

      <div className="absolute bottom-44 right-8 flex w-80 flex-col gap-2">
        {notices.map((n) => (
          <div key={n.key} className="slide-in glass-lite flex items-start gap-2.5 rounded-xl px-3 py-2 text-sm">
            <span className={`mt-0.5 shrink-0 ${NOTICE[n.kind].tone}`}>{NOTICE[n.kind].icon}</span>
            <span className="min-w-0 break-words">{n.text}</span>
          </div>
        ))}
      </div>

      {announce && (
        <div key={announce.key} className="menu-enter absolute inset-x-0 top-[24%] text-center [text-shadow:0_2px_12px_rgba(0,0,0,0.9)]">
          <div className="text-5xl font-bold tracking-tight">{announce.title}</div>
          <div className="mt-2 text-lg text-slate-200">{announce.sub}</div>
        </div>
      )}

      {/* Nella lobby mancano polizia, case e lavori: si dice subito dove sono. */}
      {stats.mode === 'lobby' && stats.name && (
        <p className="glass-lite absolute bottom-7 left-1/2 -translate-x-1/2 rounded-xl px-4 py-2 text-sm">
          {tr('Sei nella lobby. F4 entra in città, F5 modalità, F1 guida').split(/(F\d)/).map((s, i) => (i % 2 ? <b key={i} className="text-emerald-300">{s}</b> : s))}
        </p>
      )}

      {death !== null && (
        <div className="menu-enter absolute inset-x-0 top-[58%] text-center [text-shadow:0_2px_12px_rgba(0,0,0,0.9)]">
          <div className="text-2xl font-semibold text-rose-300">{tr('Eliminato')}</div>
          {death && <div className="mt-1 text-sm text-slate-200">{tr('da')} <b>{death}</b></div>}
        </div>
      )}

      {drift && (
        <div className="absolute inset-x-0 top-[14%] text-center [text-shadow:0_2px_10px_rgba(0,0,0,0.9)]">
          <span className="font-mono text-5xl font-bold tabular-nums">{drift.score.toLocaleString(locale())}</span>
          <span className="ml-3 text-2xl font-bold text-amber-300">x{drift.mult}</span>
        </div>
      )}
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
    <div className="glass-lite absolute left-7 top-7 w-60 rounded-2xl p-3">
      <div className="flex items-baseline justify-between">
        <span className="text-sm font-semibold">{match.title}</span>
        {left >= 0 && <span className="font-mono text-sm tabular-nums text-amber-300">{Math.floor(left / 60)}:{String(left % 60).padStart(2, '0')}</span>}
      </div>
      <div className="text-xs text-slate-400">{match.sub}</div>
      {match.rows.length > 0 && (
        <div className="mt-2 flex flex-col gap-0.5">
          {match.rows.map((r, i) => (
            <div key={r.id} className={`flex items-center gap-2 rounded-md px-1.5 py-0.5 text-xs ${r.id === me ? 'bg-white/10 font-semibold' : ''}`}>
              <span className="w-3 text-slate-500">{i + 1}</span>
              <span className="min-w-0 flex-1 truncate">{r.name}</span>
              <span className="font-mono tabular-nums">{r.value}</span>
            </div>
          ))}
        </div>
      )}
    </div>
  );
}
