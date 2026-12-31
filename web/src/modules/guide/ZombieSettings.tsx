import { RotateCcw } from 'lucide-react';
import { useEffect, useState } from 'react';
import { tr } from '../../lib/i18n';
import { useZombieRules, ZOMBIE_KINDS, type ZombiePart, type ZombieRule } from '../../lib/zombieRules';

const BUTTON = 'flex items-center gap-1.5 rounded-lg border border-line bg-inset px-3 py-2 text-sm enabled:hover:bg-white/15 disabled:opacity-60';
const percent = (v: number) => `${v}%`;
const points = (v: number) => tr('{0} punti', v);

/** Impostazioni degli Zombie dentro la guida: le leggono tutti, le cambia chi gestisce il server. */
export function ZombieSettings({ part }: { part: ZombiePart }) {
  const { data, error, save } = useZombieRules();
  const [sure, setSure] = useState(false);
  if (!data) return <p className="mt-4 text-sm text-dim">{error || tr('Caricamento...')}</p>;
  const rule = (key: string) => data.rules.find((r) => r.key === key);
  const slide = (key: string, label: string, show: (v: number) => string, step = 1) => {
    const r = rule(key);
    return r && <Slide key={key} rule={r} label={label} show={show} step={step} can={data.can} save={(v) => void save(`${key}:${v}`)} />;
  };
  const toggle = (key: string, label: string) => {
    const r = rule(key);
    return r && (
      <div className="flex items-center gap-3 text-sm">
        <span className="flex-1">{label}</span>
        <button role="switch" aria-checked={r.value === 1} aria-label={label} disabled={!data.can} onClick={() => void save(`${key}:${r.value === 1 ? 0 : 1}`)} className={BUTTON}>{r.value === 1 ? tr('Acceso') : tr('Spento')}</button>
      </div>
    );
  };
  const mixed = ZOMBIE_KINDS.reduce((n, k) => n + (rule(`${k.id}.quota`)?.value ?? 0), 0);
  const share = (id: string) => (mixed === 0 ? (id === 'comuni' ? 100 : 0) : Math.round(((rule(`${id}.quota`)?.value ?? 0) * 100) / mixed));
  return (
    <>
      {error && <p role="alert" className="mt-3 rounded-lg bg-rose-500/15 px-3 py-2 text-sm text-rose-200">{error}</p>}
      {part === 'tipi' && (
        <>
          <div className="mt-4 flex h-3 overflow-hidden rounded-full border border-line" aria-hidden>
            {ZOMBIE_KINDS.map((k) => <div key={k.id} style={{ width: `${share(k.id)}%`, background: k.color }} />)}
          </div>
          <ul className="mt-3 space-y-3">
            {ZOMBIE_KINDS.map((k) => (
              <li key={k.id} className="rounded-lg border border-line bg-slot px-3 py-3">
                <div className="flex items-baseline gap-2">
                  <span className="h-2.5 w-2.5 shrink-0 rounded-full" style={{ background: k.color }} />
                  <h3 className="text-[15px] font-semibold">{k.name}</h3>
                  <span className="ml-auto text-xs text-slate-300">{tr('{0}% dell\'ondata', share(k.id))}</span>
                </div>
                <p className="mb-3 mt-0.5 text-xs text-slate-300">{k.about}</p>
                <div className="space-y-2">
                  {slide(`${k.id}.quota`, tr('Quanti'), (v) => String(v), 5)}
                  {k.id !== 'comuni' && slide(`${k.id}.da`, tr('Dall\'ondata'), (v) => String(v))}
                  {slide(`${k.id}.vita`, tr('Vita'), percent, 5)}
                  {slide(`${k.id}.danno`, k.id === 'armadillo' ? tr('Danno a colpo') : tr('Danno in più'), points)}
                  {slide(`${k.id}.vel`, tr('Velocità'), percent, 5)}
                </div>
              </li>
            ))}
          </ul>
          <p className="mt-3 text-xs text-slate-300">{tr('Un giocatore ha 100 punti vita. "Danno in più" si aggiunge al pugno normale del gioco. I nuovi valori di vita valgono per chi compare da adesso.')}</p>
        </>
      )}
      {part === 'ondate' && (
        <Box>
          {slide('numero', tr('Numero di zombie'), percent, 5)}
          {slide('armadilli_prima', tr('Prima ondata di soli Armadillo'), (v) => (v < 2 ? tr('mai') : String(v)))}
          {slide('armadilli_ogni', tr('Poi ogni quante ondate'), (v) => (v === 0 ? tr('solo una') : String(v)))}
          {toggle('atterra', tr('Un balzo può buttarti a terra'))}
        </Box>
      )}
      {part === 'boss' && (
        <Box>
          {toggle('boss.acceso', tr('Boss alla fine di ogni ondata'))}
          {slide('boss.vel', tr('Velocità'), percent, 5)}
          {slide('boss.vita', tr('Vita'), percent, 5)}
          {slide('boss.danno', tr('Danno a colpo'), points)}
        </Box>
      )}
      {part === 'radar' && (
        <Box>
          {toggle('radar', tr('Zombie sul radar'))}
          {slide('recupero', tr('Fermo e lontano: torna dopo'), (v) => tr('{0} secondi', v), 5)}
        </Box>
      )}
      {data.can ? (
        <div className="mt-4 flex flex-wrap items-center gap-2">
          {sure ? (
            <>
              <button onClick={() => { setSure(false); void save('*'); }} className={BUTTON}>{tr('Conferma')}</button>
              <button onClick={() => setSure(false)} className={BUTTON}>{tr('Annulla')}</button>
            </>
          ) : <button disabled={data.rules.every((r) => r.value === r.base)} onClick={() => setSure(true)} className={BUTTON}><RotateCcw size={14} />{tr('Tutte le impostazioni Zombie come di fabbrica')}</button>}
        </div>
      ) : <p className="mt-3 text-xs text-slate-300">{tr('Puoi leggere i valori. Li cambia solo chi gestisce il server.')}</p>}
    </>
  );
}

const Box = ({ children }: { children: React.ReactNode }) => <div className="mt-4 space-y-3 rounded-lg border border-line bg-slot px-3 py-3">{children}</div>;

/** Si salva quando si lascia il cursore, non a ogni passo. */
function Slide({ rule, label, show, step, can, save }: { rule: ZombieRule; label: string; show: (v: number) => string; step: number; can: boolean; save: (v: number) => void }) {
  const [value, setValue] = useState(rule.value);
  useEffect(() => setValue(rule.value), [rule.value]);
  useEffect(() => {
    if (value === rule.value) return;
    const t = window.setTimeout(() => save(value), 350);
    return () => window.clearTimeout(t);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [value]);
  return (
    <label className="flex items-center gap-3 text-sm">
      <span className="w-52 shrink-0">{label}</span>
      <input type="range" min={rule.min} max={rule.max} step={step} value={value} disabled={!can} onChange={(e) => setValue(Number(e.target.value))} className="slider min-w-0 flex-1 disabled:opacity-50" />
      <span className="w-20 text-right tabular-nums">{show(value)}</span>
    </label>
  );
}
