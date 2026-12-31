// Attrezzi usati da tutte le scene. Ogni scena dipende solo dal tempo t (secondi): se si ferma e riparte resta coerente.
export type C2 = CanvasRenderingContext2D;
export interface Quadro { c: C2; W: number; H: number; t: number; en: boolean; foto?: HTMLImageElement; logo: HTMLImageElement }

export const NAVY = '#0a1022', CORALLO = '#ff5a5f', TEAL = '#21c7c4', BIANCO = '#f7f8ff';
export const TAU = Math.PI * 2;
export const caso = (i: number) => { const v = Math.sin(i * 127.1 + 311.7) * 43758.5453; return v - Math.floor(v); };
export const fra = (v: number, a = 0, b = 1) => Math.min(b, Math.max(a, v));
export const mix = (a: number, b: number, k: number) => a + (b - a) * k;
export const dolce = (k: number) => { const v = fra(k); return v * v * (3 - 2 * v); };
export const resto = (a: number, b: number) => ((a % b) + b) % b;
export const alfa = (hex: string, a: number) => hex + Math.round(fra(a) * 255).toString(16).padStart(2, '0');
export const mescola = (a: string, b: string, k: number) => '#' + [1, 3, 5].map(i => Math.round(mix(parseInt(a.slice(i, i + 2), 16), parseInt(b.slice(i, i + 2), 16), fra(k))).toString(16).padStart(2, '0')).join('');

/** Alone di luce: disegnato una volta per colore e poi copiato, costa molto meno di shadowBlur. */
const aloni = new Map<string, HTMLCanvasElement>();
export function luce(c: C2, x: number, y: number, r: number, colore: string, a = 1, ry = r) {
  if (a <= 0 || r <= 0) return;
  let s = aloni.get(colore);
  if (!s) {
    s = document.createElement('canvas'); s.width = s.height = 128;
    const k = s.getContext('2d')!, g = k.createRadialGradient(64, 64, 0, 64, 64, 64);
    g.addColorStop(0, alfa(colore, 1)); g.addColorStop(.25, alfa(colore, .55)); g.addColorStop(.6, alfa(colore, .14)); g.addColorStop(1, alfa(colore, 0));
    k.fillStyle = g; k.fillRect(0, 0, 128, 128); aloni.set(colore, s);
  }
  const prima = c.globalCompositeOperation, pa = c.globalAlpha;
  c.globalCompositeOperation = 'lighter'; c.globalAlpha = pa * fra(a);
  c.drawImage(s, x - r, y - ry, r * 2, ry * 2);
  c.globalCompositeOperation = prima; c.globalAlpha = pa;
}
export function cielo(c: C2, W: number, y0: number, y1: number, ...colori: string[]) {
  const g = c.createLinearGradient(0, y0, 0, y1);
  colori.forEach((k, i) => g.addColorStop(i / (colori.length - 1), k));
  c.fillStyle = g; c.fillRect(0, y0, W, y1 - y0);
}
export function foto(q: Quadro, a: number, zoom = 1.12) {
  const { c, W, H, t } = q, f = q.foto;
  c.fillStyle = NAVY; c.fillRect(0, 0, W, H);
  if (!f || !f.width) return;
  const s = Math.max(W / f.width, H / f.height) * (zoom + Math.sin(t * .17) * .05), w = f.width * s, h = f.height * s;
  c.globalAlpha = a; c.drawImage(f, (W - w) / 2 + Math.sin(t * .11) * (w - W) * .3, (H - h) / 2, w, h); c.globalAlpha = 1;
}
export function linea(c: C2, colore: string, w: number, ...p: number[]) {
  c.strokeStyle = colore; c.lineWidth = w; c.beginPath(); c.moveTo(p[0], p[1]);
  for (let i = 2; i < p.length; i += 2) c.lineTo(p[i], p[i + 1]);
  c.stroke();
}
export function cerchio(c: C2, x: number, y: number, r: number) { c.beginPath(); c.arc(x, y, Math.max(0, r), 0, TAU); }
export function testo(c: C2, s: string, x: number, y: number, font: string, colore: string, al: CanvasTextAlign = 'left') {
  c.font = font; c.fillStyle = colore; c.textAlign = al; c.textBaseline = 'alphabetic'; c.fillText(s, x, y);
}
/** Gradiente del marchio, da teal a corallo. */
export function marchio(c: C2, x: number, w: number) { const g = c.createLinearGradient(x, 0, x + w, 0); g.addColorStop(0, TEAL); g.addColorStop(1, CORALLO); return g; }
export function saetta(c: C2, x0: number, y0: number, x1: number, y1: number, seme: number, colore: string, w: number, salto = 26) {
  const n = 12, nx = y1 - y0, ny = x0 - x1, l = Math.hypot(nx, ny) || 1, p: number[] = [];
  for (let i = 0; i <= n; i++) { const k = i / n, d = i && i < n ? (caso(seme + i * 3.7) - .5) * salto * 2 : 0; p.push(mix(x0, x1, k) + nx / l * d, mix(y0, y1, k) + ny / l * d); }
  c.lineJoin = 'round';
  linea(c, alfa(colore, .3), w * 4, ...p); linea(c, colore, w * 1.6, ...p); linea(c, BIANCO, w * .7, ...p);
}
