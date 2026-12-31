import { tr } from '../../lib/i18n';
import { useUi } from '../../store/ui';
import { Spot } from '../hud/Spot';

const KEYS: [string, string][] = [
  ['W A S D', tr('Vola')],
  ['E', tr('Sali')],
  ['Q', tr('Scendi')],
  ['SHIFT', tr('Veloce')],
  ['ALT', tr('Lento')],
  [tr('Rotella'), tr('Velocità')],
];

/** Striscia in basso mentre si vola in noclip: tasti e velocità scelta. */
export function NoclipHint() {
  const fly = useUi((s) => s.noclip);
  return (
    <Spot id="volo" className="pointer-events-none fixed inset-x-0 bottom-6 mx-auto w-fit" w={620} h={36}>{fly && <div className="ui-panel ui-panel--solid flex items-center gap-4 px-4 py-2 text-[11px]">
      <div className="flex items-center gap-2">
        <span className="flex items-end gap-0.5" aria-hidden>
          {Array.from({ length: fly.max }, (_, i) => <i key={i} className={`w-1 rounded-sm ${i < fly.step ? 'bg-accent-400' : 'bg-white/15'}`} style={{ height: 5 + i * 1.5 }} />)}
        </span>
        <span className="ui-num w-16 text-right font-semibold tabular-nums">{fly.speed} km/h</span>
      </div>
      {KEYS.map(([key, label]) => (
        <span key={key} className="flex items-center gap-1.5 whitespace-nowrap"><kbd className="rounded border border-line bg-slot px-1.5 py-0.5 font-mono text-[10px]">{key}</kbd><span className="text-dim">{label}</span></span>
      ))}
    </div>}</Spot>
  );
}
