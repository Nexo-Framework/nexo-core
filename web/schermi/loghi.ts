// I loghi Nexo 6 della mappa: stesso marchio, dieci animazioni diverse. Le due dei cabinati delle moto sono in ui/schermi.js.
import { BIANCO, CORALLO, NAVY, TAU, TEAL, alfa, caso, cerchio, dolce, fra, linea, luce, marchio, mescola, mix, resto, testo, type C2, type Quadro } from './comune';

const LETTERE = [[0, 180], [213, 122], [344, 183], [536, 185], [763, 137]]; // x e larghezza di N E X O 6 dentro nexo6.png (900x179)
const f = (px: number) => `700 ${px}px 'Chakra Petch'`;
function lettera(q: Quadro, i: number, x: number, y: number, s: number, a = 1) { const [lx, lw] = LETTERE[i]; q.c.globalAlpha = a; q.c.drawImage(q.logo, lx, 0, lw, 179, x + lx * s, y, lw * s, 179 * s); q.c.globalAlpha = 1; }
function logo(q: Quadro, w: number, cx = q.W / 2, cy = q.H / 2) { const h = w * 179 / 900; q.c.drawImage(q.logo, cx - w / 2, cy - h / 2, w, h); }
const ombre = new Map<string, HTMLCanvasElement>();
/** Il logo tutto di un colore, per aloni e maschere. */
function sagoma(q: Quadro, col: string) { let s = ombre.get(col); if (!s) { s = document.createElement('canvas'); s.width = 900; s.height = 179; const k = s.getContext('2d')!; k.drawImage(q.logo, 0, 0, 900, 179); k.globalCompositeOperation = 'source-in'; k.fillStyle = col; k.fillRect(0, 0, 900, 179); ombre.set(col, s); } return s; }
function motto(q: Quadro, s: string, y: number, px: number, col = BIANCO, sp = px * .22) { const { c, W } = q; c.letterSpacing = sp + 'px'; testo(c, s, W / 2 + sp / 2, y, f(px), col, 'center'); c.letterSpacing = '0px'; }
const MOTTO = ['TUTTO SI COLLEGA.', 'EVERYTHING CONNECTS.'], RIGA = ['SERVER RP E MULTIGIOCO', 'RP AND MULTIGAME SERVER'];

