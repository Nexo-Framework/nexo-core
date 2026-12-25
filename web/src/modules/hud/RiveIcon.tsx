import { Apple, Droplets, Heart, Shield } from 'lucide-react';
import { useEffect, useImperativeHandle, useRef, useState, type Ref } from 'react';
import type { Rive } from '@rive-app/canvas-lite';
import wasmUrl from '@rive-app/canvas-lite/rive.wasm?url';
import file from '../../assets/icone.riv?inline';
import { pref } from '../../lib/prefs';

export type IconName = 'cuore' | 'scudo' | 'cibo' | 'acqua';
export interface IconHandle { level(v: number): void; hit(): void; gain(): void }

const PLAIN = { cuore: [Heart, 'text-rose-400'], scudo: [Shield, 'text-sky-400'], cibo: [Apple, 'text-amber-400'], acqua: [Droplets, 'text-cyan-400'] } as const;
const REST_MS = 1600;

let runtime: Promise<typeof import('@rive-app/canvas-lite')> | null = null;
const load = () => (runtime ??= import('@rive-app/canvas-lite').then((m) => {
  m.RuntimeLoader.setWasmUrl(wasmUrl);
  // Avvisi per chi usa il vecchio metodo degli ingressi: qui va bene, il file e' nostro.
  (m.Rive as unknown as { suppressDeprecationWarnings: string[] }).suppressDeprecationWarnings = ['state-machine-inputs', 'state-machines-param'];
  return m;
}));
const bytes = () => Uint8Array.from(atob(file.slice(file.indexOf(',') + 1)), (c) => c.charCodeAt(0)).buffer;

/**
 * Icona animata con Rive (disegno e movimenti: web/rive/build.mjs).
 * Quando non succede niente l'animazione si ferma davvero, quindi a riposo non costa nulla.
 * Se Rive non parte, o se il giocatore spegne le icone animate, resta un'icona semplice.
 */
export function RiveIcon({ name, size, ref }: { name: IconName; size: number; ref: Ref<IconHandle> }) {
  const canvas = useRef<HTMLCanvasElement>(null);
  const live = useRef<{ rive: Rive; level: { value: number | boolean }; hit: { fire(): void }; gain: { fire(): void } } | null>(null);
  const value = useRef(100);
  const rest = useRef(0);
  const [plain, setPlain] = useState(!pref('icons'));
  const [low, setLow] = useState(false);

  const wake = () => {
    const l = live.current;
    if (!l) return;
    l.rive.play();
    clearTimeout(rest.current);
    if (value.current > 50) rest.current = window.setTimeout(() => l.rive.pause(), REST_MS);
  };

  useImperativeHandle(ref, () => ({
    level(v) {
      value.current = v;
      setLow(v <= 25);
      if (live.current) live.current.level.value = v;
      wake();
    },
    hit() { live.current?.hit.fire(); wake(); },
    gain() { live.current?.gain.fire(); wake(); },
  }), []);

  useEffect(() => {
    const on = () => setPlain(!pref('icons'));
    window.addEventListener('nexo-prefs', on);
    return () => window.removeEventListener('nexo-prefs', on);
  }, []);

  useEffect(() => {
    if (plain) return;
    let dead = false;
    let rive: Rive | undefined;
    // Se il motore non si carica non sempre avvisa: dopo un po' si passa all'icona semplice.
    const late = window.setTimeout(() => { if (!live.current) setPlain(true); }, 8000);
    load().then((m) => {
      if (dead || !canvas.current) return;
      rive = new m.Rive({
        buffer: bytes(), canvas: canvas.current, artboard: name, stateMachines: 'hud', autoplay: true,
        onLoad: () => {
          if (dead) return;
          rive!.resizeDrawingSurfaceToCanvas(Math.min(2, devicePixelRatio * 1.25));
          const get = (n: string) => rive!.stateMachineInputs('hud')!.find((i) => i.name === n)!;
          live.current = { rive: rive!, level: get('livello'), hit: get('colpo'), gain: get('guadagno') };
          live.current.level.value = value.current;
          wake();
        },
        onLoadError: () => setPlain(true),
      });
    }).catch(() => setPlain(true));
    return () => {
      dead = true;
      clearTimeout(late);
      clearTimeout(rest.current);
      live.current = null;
      rive?.cleanup();
    };
  }, [plain, name]);

  const [Icon, tone] = PLAIN[name];
  if (plain) return <span className={`flex items-center justify-center ${tone} ${low ? 'hud-critical' : ''}`} style={{ width: size, height: size }}><Icon size={size * 0.6} className="fill-current" /></span>;
  return <canvas ref={canvas} style={{ width: size, height: size }} />;
}
