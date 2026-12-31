import { Backpack, Bomb, BookOpen, Crosshair, Flame, Focus, Gamepad2, House, Pause, Rocket, ShieldCheck, Smartphone, SlidersHorizontal, Sword, Target, Zap, type LucideIcon, Hammer } from 'lucide-react';
import { tr } from '../../lib/i18n';
import { usePlay } from '../../store/play';
import { ItemIcon } from '../inventory/parts';
import './wheel.css';
import '../inventory/inventory.css';

const ICON: Record<string, LucideIcon> = { knife: Sword, hammer: Hammer, pistol: Crosshair, smg: Zap, shotgun: Target, rifle: Target, sniper: Focus, mg: Flame, heavy: Rocket, throw: Bomb,
  // Ruota dei menu (controller, freccia giù)
  modes: Gamepad2, inventory: Backpack, phone: Smartphone, rp: House, guide: BookOpen, pause: Pause, admin: ShieldCheck, aimlab: SlidersHorizontal, ipower: SlidersHorizontal };
const C = 300, OUT = 270, IN = 116, GAP = 0.045;

function wedge(start: number, end: number): string {
  const at = (r: number, a: number) => `${(C + r * Math.cos(a)).toFixed(1)} ${(C + r * Math.sin(a)).toFixed(1)}`;
  const large = end - start > Math.PI ? 1 : 0;
  return `M${at(OUT, start)}A${OUT} ${OUT} 0 ${large} 1 ${at(OUT, end)}L${at(IN, end)}A${IN} ${IN} 0 ${large} 0 ${at(IN, start)}Z`;
}

/** Ruota delle armi (TAB nelle modalità PvP). Nessun clic: il gioco legge il mouse e al rilascio prende l'arma. */
export function Wheel() {
  const items = usePlay((s) => s.wheel);
  const at = usePlay((s) => s.wheelAt);
  if (!items.length) return null;
  const step = (2 * Math.PI) / items.length;
  const chosen = items[at], menus = items[0].icon === 'modes', bag = !!items[0].stack;
  return (
    <div className={`wheel ${items.length > 9 ? 'wheel--many' : ''}`} aria-hidden>
      <div className="wheel-in">
        <svg viewBox="0 0 600 600">
          <circle className="wheel-ring" cx={C} cy={C} r={OUT + 10} />
          <circle className="wheel-ring wheel-ring--dash" cx={C} cy={C} r={OUT + 20} />
          {items.map((_, i) => { const a = -Math.PI / 2 + i * step - step / 2 + GAP / 2; return <path key={i} d={wedge(a, a + step - GAP)} className={`wheel-wedge ${i === at ? 'is-on' : ''}`} />; })}
        </svg>
        {items.map((w, i) => {
          const a = -Math.PI / 2 + i * step, Icon = ICON[w.icon] ?? Target;
          return (
            <span key={i} className={`wheel-item ${i === at ? 'is-on' : ''}`} style={{ left: `${50 + (Math.cos(a) * 193) / 6}%`, top: `${50 + (Math.sin(a) * 193) / 6}%` }}>
              {w.stack ? <ItemIcon item={w.stack} /> : <Icon size={30} strokeWidth={1.8} />}<b>{w.type ?? w.label}</b>
            </span>
          );
        })}
        <div className="wheel-core"><strong>{chosen?.label ?? tr('Scegli')}</strong><span>{bag ? (chosen ? tr('Lascia G per usarlo') : tr('Punta un oggetto')) : chosen && chosen.ammo >= 0 ? tr('{0} colpi', chosen.ammo) : menus ? tr('Lascia per aprire') : tr('Lascia TAB per prenderla')}</span>{chosen?.of && chosen.of > 1 ? <span>{tr('Rotella: arma {0} di {1}', chosen.n ?? 1, chosen.of)}</span> : null}</div>
      </div>
    </div>
  );
}
