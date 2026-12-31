import { Power } from 'lucide-react';
import { tr } from '../../lib/i18n';
import { uiSound } from '../../lib/uiSounds';
import { Shell } from '../Shell';
import { change, tune, useRadio } from './store';
import type { Prefs } from './types';

const TOGGLES: [keyof Pick<Prefs, 'resume' | 'outside' | 'duck' | 'hiss'>, string, string][] = [
  ['resume', tr('Riaccendi la mia stazione'), tr("Quando guidi un'auto con la radio mai accesa")],
  ['outside', tr('Senti le altre auto'), tr('La loro radio, da vicino')],
  ['duck', tr('Abbassa quando qualcuno parla'), tr('Vale per le voci vicine a te')],
  ['hiss', tr('Fruscio fra le stazioni'), tr('Mentre cerchi e mentre si collega')],
];

/** Pannello della radio (/radio): stazioni, volume e preferenze. */
export default function RadioPanel() {
  const { stations, selected, prefs } = useRadio();
  return (
    <Shell title={tr('Radio')} className="w-[840px]">
      <div className="grid grid-cols-[1fr_1.1fr] gap-7">
        <div role="radiogroup" aria-label={tr('Stazione')} className="flex max-h-[34rem] flex-col gap-1 overflow-y-auto pr-1">
          {[{ id: '', nome: tr('Spenta'), genere: '', colore: '' }, ...stations].map((s) => (
            <button key={s.id} type="button" role="radio" aria-checked={selected === s.id} onClick={() => { uiSound.click(); tune(s.id); }} className={`ui-row flex items-center gap-3 px-3 py-2 text-left ${selected === s.id ? 'is-selected' : 'hover:bg-slot-hover'}`}>
              {s.id ? <span className="h-2.5 w-2.5 flex-none rounded-full" style={{ background: s.colore }} /> : <Power size={14} className="-mx-0.5 flex-none text-dim" />}
              <span className="min-w-0"><span className="block truncate font-medium">{s.nome}</span>{s.genere && <span className="block truncate text-sm text-dim">{s.genere}</span>}</span>
            </button>
          ))}
        </div>
        <div className="flex flex-col gap-5">
          <label className="block">
            <span className="mb-2 flex justify-between font-medium">{tr('Volume')} <span className="ui-num text-sm text-dim">{prefs.volume}</span></span>
            <input type="range" min={0} max={100} value={prefs.volume} onChange={(e) => change({ volume: Number(e.target.value) })} className="slider w-full" />
            <span className="mt-2 block text-sm text-dim">{tr('Vale solo per te, non per chi è in auto con te.')}</span>
          </label>
          {TOGGLES.map(([key, label, text]) => (
            <label key={key} className="flex cursor-pointer items-center justify-between gap-5">
              <span><span className="font-medium">{label}</span><span className="block text-sm text-dim">{text}</span></span>
              <input type="checkbox" checked={prefs[key]} onChange={(e) => { uiSound.filter(); change({ [key]: e.target.checked }); }} className="h-5 w-5 flex-none" style={{ accentColor: 'var(--accent-primary)' }} />
            </label>
          ))}
          <p className="mt-auto text-sm text-dim">{tr('In macchina: tocca Q per accendere o spegnere, tieni Q per cambiare stazione.')}</p>
        </div>
      </div>
    </Shell>
  );
}
