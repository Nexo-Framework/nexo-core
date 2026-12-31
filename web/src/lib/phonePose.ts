import { useSyncExternalStore } from 'react';

/**
 * Dove si disegna il telefono. Senza messaggi resta nel suo angolo; un altro script puo' chiedere, con
 * { action: 'phonePose', pose: 'wait' | 'hand' | 'model' | 'center', p?: number[8] }, di nasconderlo un attimo o di metterlo su quattro
 * punti dello schermo (alto a sinistra, poi in senso orario, in decimillesimi). Con 'model' il telefono lo disegna il gioco sul modello 3D
 * (pagina #telefono): qui i quattro punti servono solo a sapere dove cade il mouse.
 */
export type PhonePose = 'center' | 'wait' | 'hand' | 'model';
export const PHONE_W = 308;
export const PHONE_H = 640;
const WAIT_MAX_MS = 5000; // chi ha chiesto di aspettare non risponde: il telefono si mostra comunque

let pose: PhonePose = 'center';
let points: number[] | null = null;
let panel: HTMLElement | null = null;
let timer = 0;
const listeners = new Set<() => void>();

function set(next: PhonePose): void {
  window.clearTimeout(timer);
  if (next === 'wait') timer = window.setTimeout(() => setPhonePose({ pose: 'center' }), WAIT_MAX_MS);
  if (next === pose) return;
  pose = next;
  listeners.forEach((l) => l());
}

export function setPhonePose(m: { pose?: unknown; p?: unknown }): void {
  const p = m.p;
  const ok = Array.isArray(p) && p.length === 8 && p.every((v) => Number.isFinite(v));
  points = ok && (m.pose === 'hand' || m.pose === 'model') ? (p as number[]) : null;
  set(m.pose === 'model' ? 'model' : points ? 'hand' : m.pose === 'wait' ? 'wait' : 'center');
  draw();
}

export const phonePose = (): PhonePose => pose;
export const usePhonePose = (): PhonePose => useSyncExternalStore((l) => { listeners.add(l); return () => listeners.delete(l); }, () => pose);

export function setPhonePanel(el: HTMLElement | null): void {
  panel = el;
  draw();
}

/** Fuori da React: camminando arriva anche trenta volte al secondo. */
function draw(): void {
  if (panel) panel.style.transform = points ? toMatrix(points.map((v, i) => (v / 10000) * (i % 2 ? window.innerHeight : window.innerWidth))) : '';
}

/** Trasformazione prospettica dal quadrato 0-1 ai quattro angoli, per colonne. */
function project([x0, y0, x1, y1, x2, y2, x3, y3]: number[]): number[] | null {
  const dx1 = x1 - x2, dx2 = x3 - x2, sx = x0 - x1 + x2 - x3;
  const dy1 = y1 - y2, dy2 = y3 - y2, sy = y0 - y1 + y2 - y3;
  const det = dx1 * dy2 - dx2 * dy1;
  if (Math.abs(det) < 1e-6) return null;
  const g = (sx * dy2 - dx2 * sy) / det, h = (dx1 * sy - sx * dy1) / det;
  return [x1 - x0 + g * x1, y1 - y0 + g * y1, g, x3 - x0 + h * x3, y3 - y0 + h * y3, h, x0, y0];
}

/** Dal mouse allo schermo del telefono sul modello: quote 0-1, fuori da li' non e' sul telefono. null = posizione non nota. */
export function phonePoint(clientX: number, clientY: number): [number, number] | null {
  const m = points && project(points.map((v, i) => (v / 10000) * (i % 2 ? window.innerHeight : window.innerWidth)));
  if (!m) return null;
  const [a, d, g, b, e, h, c, f] = m;
  // u * (a - g x) + v * (b - h x) = x - c, e lo stesso per y
  const p = a - g * clientX, q = b - h * clientX, r = d - g * clientY, s = e - h * clientY, det = p * s - q * r;
  if (Math.abs(det) < 1e-6) return null;
  const x = clientX - c, y = clientY - f;
  return [(x * s - q * y) / det, (p * y - x * r) / det];
}

/** Trasformazione CSS dal rettangolo del telefono ai quattro angoli. */
function toMatrix(corners: number[]): string {
  const c = project(corners);
  if (!c) return 'scale(0)';
  const m = [c[0] / PHONE_W, c[1] / PHONE_W, 0, c[2] / PHONE_W, c[3] / PHONE_H, c[4] / PHONE_H, 0, c[5] / PHONE_H, 0, 0, 1, 0, c[6], c[7], 0, 1];
  return `matrix3d(${m.map((v) => v.toFixed(8)).join(',')})`;
}
