import { useEffect, useRef } from 'react';
import { tr } from '../../lib/i18n';
import { engine, statusOf, useRadio } from './store';

const TICKS = 12, REM_HEIGHT = 5.2;

/** La scala della sintonia è anche lo spettro: le tacche si alzano con la musica che si sente davvero. */
export function Dial() {
  const ref = useRef<HTMLCanvasElement>(null);
  useEffect(() => {
    const canvas = ref.current!, g = canvas.getContext('2d')!, bins = new Uint8Array(128);
    let frame = 0, rise = 0, at = -1;
    const draw = () => {
      frame = requestAnimationFrame(draw);
      const s = useRadio.getState();
      const names = [tr('Spenta'), ...s.stations.map((x) => x.nome)];
      const index = s.stations.findIndex((x) => x.id === s.selected) + 1;
      const color = s.stations[index - 1]?.colore ?? '#a3acb7';
      at = at < 0 ? index : at + (index - at) * 0.22;
      const ratio = window.devicePixelRatio || 1, w = canvas.clientWidth, h = canvas.clientHeight;
      if (canvas.width !== Math.round(w * ratio) || canvas.height !== Math.round(h * ratio)) { canvas.width = Math.round(w * ratio); canvas.height = Math.round(h * ratio); }
      g.setTransform(ratio, 0, 0, ratio, 0, 0);
      g.clearRect(0, 0, w, h);
      const rem = h / REM_HEIGHT, gap = rem * 13, step = gap / TICKS, base = h - rem * 1.6;
      rise += ((engine.spectrum(bins) && statusOf(s).live ? 1 : 0) - rise) * 0.12;
      const first = Math.max(0, Math.floor((at - w / 2 / gap) * TICKS)), last = Math.min((names.length - 1) * TICKS, Math.ceil((at + w / 2 / gap) * TICKS));
      for (let i = first; i <= last; i++) {
        const x = w / 2 + (i / TICKS - at) * gap, far = Math.min(1, Math.abs(x - w / 2) / (w / 2)), main = i % TICKS === 0;
        const level = bins[Math.min(127, 2 + Math.floor(far * 70))] / 255; // i bassi al centro, gli acuti ai lati
        const tall = rem * (main ? 0.95 : 0.45) + rem * 2.3 * level ** 1.7 * rise;
        g.globalAlpha = (1 - far) ** 0.8 * (main ? 1 : 0.62);
        g.fillStyle = far < 0.42 && rise > 0.05 ? color : '#c9d0d8';
        g.fillRect(x - step * 0.13, base - tall, Math.max(1, step * 0.26), tall);
      }
      g.textAlign = 'center';
      g.fillStyle = '#f1f3f5';
      g.font = `500 ${rem * 0.86}px 'Inter Variable', sans-serif`;
      names.forEach((name, i) => {
        const x = w / 2 + (i - at) * gap, far = Math.abs(x - w / 2) / (w / 2);
        if (far > 1.15) return;
        g.globalAlpha = Math.max(0, Math.min(1, Math.abs(i - at) * 1.6 - 0.3)) * Math.max(0, 0.85 - far * 0.55);
        g.fillText(name, x, h - rem * 0.25);
      });
      g.globalAlpha = 1;
      g.fillStyle = color;
      g.fillRect(w / 2 - rem * 0.07, 0, rem * 0.14, base + rem * 0.35);
    };
    draw();
    return () => cancelAnimationFrame(frame);
  }, []);
  return <canvas ref={ref} className="block w-full" style={{ height: `${REM_HEIGHT}rem` }} aria-hidden="true" />;
}
