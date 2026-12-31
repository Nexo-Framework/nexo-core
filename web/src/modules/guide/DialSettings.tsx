import { Check, Move } from 'lucide-react';
import { useEffect } from 'react';
import { DIALS, sendDial, useDials, type DialId } from '../../lib/dials';
import { tr } from '../../lib/i18n';
import { useHudLayout } from '../../store/hudLayout';
import { openMenu } from '../../store/ui';

const BUTTON = 'flex items-center gap-1.5 rounded-lg border border-line bg-inset px-3 py-2 text-sm enabled:hover:bg-white/15 disabled:opacity-60';

/** Tachimetri del Drift: quale usare e, per ognuno, dove sta e quanto è grande. */
export function DialSettings() {
  const style = useDials((s) => s.style);
  useEffect(() => sendDial('leggi'), []);
  const use = (id: DialId) => { useDials.setState({ style: id }); sendDial('scegli', id); };
  // Si sposta dalla schermata F7, insieme al resto dell'HUD.
  const move = (id: DialId) => { if (id !== style) use(id); useHudLayout.setState({ pick: 'quadrante' }); openMenu('hud'); };
  return (
    <ul className="mt-4 space-y-2" aria-label={tr('Tachimetri')}>
      {DIALS.map((d) => (
        <li key={d.id} className="flex items-center gap-3 rounded-lg border border-line bg-slot px-3 py-2.5">
          <div className="min-w-0 flex-1">
            <div className="text-[15px] font-semibold">{d.name}</div>
            <div className="text-xs text-slate-300">{d.about}</div>
          </div>
          <button disabled={style === d.id} onClick={() => use(d.id)} className={BUTTON}>
            {style === d.id && <Check size={14} />}{style === d.id ? tr('In uso') : tr('Usa')}
          </button>
          <button onClick={() => move(d.id)} aria-label={tr('Sposta e ridimensiona: {0}', d.name)} className={BUTTON}><Move size={14} />{tr('Sposta e ridimensiona')}</button>
        </li>
      ))}
    </ul>
  );
}
