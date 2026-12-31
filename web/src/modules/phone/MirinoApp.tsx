import { Maximize2, RotateCcw } from 'lucide-react';
import type { ReactNode } from 'react';
import { tr } from '../../lib/i18n';
import { uiSound } from '../../lib/uiSounds';
import { openMenu } from '../../store/ui';
import { Crosshair, Reticle } from '../aim/Crosshair';
import { BASE, edit, limitsOf, PRESETS, RETICLES, useProfile, type Profile } from '../aim/profile';

type Bools = { [K in keyof Profile]: Profile[K] extends boolean ? K : never }[keyof Profile];
type Nums = { [K in keyof Profile]: Profile[K] extends number ? K : never }[keyof Profile];
const COLORS = ['#ffffff', '#ff3b3b', '#4ade80', '#22d3ee', '#fde047', '#fb923c', '#f472b6', '#a78bfa'];

/** App Mirino: le stesse scelte di /mirino, in piccolo. Toccare l'aspetto accende il mirino. */
export function MirinoApp() {
  const p = useProfile();
  const look = (patch: Partial<Profile>) => edit({ ...patch, on: true });
  const flag = (k: Bools, label: string, turnsOn = true) => (
    <label key={k} className="flex cursor-pointer items-center justify-between gap-2 py-1">
      {label}<input type="checkbox" checked={p[k]} onChange={(e) => { uiSound.filter(); (turnsOn ? look : edit)({ [k]: e.target.checked }); }} className="h-4.5 w-4.5" style={{ accentColor: 'var(--accent-primary)' }} />
    </label>
  );
  const range = (k: Nums, label: string, step = 1) => {
    const [min, max] = limitsOf(k);
    return (
      <label key={k} className="block py-1">
        <span className="flex justify-between">{label}<span className="text-white/60">{p[k]}</span></span>
        <input type="range" min={min} max={max} step={step} value={p[k]} onChange={(e) => look({ [k]: Number(e.target.value) })} className="slider mt-1.5 w-full" />
      </label>
    );
  };
  return (
    <div className="flex flex-col gap-3 text-[13px]">
      <div className={`relative h-28 overflow-hidden rounded-2xl bg-[linear-gradient(180deg,#5b7894,#b8c4c9_55%,#5f6a58_56%,#3b4337)] ${p.on ? '' : 'opacity-50'}`}><Crosshair p={p} /></div>
      <Card>{flag('on', tr('Usa il mio mirino'), false)}</Card>
      <Card title={tr('Forme pronte')}>
        <div className="grid grid-cols-4 gap-2">
          {PRESETS.map(([name, shape]) => (
            <button key={name} title={name} aria-label={name} onClick={() => { uiSound.select(); look(shape); }} className="relative h-12 overflow-hidden rounded-xl bg-black/40 hover:bg-black/60"><Crosshair p={{ ...BASE, ...shape }} /></button>
          ))}
        </div>
      </Card>
      <Card title={tr('Colori')}>
        <div className="grid grid-cols-8 gap-1.5">
          {COLORS.map((c) => <button key={c} aria-label={c} aria-pressed={p.color === c} onClick={() => { uiSound.select(); look({ color: c }); }} className={`h-6 rounded-full border-2 ${p.color === c ? 'border-white' : 'border-transparent'}`} style={{ background: c }} />)}
        </div>
        {flag('enemy', tr('Cambia sul nemico'))}
        {range('opacity', tr('Opacità'), 0.05)}
      </Card>
      <Card title={tr('Forma')}>{flag('lines', tr('Linee'))}{flag('dot', tr('Punto'))}{flag('circle', tr('Cerchio'))}{flag('outline', tr('Bordo nero'))}</Card>
      <Card title={tr('Misure')}>{range('length', tr('Lunghezza'))}{range('thickness', tr('Spessore'))}{range('gap', tr('Distanza dal centro'))}{p.dot && range('dotSize', tr('Punto'))}{p.circle && range('circleSize', tr('Cerchio'))}{range('recoil', tr('Si allarga sparando'), 0.5)}</Card>
      <Card title={tr('Quando si vede')}>{flag('always', tr('Visibile anche senza mirare'), false)}{flag('fists', tr('Visibile a mani nude'), false)}{flag('car', tr('Visibile in auto'), false)}</Card>
      <Card title={tr('Reticolo dei fucili di precisione')}>
        <div className="grid grid-cols-5 gap-1.5">
          {RETICLES.map(([id, name]) => (
            <button key={id} title={name} aria-label={name} aria-pressed={p.reticle === id} onClick={() => { uiSound.select(); edit({ reticle: id }); }} className={`rounded-lg border-2 ${p.reticle === id ? 'border-white' : 'border-transparent'}`}><svg viewBox="55 55 90 90" className="w-full rounded-md bg-[#aeb9bd]"><Reticle id={id} /></svg></button>
          ))}
        </div>
      </Card>
      <button onClick={() => openMenu('mirino')} className="flex items-center justify-center gap-2 rounded-2xl bg-white/10 py-3 hover:bg-white/20"><Maximize2 size={15} /> {tr('Editor completo')}</button>
      <button onClick={() => { uiSound.click(); edit({ ...BASE, on: p.on }); }} className="flex items-center justify-center gap-2 rounded-2xl bg-white/10 py-3 hover:bg-white/20"><RotateCcw size={15} /> {tr('Ripristina')}</button>
    </div>
  );
}

const Card = ({ title, children }: { title?: string; children: ReactNode }) => (
  <section className="rounded-2xl bg-white/10 px-3.5 py-2.5">{title && <h3 className="mb-2 text-[11px] font-semibold text-white/60">{title}</h3>}{children}</section>
);
