import { Check, Play } from 'lucide-react';
import { useEffect } from 'react';
import { tr } from '../../lib/i18n';
import { NOS_COLORS, NOS_STYLES, saveNos, sendNos, useNosFx } from '../../lib/nosFx';
import { closeMenu } from '../../store/ui';

const BUTTON = 'flex items-center gap-1.5 rounded-lg border border-line bg-inset px-3 py-2 text-sm enabled:hover:bg-white/15 disabled:opacity-60';

/** Effetto del NOS nel Drift: quale usare, con grandezza e colore per ognuno. */
export function NosSettings() {
  const { style, looks } = useNosFx();
  useEffect(() => sendNos('leggi'), []);
  const choose = (id: typeof style) => { useNosFx.setState({ style: id }); sendNos('scegli', id); };
  const look = style === 'nessuno' ? null : looks[style];
  return (
    <>
      <ul className="mt-4 space-y-2" aria-label={tr('Effetti NOS')}>
        {NOS_STYLES.map((s) => (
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
      {style !== 'nessuno' && look && (
        <section className="mt-4 rounded-lg border border-line bg-slot px-3 py-3">
          <h3 className="text-[15px] font-semibold">{NOS_STYLES.find((s) => s.id === style)!.name}</h3>
          <label className="mt-3 flex items-center gap-3 text-sm">
            <span className="w-20">{tr('Grandezza')}</span>
            <input type="range" min={50} max={200} step={10} value={look.size} onChange={(e) => saveNos(style, { ...look, size: Number(e.target.value) })} className="slider min-w-0 flex-1" />
            <span className="w-12 text-right tabular-nums">{look.size}%</span>
          </label>
          <div className="mt-3 flex items-center gap-3 text-sm">
            <span className="w-20">{tr('Colore')}</span>
            <div className="flex flex-wrap gap-2">
              {NOS_COLORS.map((c) => (
                <button key={c.id} title={c.name} aria-label={c.name} aria-pressed={look.color === c.id} onClick={() => saveNos(style, { ...look, color: c.id })}
                  className={`grid h-8 w-8 place-items-center rounded-full border-2 ${look.color === c.id ? 'border-white' : 'border-transparent hover:border-white/50'}`} style={{ background: c.hex }}>
                  {look.color === c.id && <Check size={16} color="#0b0f18" />}
                </button>
              ))}
            </div>
          </div>
          <button onClick={() => { closeMenu(); sendNos('prova'); }} className={`mt-3 ${BUTTON}`}><Play size={14} />{tr('Chiudi e provalo per 3 secondi')}</button>
        </section>
      )}
    </>
  );
}
