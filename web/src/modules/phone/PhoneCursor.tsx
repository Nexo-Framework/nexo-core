import { useEffect } from 'react';
import { usePad } from '../../store/pad';
import './phoneCursor.css';

const SIZE = 32; // oltre 32 Chromium rimette la freccia vicino ai bordi
const TIP_X = 9, TIP_Y = 3; // la punta dell'indice: e' li' che si clicca
const HAND = 'M15 3a3.6 3.6 0 0 1 3.6 3.6V20a3.3 3.3 0 0 1 6.3-.6 3.3 3.3 0 0 1 5.7 1.2 3.2 3.2 0 0 1 5.4 2.4v8.6C36 39.7 31 45 23.6 45c-5.4 0-8.4-2.2-10.9-6.2L5.9 28.2a3.2 3.2 0 0 1 5-3.9l.5.6V6.6A3.6 3.6 0 0 1 15 3Z';
const FINGERS = 'M18.6 20v6M24.9 20.5V26M30.6 21.5V26.5';

/** Manina con il colore del tema, come valore CSS. Se l'immagine non va resta la manina di Windows, mai la freccia. */
function handCursor(accent: string, pressed: boolean): string {
  const canvas = document.createElement('canvas');
  canvas.width = canvas.height = SIZE;
  const g = canvas.getContext('2d');
  if (!g) return 'pointer';
  const scale = pressed ? 0.54 : 0.6;
  g.translate(TIP_X, TIP_Y);
  g.rotate(((pressed ? -20 : -12) * Math.PI) / 180);
  g.scale(scale, scale);
  g.translate(-15, -3);
  const hand = new Path2D(HAND);
  const fill = g.createLinearGradient(8, 3, 28, 45);
  fill.addColorStop(0, '#ffffff');
  fill.addColorStop(0.55, '#dff3ff');
  fill.addColorStop(1, '#7cc7f5');
  g.lineJoin = g.lineCap = 'round';
  g.shadowColor = accent;
  g.shadowBlur = pressed ? 5 : 3;
  g.strokeStyle = '#06131f';
  g.lineWidth = 3;
  g.stroke(hand);
  g.shadowBlur = 0;
  g.fillStyle = fill;
  g.fill(hand);
  g.strokeStyle = 'rgba(11, 58, 87, 0.6)';
  g.lineWidth = 2;
  g.stroke(new Path2D(FINGERS));
  g.strokeStyle = accent;
  g.lineWidth = 3;
  g.stroke(new Path2D('M15 8v9'));
  return `url(${canvas.toDataURL()}) ${TIP_X} ${TIP_Y}, pointer`;
}

/** Manina al posto della freccia, con il telefono aperto. */
export function PhoneCursor() {
  const pad = usePad((s) => s.active);
  useEffect(() => {
    if (pad) return; // col controller c'e' gia' il suo riquadro
    const root = document.documentElement;
    const accent = getComputedStyle(root).getPropertyValue('--accent-primary').trim() || '#38bdf8';
    const open = handCursor(accent, false), pressed = handCursor(accent, true);
    const show = (cursor: string) => root.style.setProperty('--phone-cursor', cursor);
    const down = (e: MouseEvent) => {
      if (e.button !== 0) return;
      show(pressed);
      const wave = document.createElement('i');
      wave.className = 'phone-wave';
      wave.style.left = `${e.clientX}px`;
      wave.style.top = `${e.clientY}px`;
      wave.onanimationend = () => wave.remove();
      document.body.append(wave);
    };
    const up = () => show(open);
    show(open);
    root.classList.add('has-phone-cursor');
    window.addEventListener('mousedown', down, true);
    window.addEventListener('mouseup', up, true);
    return () => {
      root.classList.remove('has-phone-cursor');
      root.style.removeProperty('--phone-cursor');
      window.removeEventListener('mousedown', down, true);
      window.removeEventListener('mouseup', up, true);
    };
  }, [pad]);
  return null;
}