// Facciata: tubi al neon che si accendono una lettera alla volta
function insegna(q: Quadro) {
  const { c, W, H, t } = q, T = t % 14, s = .96, x = (W - 900 * s) / 2, y = 74; c.fillStyle = '#070b18'; c.fillRect(0, 0, W, H);
  c.fillStyle = 'rgba(255,255,255,.035)'; for (let r = 0; r < 12; r++) for (let i = -1; i < 14; i++) c.fillRect(i * 80 + (r % 2) * 40 + 2, r * 38 + 2, 76, 34);
  for (let i = 0; i < 5; i++) { const n = T - .35 - i * .42, on = n < 0 ? 0 : n < .55 ? (caso(Math.floor(n * 24) + i * 9) > .45 ? 1 : .12) : i === 2 && T > 8 && T < 8.7 && caso(Math.floor(T * 22)) > .5 ? .3 : 1; const [lx, lw] = LETTERE[i], cx = x + (lx + lw / 2) * s; lettera(q, i, x, y, s, .13 + on * .87); luce(c, cx, y + 86, 190, i === 4 ? CORALLO : '#8fb4ff', on * (.5 + Math.sin(t * 2 + i) * .06), 170); }
  const k = dolce((T - 2.6) / .8); c.fillStyle = marchio(c, 60, W - 120); c.fillRect(W / 2 - (W / 2 - 60) * k, 292, (W - 120) * k, 9); if (k) { luce(c, W / 2 - (W / 2 - 60) * k, 296, 70, TEAL, .9); luce(c, W / 2 + (W / 2 - 60) * k, 296, 70, CORALLO, .9); }
  const m = MOTTO[q.en ? 1 : 0]; const n = Math.floor(fra((T - 3.2) / 1.4) * m.length); motto(q, m.slice(0, n) + (n < m.length && n ? '_' : ''), 372, 50);
  const per = 2 * (W + H - 40); for (let i = 0; i < 74; i++) { let d = i / 74 * per; const a = W - 20, b = H - 20; let px, py; if (d < a) [px, py] = [10 + d, 10]; else if ((d -= a) < b) [px, py] = [W - 10, 10 + d]; else if ((d -= b) < a) [px, py] = [W - 10 - d, H - 10]; else [px, py] = [10, H - 10 - (d - a)]; const on = resto(i - Math.floor(t * 9), 6) < 2, col = mescola(TEAL, CORALLO, px / W); c.fillStyle = on ? col : 'rgba(255,255,255,.14)'; cerchio(c, px, py, 5); c.fill(); if (on) luce(c, px, py, 24, col, .8); }
}
// Sala, targa grande: tramonto con griglia che corre e riflesso che passa sul logo
function grande(q: Quadro) {
  const { c, W, H, t } = q, oz = H * .62; let g = c.createLinearGradient(0, 0, 0, oz); g.addColorStop(0, '#080c1e'); g.addColorStop(.7, '#3a1640'); g.addColorStop(1, '#b03a5a'); c.fillStyle = g; c.fillRect(0, 0, W, oz);
  for (let i = 0; i < 50; i++) { c.fillStyle = alfa(BIANCO, .3 + .6 * Math.abs(Math.sin(t + i))); c.fillRect(caso(i) * W, caso(i + 60) * oz * .6, 2.5, 2.5); }
  c.save(); c.beginPath(); c.rect(0, 0, W, oz); c.clip(); luce(c, W / 2, oz - 30, 330, CORALLO, .7); g = c.createLinearGradient(0, oz - 210, 0, oz); g.addColorStop(0, '#ffcf6a'); g.addColorStop(1, CORALLO); c.fillStyle = g; cerchio(c, W / 2, oz - 30, 172); c.fill(); c.fillStyle = '#4a1a40'; for (let i = 0; i < 7; i++) { const y = oz - resto(i * 24 - t * 13, 168); c.fillRect(W / 2 - 180, y, 360, 2 + (y - oz + 168) / 168 * 9); } c.restore();
  c.fillStyle = '#0a0a20'; c.fillRect(0, oz, W, H - oz); c.strokeStyle = TEAL; c.lineWidth = 2; c.beginPath(); for (let i = -22; i <= 22; i++) { c.moveTo(W / 2 + i * 30, oz); c.lineTo(W / 2 + i * 150, H); } for (let i = 0; i < 10; i++) { const k = resto(i + t * 1.5, 10) / 10; c.moveTo(0, oz + k * k * (H - oz)); c.lineTo(W, oz + k * k * (H - oz)); } c.stroke();
  const w = 830, h = w * 179 / 900, x = (W - w) / 2, y = 116 + Math.sin(t * 1.1) * 5; for (let i = 9; i > 0; i--) c.drawImage(sagoma(q, mescola('#0a1022', '#5a2a5a', i / 12)), x + i * 1.2, y + i * 1.6, w, h); c.drawImage(q.logo, x, y, w, h);
  const p = resto(t, 4) / 1.3; if (p < 1) { const s = document.createElement('canvas'); s.width = 900; s.height = 179; const k = s.getContext('2d')!; k.drawImage(sagoma(q, '#ffffff'), 0, 0); k.globalCompositeOperation = 'source-in'; const l = k.createLinearGradient(p * 1100 - 180, 0, p * 1100, 60); l.addColorStop(0, 'rgba(33,199,196,0)'); l.addColorStop(.5, 'rgba(33,199,196,.95)'); l.addColorStop(1, 'rgba(33,199,196,0)'); k.fillStyle = l; k.fillRect(0, 0, 900, 179); c.drawImage(s, x, y, w, h); }
  motto(q, MOTTO[q.en ? 1 : 0], H - 48, 50);
}
// Sala, targa 1: le lettere si riempiono d'acqua teal
function sala1(q: Quadro) {
  const { c, W, H, t } = q, w = 570, h = w * 179 / 900, x = (W - w) / 2, y = 52; c.fillStyle = NAVY; c.fillRect(0, 0, W, H); luce(c, W / 2, H, 420, '#0f6a78', .7, 190);
  for (let i = 0; i < 18; i++) { const k = resto(caso(i) + t * .12 * (1 + caso(i + 3)), 1); c.strokeStyle = alfa(TEAL, (1 - k) * .6); c.lineWidth = 2; cerchio(c, caso(i + 9) * W + Math.sin(t + i) * 8, H - k * H, 3 + caso(i + 5) * 8); c.stroke(); }
  c.globalAlpha = .25; c.drawImage(q.logo, x, y, w, h); c.globalAlpha = 1; const liv = .5 - .5 * Math.cos(fra(resto(t, 9) / 7) * TAU * .5), top = y + h + 8 - liv * (h + 26);
  const riempi = (d: number, img: CanvasImageSource, a: number) => { c.save(); c.beginPath(); c.moveTo(0, H); for (let i = 0; i <= W; i += 10) c.lineTo(i, top + d + Math.sin(i * .022 + t * 3 + d) * 7 + Math.sin(i * .05 - t * 2) * 3); c.lineTo(W, H); c.clip(); c.globalAlpha = a; c.drawImage(img, x, y, w, h); c.restore(); }; riempi(-9, sagoma(q, TEAL), .8); riempi(3, q.logo, 1);
  c.fillStyle = marchio(c, x, w); c.fillRect(x, 188, w, 5); motto(q, MOTTO[q.en ? 1 : 0], 240, 33);
}
// Sala, targa 2: scintille che si riuniscono e formano il logo
let punti: number[][] | undefined;
function sala2(q: Quadro) {
  const { c, W, H, t } = q; if (!punti) { const s = document.createElement('canvas'); s.width = 180; s.height = 36; const k = s.getContext('2d')!; k.drawImage(q.logo, 0, 0, 180, 36); const d = k.getImageData(0, 0, 180, 36).data; punti = []; for (let y = 0; y < 36; y += 1) for (let x = 0; x < 180; x += 2) if (d[(y * 180 + x) * 4 + 3] > 130) punti.push([x / 180, y / 36, x > 150 ? 1 : 0]); }
  c.fillStyle = '#0c0a1a'; c.fillRect(0, 0, W, H); luce(c, W * (.5 + Math.sin(t * .5) * .3), H * .4, 330, '#5a2a7a', .55); const w = 570, h = w * 179 / 900, x = (W - w) / 2, y = 48, T = resto(t, 9), e = T < 2.4 ? 1 - dolce(T / 2.4) : T > 7.6 ? dolce((T - 7.6) / 1.4) : 0, fuori = T > 7.6;
  if (e > .001) { for (let b = 0; b < 2; b++) { c.fillStyle = b ? CORALLO : BIANCO; punti.forEach(([u, v, r], i) => { if (r !== b) return; const a = caso(i) * TAU + e * 2.4 * (fuori ? 1 : -1), d = e * (120 + caso(i + 7) * 420); c.fillRect(x + u * w + Math.cos(a) * d, y + v * h + Math.sin(a) * d * .5, 4.6, 3.4); }); } }
  const pieno = fra(1 - e * 9); if (pieno) { c.globalAlpha = pieno; c.drawImage(q.logo, x, y, w, h); c.globalAlpha = 1; const u = T - 2.4; if (u > -.1 && u < .7) luce(c, W / 2, y + h / 2, 430 * (.5 + u), '#ffffff', (.7 - u) * .8, 130); }
  for (let i = 0; i < 24; i++) { const k = resto(caso(i) + t * .2, 1); luce(c, caso(i + 3) * W, H - k * H, 9, i % 2 ? CORALLO : TEAL, Math.sin(k * Math.PI)); } c.fillStyle = marchio(c, x, w); c.fillRect(x, 186, w, 5); motto(q, RIGA[q.en ? 1 : 0], 238, 30);
}
// Porta sinistra: ologramma con linee di scansione
function porta1(q: Quadro) {
  const { c, W, H, t } = q; c.fillStyle = '#03141a'; c.fillRect(0, 0, W, H); luce(c, W / 2, H + 20, 360, TEAL, .6, 220); const w = 450, h = w * 179 / 900, x = (W - w) / 2, y = 48, salto = caso(Math.floor(t * 9)) > .9 ? 9 : 0;
  c.globalAlpha = .5; c.drawImage(sagoma(q, TEAL), x - 5 - salto, y, w, h); c.drawImage(sagoma(q, CORALLO), x + 5 + salto, y, w, h); c.globalAlpha = .9 + Math.sin(t * 24) * .08; c.drawImage(q.logo, x, y, w, h); c.globalAlpha = 1;
  c.fillStyle = 'rgba(2,14,20,.4)'; for (let i = resto(t * 14, 6) - 6; i < H; i += 6) c.fillRect(0, i, W, 2.2); const b = resto(t * 95, H + 90) - 45, g = c.createLinearGradient(0, b - 34, 0, b + 4); g.addColorStop(0, 'rgba(33,199,196,0)'); g.addColorStop(1, 'rgba(120,255,250,.6)'); c.fillStyle = g; c.fillRect(0, b - 34, W, 38);
  c.strokeStyle = TEAL; c.lineWidth = 4; for (const [a, d, s, v] of [[14, 14, 1, 1], [W - 14, 14, -1, 1], [14, H - 14, 1, -1], [W - 14, H - 14, -1, -1]]) { c.beginPath(); c.moveTo(a + 30 * s, d); c.lineTo(a, d); c.lineTo(a, d + 30 * v); c.stroke(); } motto(q, q.en ? 'WELCOME' : 'BENVENUTO', 186, 32, '#9ffaf6', 13);
}
// Porta destra: equalizzatore a ritmo
function porta2(q: Quadro) {
  const { c, W, H, t } = q; c.fillStyle = '#160a18'; c.fillRect(0, 0, W, H); const colpo = Math.exp(-(t % .5) * 7), n = 32, bw = W / n; for (let i = 0; i < n; i++) { const a = (.2 + .5 * Math.abs(Math.sin(t * 2.6 + i * .6) * Math.sin(t * 1.7 + i * 1.3)) + colpo * .25 * caso(i)) * H * .8, k = Math.floor(a / 12); for (let j = 0; j < k; j++) { c.fillStyle = alfa(mescola(TEAL, CORALLO, j / 14), .75); c.fillRect(i * bw + 2, H - 10 - j * 12, bw - 4, 8); } }
  c.fillStyle = 'rgba(22,10,24,.55)'; c.fillRect(0, 34, W, 126); const s = 1 + colpo * .05; luce(c, W / 2, 97, 280, CORALLO, colpo * .6, 90); logo(q, 440 * s, W / 2, 97);
}
// I due schermi del cabinato arcade sono PvP Squadre e PvP Mappe (pagina arcade in atlante.ts, vedi scene.ts).
// Manifesto esterno: rete che collega i giochi, modalita' che scorrono. L'avviso in fondo resta sempre.
const GIOCHI = ['FULL RP', 'SEMI RP', 'ARENA PVP', 'RUSH DISTRICT', 'GANG WAR', 'BATTLE ROYALE', 'ZOMBIE', 'DRIFT', 'MOTO SPRINT', 'MOTO CROSS'];
function manifesto(q: Quadro) {
  const { c, W, H, t, en } = q; let g = c.createLinearGradient(0, H, W, 0); g.addColorStop(0, '#0d4a55'); g.addColorStop(.45, NAVY); g.addColorStop(1, '#8a3040'); c.fillStyle = g; c.fillRect(0, 0, W, H);
  const p = Array.from({ length: 30 }, (_, i) => [resto(caso(i) * W + t * (8 + caso(i + 2) * 14), W + 60) - 30, caso(i + 40) * H * .95 + Math.sin(t * .7 + i) * 18]); for (let i = 0; i < p.length; i++) { for (let j = i + 1; j < p.length; j++) { const d = Math.hypot(p[i][0] - p[j][0], p[i][1] - p[j][1]); if (d < 165) { linea(c, alfa(i % 2 ? TEAL : CORALLO, (1 - d / 165) * .55), 2, ...p[i], ...p[j]); const u = resto(t * .6 + i * .3, 1); if (j % 3 === 0) luce(c, mix(p[i][0], p[j][0], u), mix(p[i][1], p[j][1], u), 11, BIANCO, 1 - d / 165); } } c.fillStyle = i % 2 ? TEAL : CORALLO; cerchio(c, p[i][0], p[i][1], 4); c.fill(); }
  c.save(); c.translate(W / 2, 205); c.strokeStyle = alfa(BIANCO, .3); c.lineWidth = 2; c.setLineDash([12, 12]); c.lineDashOffset = -t * 22; cerchio(c, 0, 0, 178); c.stroke(); c.setLineDash([]); c.rotate(t * .5); c.lineWidth = 6; c.strokeStyle = TEAL; c.beginPath(); c.arc(0, 0, 192, 0, 1.3); c.stroke(); c.strokeStyle = CORALLO; c.beginPath(); c.arc(0, 0, 192, Math.PI, Math.PI + 1.3); c.stroke(); c.restore();
  c.globalAlpha = .55; c.fillStyle = NAVY; c.fillRect(0, 128, W, 154); c.globalAlpha = 1; logo(q, 590 + Math.sin(t * 1.4) * 10, W / 2, 205); motto(q, MOTTO[en ? 1 : 0], 346, 36); c.fillStyle = marchio(c, 90, W - 180); c.fillRect(90, 372, W - 180, 5);
  const n = Math.floor(t / 1.8), e = fra((t % 1.8) / .35); c.save(); c.beginPath(); c.rect(0, 396, W, 116); c.clip(); const riga = (i: number, y: number) => { let s = GIOCHI[resto(i, GIOCHI.length)]; testo(c, s, W / 2, y, f(82), i % 2 ? TEAL : CORALLO, 'center'); }; riga(n - 1, 482 - dolce(e) * 116); riga(n, 598 - dolce(e) * 116); c.restore();
  for (let k = 0; k < 3; k++) { c.strokeStyle = alfa([TEAL, CORALLO, BIANCO][k], .5); c.lineWidth = 4 - k; c.beginPath(); for (let x = 0; x <= W; x += 12) c.lineTo(x, 556 + k * 12 + Math.sin(x * .012 + t * (1 + k * .4) + k) * 17); c.stroke(); }
  c.letterSpacing = '1px'; testo(c, en ? 'ONE ACCOUNT · 3 CHARACTERS · EVERY MODE' : 'UN ACCOUNT · 3 PERSONAGGI · TUTTE LE MODALITÀ', W / 2, 636, f(25), BIANCO, 'center'); c.letterSpacing = '0px'; testo(c, 'Nexo 6 is not approved, sponsored, or endorsed by Rockstar Games.', W / 2, 692, f(17), 'rgba(255,255,255,.72)', 'center');
}
// Porta sul retro: N e 6 che si girano come carte, dentro cerchi che ruotano
function retro(q: Quadro) {
  const { c, W, H, t } = q, y = 300; let g = c.createLinearGradient(0, H, W, 0); g.addColorStop(0, '#0f4450'); g.addColorStop(.5, NAVY); g.addColorStop(1, '#7a2c3c'); c.fillStyle = g; c.fillRect(0, 0, W, H);
  for (let i = 0; i < 6; i++) { c.save(); c.translate(W / 2, y); c.rotate(t * (.25 + i * .07) * (i % 2 ? 1 : -1)); c.strokeStyle = alfa(i % 2 ? TEAL : CORALLO, .75 - i * .09); c.lineWidth = 3 + (i % 3) * 3; const r = 168 + i * 19, n = 2 + i; for (let j = 0; j < n; j++) { c.beginPath(); c.arc(0, 0, r, j * TAU / n, j * TAU / n + TAU / n * .62); c.stroke(); } luce(c, r, 0, 26, i % 2 ? TEAL : CORALLO, .9); c.restore(); }
  const giro = (d: number) => { const u = resto(t - d, 5); return u < 1.1 ? Math.cos(dolce(u / 1.1) * TAU) : 1; }; [[0, W / 2 - 88, 0], [4, W / 2 + 88, .3]].forEach(([i, x, d]) => { const [lx, lw] = LETTERE[i], k = giro(d), h = 205, w = lw * h / 179; c.save(); c.translate(x, y); c.scale(Math.max(.03, Math.abs(k)), 1); if (k < 0) c.globalAlpha = .45; c.drawImage(q.logo, lx, 0, lw, 179, -w / 2 * .88, -h / 2, w * .88, h); c.restore(); });
  c.fillStyle = marchio(c, 90, W - 180); const k = .35 + .65 * Math.abs(Math.sin(t * .7)); c.fillRect(W / 2 - (W / 2 - 70) * k, 590, (W - 140) * k, 7); motto(q, MOTTO[q.en ? 1 : 0], 654, q.en ? 29 : 33);
}
export const LOGHI: Record<string, (q: Quadro) => void> = { insegna, grande, sala1, sala2, porta1, porta2, manifesto, retro };
export type { C2 };
