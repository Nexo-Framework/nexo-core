import { Info } from 'lucide-react';
import { useRef, type PointerEvent } from 'react';
import { DEFAULT_NOTIFY, NOTIFY_DIRECTIONS, SCALE_MAX, SCALE_MIN, setNotifyPrefs, useNotifyPrefs, type NotifyDirection } from '../../store/notifyPrefs';
import { openMenu } from '../../store/ui';
import { tr } from '../../lib/i18n';
import { NOTIFY_HEIGHT, NOTIFY_MARGIN, NOTIFY_WIDTH, stackStyle } from './place';
import './notify.css';

const LABELS: Record<NotifyDirection, string> = { left: tr('Sinistra'), right: tr('Destra'), top: tr('Alto'), bottom: tr('Basso'), zoom: 'Zoom' };
const V = [tr('In alto'), tr('A metà'), tr('In basso')];
const H = [tr('a sinistra'), tr('al centro'), tr('a destra')];
const SNAP = 18;

/** Calamita: vicino a un bordo o al centro la posizione scatta. */
function snap(px: number, free: number): number {
  if (free <= 0) return 0;
  const target = [0, free / 2, free].find((t) => Math.abs(px - t) <= SNAP);
  return Math.min(1, Math.max(0, (target ?? px) / free));
}

/** Posizione, entrata e grandezza delle notifiche, da ENCH 2. Si salva mentre si cambia. */
export default function NotifyEditor() {
  const p = useNotifyPrefs();
  const grab = useRef<{ dx: number; dy: number } | null>(null);
  const start = (e: PointerEvent<HTMLDivElement>) => {
    const box = e.currentTarget.getBoundingClientRect();
    grab.current = { dx: e.clientX - box.left, dy: e.clientY - box.top };
    e.currentTarget.setPointerCapture(e.pointerId);
  };
  const move = (e: PointerEvent<HTMLDivElement>) => {
    if (!grab.current) return;
    setNotifyPrefs({
      x: snap(e.clientX - grab.current.dx - NOTIFY_MARGIN, innerWidth - 2 * NOTIFY_MARGIN - NOTIFY_WIDTH * p.scale),
      y: snap(e.clientY - grab.current.dy - NOTIFY_MARGIN, innerHeight - 2 * NOTIFY_MARGIN - NOTIFY_HEIGHT * p.scale),
    });
  };
  const stop = () => { grab.current = null; };

  return (
    <div className="fixed inset-0 grid place-items-center text-main">
      <div className="notify-stack" data-dir={p.direction} style={stackStyle(p)}>
        {/* key: cambiando entrata l'animazione riparte e si vede subito */}
        <div key={p.direction} className="notify-card notify-card--info pointer-events-auto cursor-grab touch-none outline-dashed outline-2 outline-white/60" onPointerDown={start} onPointerMove={move} onPointerUp={stop} onPointerCancel={stop}>
          <span className="notify-icon notify-icon--info"><Info size={20} strokeWidth={2.2} /></span>
          <div className="min-w-0 flex-1"><div className="notify-title">{tr('Trascinami')}</div><div className="notify-message">{tr('Le notifiche compariranno qui.')}</div></div>
        </div>
      </div>
      <div className="ui-panel ui-panel--solid menu-enter w-[400px] p-5">
        <h1 className="ui-title mb-4 text-lg font-semibold">{tr('Le tue notifiche')}</h1>
        <div className="ui-label mb-1.5 text-xs">{tr('Entrata')}</div>
        <div className="mb-4 flex gap-1.5">
          {NOTIFY_DIRECTIONS.map((d) => <button key={d} aria-pressed={d === p.direction} onClick={() => setNotifyPrefs({ direction: d })} className={`ui-btn flex-1 px-1 py-1.5 text-xs ${d === p.direction ? 'ui-btn--primary' : ''}`}>{LABELS[d]}</button>)}
        </div>
        <div className="ui-label mb-1.5 text-xs">{tr('Posizione')}</div>
        <div className="mb-4 grid w-36 grid-cols-3 gap-1.5">
          {[0, 0.5, 1].flatMap((y) => [0, 0.5, 1].map((x) => (
            <button key={`${x}-${y}`} aria-label={`${V[y * 2]}, ${H[x * 2]}`} aria-pressed={p.x === x && p.y === y} onClick={() => setNotifyPrefs({ x, y })} className={`ui-btn h-7 ${p.x === x && p.y === y ? 'ui-btn--primary' : ''}`} />
          )))}
        </div>
        <label className="block">
          <span className="ui-label mb-1.5 block text-xs">{tr('Grandezza')} {Math.round(p.scale * 100)}%</span>
          <input type="range" className="w-full" style={{ accentColor: 'var(--accent-primary)' }} min={SCALE_MIN} max={SCALE_MAX} step={0.05} value={p.scale} onChange={(e) => setNotifyPrefs({ scale: Number(e.target.value) })} />
        </label>
        <div className="mt-5 flex gap-2">
          <button onClick={() => setNotifyPrefs(DEFAULT_NOTIFY)} className="ui-btn flex-1 py-2 text-sm">{tr('Ripristina')}</button>
          <button data-pad-back onClick={() => openMenu('pause')} className="ui-btn ui-btn--primary flex-1 py-2 text-sm">{tr('Fatto')}</button>
        </div>
      </div>
    </div>
  );
}
