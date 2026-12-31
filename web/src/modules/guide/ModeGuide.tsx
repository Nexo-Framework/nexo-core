import { BookOpen } from 'lucide-react';
import { useState } from 'react';
import { tr } from '../../lib/i18n';
import type { DualKey } from '../../lib/keys';
import type { ModeGuideData } from '../../lib/modeGuides';
import { usePad } from '../../store/pad';
import { Shell } from '../Shell';
import { GearSwitch } from '../play/GearSwitch';
import { DialSettings } from './DialSettings';
import { KillSettings } from './KillSettings';
import { NosSettings } from './NosSettings';
import { ZombieSettings } from './ZombieSettings';

/** Guida di una sola modalità: argomenti a sinistra, a destra comandi per tastiera e pad e le righe da leggere. */
export function ModeGuide({ guide }: { guide: ModeGuideData }) {
  const [at, setAt] = useState(0);
  const page = guide.pages[at];
  return (
    <Shell title={tr('Guida {0}', guide.title)} subtitle={guide.subtitle} icon={<BookOpen size={18} />} className="w-[920px]">
      <div className="grid h-[min(560px,calc(100vh-190px))] grid-cols-[240px_1fr] gap-5">
        <nav className="overflow-y-auto pr-2" aria-label={tr('Argomenti')}>
          {guide.pages.map((p, i) => (
            <button key={p.id} aria-current={i === at} onClick={() => setAt(i)} className={`mb-1 w-full rounded-lg px-3 py-2.5 text-left text-sm ${i === at ? 'bg-white/15 font-semibold' : 'hover:bg-slot-hover'}`}>{p.title}</button>
          ))}
        </nav>
        <article key={page.id} className="overflow-y-auto rounded-xl bg-inset p-5">
          <h2 className="text-2xl font-bold tracking-tight">{page.title}</h2>
          <p className="mt-1 text-[15px] leading-relaxed text-slate-300">{page.intro}</p>
          {page.gears && <GearSwitch id={page.gears} className="mt-4" />}
          {page.dials && <DialSettings />}
          {page.nos && <NosSettings />}
          {page.kills && <KillSettings />}
          {page.zombie && <ZombieSettings part={page.zombie} />}
          {page.keys && <Keys rows={page.keys} />}
          {page.steps && <ul className="mt-4 list-disc space-y-2 pl-5 text-[15px] leading-relaxed">{page.steps.map((s) => <li key={s}>{s}</li>)}</ul>}
          {page.tip && <p className="mt-4 rounded-lg border border-line bg-slot px-3 py-2.5 text-sm text-slate-200">{page.tip}</p>}
        </article>
      </div>
    </Shell>
  );
}

/** Il dispositivo in uso resta acceso, l'altro si legge piu' tenue. */
function Keys({ rows }: { rows: DualKey[] }) {
  const pad = usePad((s) => s.active);
  const cell = (keys: string[], hold: boolean | undefined, on: boolean) => (
    <td className={`px-3 py-2 ${on ? '' : 'opacity-60'}`}>
      <span className="flex flex-wrap items-center gap-1.5">
        {keys.map((k) => <kbd key={k} className="rounded-md border border-line bg-slot px-2 py-0.5 font-mono text-[13px] font-semibold">{k}</kbd>)}
        {hold && <span className="text-xs text-dim">{tr('tieni premuto')}</span>}
      </span>
    </td>
  );
  return (
    <table className="mt-4 w-full text-left text-sm">
      <thead className="text-xs text-dim">
        <tr><th className="px-3 py-1.5 font-medium">{tr('Comando')}</th><th className="px-3 py-1.5 font-medium">{tr('Tastiera')}</th><th className="px-3 py-1.5 font-medium">{tr('Pad')}</th></tr>
      </thead>
      <tbody>
        {rows.map((r) => (
          <tr key={r.label} className="border-t border-line">
            <th scope="row" className="px-3 py-2 font-medium">{r.label}</th>
            {cell(r.keys, r.hold, !pad)}
            {cell(r.pad, r.padHold, pad)}
          </tr>
        ))}
      </tbody>
    </table>
  );
}
