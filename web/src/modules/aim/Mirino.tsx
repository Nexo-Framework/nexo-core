import { Copy, Download, RotateCcw } from 'lucide-react';
import { useState, type ReactNode } from 'react';
import { tr } from '../../lib/i18n';
import { uiSound } from '../../lib/uiSounds';
import { notify } from '../../store/ui';
import { Shell } from '../Shell';
import { Crosshair, Reticle } from './Crosshair';
import { BASE, clean, edit, limitsOf, PRESETS, RETICLES, useProfile, type Profile } from './profile';

type Bools = { [K in keyof Profile]: Profile[K] extends boolean ? K : never }[keyof Profile];
type Nums = { [K in keyof Profile]: Profile[K] extends number ? K : never }[keyof Profile];
const BUTTON = 'flex items-center gap-2 rounded-lg border border-line bg-slot px-3 py-2 text-sm hover:bg-slot-hover';

/** Editor del mirino (/mirino): si vede subito com'è, si salva da solo. */
export default function Mirino() {
  const p = useProfile();
  const [enemy, setEnemy] = useState(false);
  const [code, setCode] = useState('');

  const flag = (k: Bools, label: string) => (
    <label key={k} className="flex cursor-pointer items-center justify-between gap-3 text-sm">
      {label}<input type="checkbox" checked={p[k]} onChange={(e) => { uiSound.filter(); edit({ [k]: e.target.checked }); }} className="h-4.5 w-4.5" style={{ accentColor: 'var(--accent-primary)' }} />
    </label>
  );
  const range = (k: Nums, label: string, step = 1) => {
    const [min, max] = limitsOf(k);
    return (
      <label key={k} className="block text-sm">
        <span className="flex justify-between">{label}<span className="ui-num text-dim">{p[k]}</span></span>
        <input type="range" min={min} max={max} step={step} value={p[k]} onChange={(e) => edit({ [k]: Number(e.target.value) })} className="slider mt-1 w-full" />
      </label>
    );
  };
  const color = (k: 'color' | 'enemyColor', label: string) => (
    <label className="flex cursor-pointer items-center justify-between gap-3 text-sm">{label}<input type="color" value={p[k]} onChange={(e) => edit({ [k]: e.target.value })} className="h-7 w-12 cursor-pointer rounded border border-line bg-transparent" /></label>
  );
  const load = () => {
    try { edit(clean(JSON.parse(atob(code.trim())))); setCode(''); notify('ok', tr('Mirino caricato')); } catch { notify('error', tr('Codice non valido')); }
  };

  return (
    <Shell title={tr('Mirino')} className="w-[980px]">
      <div className="grid grid-cols-[300px_1fr_1fr] gap-6">
        <div className="space-y-3">
          <div className="relative h-52 overflow-hidden rounded-lg border border-line bg-[linear-gradient(180deg,#5b7894,#b8c4c9_55%,#5f6a58_56%,#3b4337)]" onMouseEnter={() => setEnemy(true)} onMouseLeave={() => setEnemy(false)}>
            <Crosshair p={p} enemy={enemy} />
          </div>
          <p className="text-xs text-dim">{tr('Passa col mouse sopra: così si vede con un nemico sotto il mirino.')}</p>
          <div className="space-y-2 rounded-lg bg-inset p-3">
            {flag('on', tr('Usa il mio mirino'))}
            {flag('always', tr('Visibile anche senza mirare'))}
            {flag('fists', tr('Visibile a mani nude'))}
            {flag('car', tr('Visibile in auto'))}
          </div>
        </div>
        <div className="space-y-4">
          <Group title={tr('Forme pronte')}>
            <div className="grid grid-cols-4 gap-2">
              {PRESETS.map(([name, look]) => (
                <button key={name} title={name} aria-label={name} onClick={() => { uiSound.select(); edit({ ...look, on: true }); }} className="relative h-14 overflow-hidden rounded-lg border border-line bg-slot hover:bg-slot-hover"><Crosshair p={{ ...BASE, ...look }} /></button>
              ))}
            </div>
          </Group>
          <Group title={tr('Forma')}><div className="grid grid-cols-2 gap-x-5 gap-y-2">{flag('lines', tr('Linee'))}{flag('dot', tr('Punto'))}{flag('circle', tr('Cerchio'))}{flag('tee', tr('A T'))}{flag('outline', tr('Bordo nero'))}{flag('enemy', tr('Cambia sul nemico'))}</div></Group>
          <Group title={tr('Colori')}><div className="space-y-2">{color('color', tr('Mirino'))}{color('enemyColor', tr('Sul nemico'))}</div>{range('opacity', tr('Opacità'), 0.05)}</Group>
        </div>
        <div className="space-y-4">
          <Group title={tr('Misure')}><div className="grid grid-cols-2 gap-x-5 gap-y-2.5">{range('length', tr('Lunghezza'))}{range('thickness', tr('Spessore'))}{range('gap', tr('Distanza dal centro'))}{range('dotSize', tr('Punto'))}{range('circleSize', tr('Cerchio'))}{range('circleThickness', tr('Bordo del cerchio'))}{range('rotation', tr('Rotazione'), 5)}{range('recoil', tr('Si allarga sparando'), 0.5)}</div></Group>
          <Group title={tr('Reticolo dei fucili di precisione')}>
            <div className="grid grid-cols-5 gap-2" role="radiogroup">
              {RETICLES.map(([id, name]) => (
                <button key={id} role="radio" aria-checked={p.reticle === id} title={name} onClick={() => { uiSound.select(); edit({ reticle: id }); }} className={`rounded-lg border px-1 pb-1.5 pt-1 text-[11px] leading-tight ${p.reticle === id ? 'border-accent-400 bg-slot-hover' : 'border-line bg-slot hover:bg-slot-hover'}`}>
                  <svg viewBox="55 55 90 90" className="mb-1 w-full rounded bg-[#aeb9bd]"><Reticle id={id} /></svg>{name}
                </button>
              ))}
            </div>
          </Group>
          <Group title={tr('Condividi')}>
            <div className="flex gap-2">
              <input value={code} onChange={(e) => setCode(e.target.value)} maxLength={2000} placeholder={tr('Incolla qui un codice')} className="min-w-0 flex-1 rounded-lg border border-line bg-inset px-3 py-2 text-sm outline-none" />
              <button className={BUTTON} disabled={!code.trim()} onClick={load}><Download size={15} /> {tr('Carica')}</button>
            </div>
            <div className="flex gap-2">
              <button className={BUTTON} onClick={() => setCode(btoa(JSON.stringify(p)))}><Copy size={15} /> {tr('Mostra il mio codice')}</button>
              <button className={BUTTON} onClick={() => { uiSound.click(); edit({ ...BASE, on: p.on }); }}><RotateCcw size={15} /> {tr('Ripristina')}</button>
            </div>
          </Group>
        </div>
      </div>
    </Shell>
  );
}

const Group = ({ title, children }: { title: string; children: ReactNode }) => <section className="space-y-2.5"><h3 className="ui-label text-xs font-semibold">{title}</h3>{children}</section>;
