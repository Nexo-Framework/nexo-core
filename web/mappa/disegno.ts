// Disegno del fondo: satellite o mappa nostra, strade, aree, nomi e codici. Coordinate del gioco in metri, y verso nord.
// EN: draws the base layer; game coordinates in metres, y pointing north.
import terra from './dati/terra.json';
import strade from './dati/strade.json';
import postali from './dati/postali.json';
import zone from './dati/zone.json';
import { NOMI, STRADE, TEMI, type Scelte, type Tema } from './stili';

export interface Vista { x: number; y: number; zoom: number }
export interface Cerchio { n: string; x: number; y: number; r: number; c: string; nota?: string }
export interface Linea { n: string; c: string; p: number[]; chiusa?: boolean }
export interface Area { n: string; c: string; p: number[] }
export interface Forme { cerchi: Cerchio[]; linee: Linea[]; aree: Area[] }

type Riga = { p: Path2D; b: [number, number, number, number] };
function riga(d: number[], assolute = false): Riga {
  const p = new Path2D();
  const b: Riga['b'] = [Infinity, Infinity, -Infinity, -Infinity];
  let x = 0;
  let y = 0;
  for (let i = 0; i < d.length; i += 2) {
    x = assolute ? d[i] : x + d[i];
    y = assolute ? d[i + 1] : y + d[i + 1];
    if (i) p.lineTo(x, y);
    else p.moveTo(x, y);
    b[0] = Math.min(b[0], x); b[1] = Math.min(b[1], y); b[2] = Math.max(b[2], x); b[3] = Math.max(b[3], y);
  }
  return { p, b };
}
const STRATI = ['terra', 'sabbia', 'verde', 'ombra', 'citta'] as const;
const suolo = STRATI.map((id) => {
  const tutto = new Path2D();
  for (const d of (terra as Record<string, number[][]>)[id]) { const r = riga(d); r.p.closePath(); tutto.addPath(r.p); }
  return { id, p: tutto };
});
const vie = (strade as number[][][]).map((g) => g.map((d) => riga(d)));

export interface Codice { n: number; x: number; y: number }
export const CODICI: Codice[] = [];
for (let i = 0; i < postali.length; i += 3) CODICI.push({ n: postali[i], x: postali[i + 1], y: postali[i + 2] });
export function codiceVicino(x: number, y: number): { n: number; metri: number } | null {
  let m = Infinity;
  let n = 0;
  for (const c of CODICI) { const d = (c.x - x) ** 2 + (c.y - y) ** 2; if (d < m) { m = d; n = c.n; } }
  return m < 1500 ** 2 ? { n, metri: Math.round(Math.sqrt(m)) } : null;
}

// Le stesse foto della minimappa: centro e meta' lato in metri. | EN: same photos as the minimap.
const FOTO = [
  { file: 'mondo', x: 450, y: 1950, meta: 6100 },
  { file: 'grove', x: 100, y: -1760, meta: 640 }, { file: 'legion', x: 195, y: -934, meta: 485 }, { file: 'sandy', x: 1735, y: 3420, meta: 640 },
];
const immagini: HTMLImageElement[] = [];
export function caricaFoto(pronta: () => void) {
  if (immagini.length) return;
  for (const f of FOTO) { const i = new Image(); i.onload = pronta; i.src = `./foto/${f.file}.webp`; immagini.push(i); }
}

