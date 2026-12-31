import { Check, Play } from 'lucide-react';
import { useEffect } from 'react';
import { tr } from '../../lib/i18n';
import { KILL_STYLES, sendKill, useKillFx, type KillStyle } from '../../lib/killFx';
import { closeMenu } from '../../store/ui';

const BUTTON = 'flex items-center gap-1.5 rounded-lg border border-line bg-inset px-3 py-2 text-sm enabled:hover:bg-white/15 disabled:opacity-60';

/** Effetto sul corpo di chi elimini nella Gang War, e interruttore per tutti gli effetti che si vedono. */
export function KillSettings() {
  const { style, on } = useKillFx();
  useEffect(() => sendKill('leggi'), []);
  const choose = (id: KillStyle) => { useKillFx.setState({ style: id }); sendKill('scegli', id); };
  const show = () => { useKillFx.setState({ on: !on }); sendKill('mostra', on ? '0' : '1'); };
  return (
    <>
      <p className="mt-3 text-sm text-slate-300">{tr('Il colore è quello della gang di chi cade.')}</p>
      <ul className="mt-4 space-y-2" aria-label={tr('Effetti uccisioni')}>
        {KILL_STYLES.map((s) => (
          <li key={s.id} className="flex items-center gap-3 rounded-lg border border-line bg-slot px-3 py-2.5">
            <div className="min-w-0 flex-1">
              <div className="text-[15px] font-semibold">{s.name}</div>
              <div className="text-xs text-slate-300">{s.about}</div>
            </div>
            <button disabled={style === s.id} onClick={() => choose(s.id)} aria-label={`${style === s.id ? tr('In uso') : tr('Usa')}: ${s.name}`} className={BUTTON}>
              {style === s.id && <Check size={14} />}{style === s.id ? tr('In uso') : tr('Usa')}
            </button>
          </li>
        ))}
      </ul>
      <div className="mt-4 flex flex-wrap items-center gap-3">
        <button disabled={style === 'nessuno' || !on} onClick={() => { closeMenu(); sendKill('prova'); }} className={BUTTON}><Play size={14} />{tr('Chiudi e provalo davanti a te')}</button>
        <button role="switch" aria-checked={on} onClick={show} className={BUTTON}>{on ? tr('Spegni tutti gli effetti sul mio schermo') : tr('Riaccendi gli effetti')}</button>
      </div>
    </>
  );
}