type Riquadro = [number, number, number, number];
export function disegna(c: CanvasRenderingContext2D, w: number, h: number, v: Vista, s: Scelte, forme: Forme, en: boolean, spilli: { x: number; y: number }[] = []) {
  const tema: Tema = TEMI.find((t) => t.id === s.tema) ?? TEMI[0];
  const sat = s.base === 'satellite';
  const z = v.zoom;
  const px = (x: number) => w / 2 + (x - v.x) * z;
  const py = (y: number) => h / 2 - (y - v.y) * z;
  const vede = (b: Riquadro) => b[0] <= v.x + w / 2 / z && b[2] >= v.x - w / 2 / z && b[1] <= v.y + h / 2 / z && b[3] >= v.y - h / 2 / z;

  c.fillStyle = sat ? '#143d6b' : tema.mare;
  c.fillRect(0, 0, w, h);
  if (sat) {
    c.imageSmoothingQuality = 'high';
    FOTO.forEach((f, i) => { const im = immagini[i]; if (im?.complete && im.naturalWidth && (i === 0 || z > 0.12)) c.drawImage(im, px(f.x - f.meta), py(f.y + f.meta), 2 * f.meta * z, 2 * f.meta * z); });
  }

  c.save();
  c.transform(z, 0, 0, -z, w / 2 - v.x * z, h / 2 + v.y * z);
  c.lineJoin = 'round';
  c.lineCap = 'round';
  if (!sat) {
    for (const strato of suolo) {
      c.fillStyle = tema[strato.id];
      if (strato.id === 'terra') { c.strokeStyle = tema.riva; c.lineWidth = Math.max(10, 2 / z); c.stroke(strato.p); }
      c.fill(strato.p, 'evenodd');
    }
  }
  for (let g = 2; g >= 0; g--) {
    const quale = s[STRADE[g].id];
    if (!quale || z < STRADE[g].da) continue;
    const st = STRADE[g].stili[quale - 1];
    const largo = Math.max(st.metri, st.minimo / z);
    const viste = vie[g].filter((r) => vede(r.b));
    if (st.bordo && (g === 0 || (z > 0.2 && !sat))) {
      const luce = g === 0 && quale === 2;
      c.strokeStyle = luce ? tema.strade[0] + '55' : tema.bordo;
      c.lineWidth = largo + (st.bordo * 2) / z;
      for (const r of viste) c.stroke(r.p);
    }
    c.globalAlpha = sat ? (g === 0 ? 0.75 : 0.4) : 1;
    c.setLineDash(st.tratto ?? []);
    c.strokeStyle = tema.strade[g];
    c.lineWidth = largo;
    for (const r of viste) c.stroke(r.p);
    c.setLineDash([]);
    c.globalAlpha = 1;
  }
  for (const a of forme.aree) {
    const r = riga(a.p, true);
    r.p.closePath();
    c.fillStyle = a.c + '33'; c.fill(r.p);
    c.strokeStyle = a.c; c.lineWidth = 2 / z; c.stroke(r.p);
  }
  for (const l of forme.linee) {
    const r = riga(l.p, true);
    if (l.chiusa) r.p.closePath();
    c.strokeStyle = '#000000aa'; c.lineWidth = Math.max(16, 7 / z); c.stroke(r.p);
    c.strokeStyle = l.c; c.lineWidth = Math.max(10, 3.5 / z); c.stroke(r.p);
  }
  for (const o of forme.cerchi) {
    c.beginPath(); c.arc(o.x, o.y, o.r, 0, Math.PI * 2);
    c.fillStyle = o.c + '40'; c.fill();
    c.strokeStyle = o.c; c.lineWidth = 2.5 / z; c.stroke();
  }
  c.restore();

  // Scritte: una non copre mai l'altra. | EN: labels never overlap.
  const presi: Riquadro[] = spilli.map((p) => [px(p.x) - 14, py(p.y) - 14, px(p.x) + 14, py(p.y) + 14]);
  c.textAlign = 'center';
  c.textBaseline = 'middle';
  c.lineJoin = 'round';
  const conSpazio = c as CanvasRenderingContext2D & { letterSpacing?: string };
  const scrivi = (t: string, x: number, y: number, font: string, misura: number, colore: string, alone: string, largo = 4, spazio = 0, targa = false, sempre = false) => {
    c.font = font;
    conSpazio.letterSpacing = `${spazio}px`;
    const m = c.measureText(t).width / 2 + 6;
    const q: Riquadro = [x - m, y - misura / 2 - 5, x + m, y + misura / 2 + 5];
    if (q[2] < 0 || q[0] > w || q[3] < 0 || q[1] > h || (!sempre && presi.some((p) => q[0] < p[2] && q[2] > p[0] && q[1] < p[3] && q[3] > p[1]))) return;
    presi.push(q);
    if (targa) { c.fillStyle = '#0f172ae6'; c.beginPath(); c.rect(q[0], q[1], q[2] - q[0], q[3] - q[1]); c.fill(); c.fillStyle = s.accento; c.fillRect(q[0], q[1], 3, q[3] - q[1]); }
    else if (alone !== 'transparent') { c.lineWidth = largo; c.strokeStyle = alone; c.strokeText(t, x, y); }
    c.fillStyle = colore;
    c.fillText(t, x, y);
  };
  const evidente = (t: string, x: number, y: number) => scrivi(t, x, y, "800 13px 'Plus Jakarta Sans Variable'", 13, '#ffffff', '#0b1220', 5, 0, false, true);
  for (const o of forme.cerchi) if (o.r * z > 9) evidente(o.nota ? `${o.n} · ${o.nota}` : o.n, px(o.x), py(o.y + o.r) - 11);
  for (const a of forme.aree) evidente(a.n, px((a.p[0] + a.p[4]) / 2), py(Math.max(a.p[1], a.p[3], a.p[5])) - 12);
  for (const l of forme.linee) if (l.n) evidente(l.n, px(l.p[0]), py(l.p[1]) - 26);
  if (s.postali && z > 0.13) {
    for (const p of CODICI) scrivi(String(p.n), px(p.x), py(p.y), "700 11px 'Rajdhani'", 9, sat ? '#fde68a' : tema.testo, sat ? '#000000' : tema.alone, 3);
  }
  if (s.nomi) {
    const n = NOMI[s.nomi - 1].s;
    const grado = z < 0.05 ? 0 : z < 0.1 ? 1 : z < 0.2 ? 2 : 3;
    const font = `${n.corsivo ? 'italic ' : ''}${n.peso} ${n.misura}px ${n.font.includes(',') ? n.font : `'${n.font}'`}`;
    for (const q of [...(zone as [string, string, number, number, number][])].sort((a, b) => a[4] - b[4])) {
      if (q[4] > grado) continue;
      const t = en ? q[0] : q[1];
      scrivi(n.alto ? t.toUpperCase() : t, px(q[2]), py(q[3]), font, n.misura, n.colore ?? (sat ? '#ffffff' : tema.testo), n.alone ?? (sat ? '#000000b0' : tema.alone), n.largo ?? 4, n.spazio, n.riga);
    }
  }
  conSpazio.letterSpacing = '0px';
}
