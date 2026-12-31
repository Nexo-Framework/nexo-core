// Una scena per modalita'. La parte bassa e' coperta dal titolo: l'azione sta sopra e a destra.
import { BIANCO, CORALLO, NAVY, TAU, TEAL, alfa, caso, cerchio, cielo, dolce, foto, fra, linea, luce, mescola, mix, resto, saetta, testo, type C2, type Quadro } from './comune';

const due = (n: number) => String(Math.floor(n)).padStart(2, '0');

// ---------------------------------------------------------------- Full RP: la citta' di sera, finestre che si accendono e traffico
const citta = new Map<string, HTMLCanvasElement>();
function palazzi(strato: number, h: number, colore: string, luci: string) {
  const id = strato + colore; let s = citta.get(id); if (s) return s;
  s = document.createElement('canvas'); s.width = 1536; s.height = h; const c = s.getContext('2d')!;
  for (let x = 0, i = strato * 50; x < 1536; i++) {
    const w = Math.min(1536 - x, 46 + caso(i) * 62), a = h * (.35 + caso(i + 9) * .6);
    c.fillStyle = colore; c.fillRect(x, h - a, w - 3, a);
    if (caso(i + 4) > .6) c.fillRect(x + w / 2 - 1, h - a - 22, 3, 22);
    for (let wy = h - a + 10; wy < h - 8; wy += 13) for (let wx = x + 7; wx < x + w - 12; wx += 11) if (caso(wx * 3.1 + wy * 7.7) > .58) { c.globalAlpha = .25 + caso(wx + wy) * .6; c.fillStyle = luci; c.fillRect(wx, wy, 5, 7); c.globalAlpha = 1; }
    x += w;
  }
  citta.set(id, s); return s;
}
function rpfull({ c, W, H, t }: Quadro) {
  cielo(c, W, 0, H, '#061020', '#0b3a4a', '#1f7a66', '#f2a65a');
  luce(c, W * .72, H * .66, 330, '#ffb46b', .5, 170);
  ([[0, .72, '#0d3344', '#8ff0cf', 7], [1, .62, '#0a2231', '#ffd48a', 15], [2, .5, '#07141f', '#ffe9b8', 28]] as const).forEach(([k, a, col, l, v]) => {
    const s = palazzi(k, Math.round(H * a), col, l), x = -resto(t * v, 1536), y = H - 34 - s.height;
    c.drawImage(s, x, y); c.drawImage(s, x + 1536, y);
    for (let i = 0; i < 26; i++) { const on = caso(i * 5 + k * 77 + Math.floor(t * .7 + caso(i) * 9)); if (on > .55) { c.fillStyle = l; c.fillRect(resto(caso(i + k * 31) * 1536 + x, 1536), H - 60 - caso(i * 3 + k) * s.height * .45, 5, 7); } }
  });
  // elicottero con il faro
  const ex = resto(t * 46, W + 300) - 150, ey = H * .17 + Math.sin(t * .9) * 10, fx = ex + 60 + Math.sin(t * .8) * 90;
  c.globalCompositeOperation = 'lighter'; const g = c.createLinearGradient(ex, ey, fx, H * .8); g.addColorStop(0, 'rgba(200,255,235,.42)'); g.addColorStop(1, 'rgba(200,255,235,0)'); c.fillStyle = g; c.beginPath(); c.moveTo(ex, ey); c.lineTo(fx - 58, H * .8); c.lineTo(fx + 58, H * .8); c.fill(); c.globalCompositeOperation = 'source-over';
  c.fillStyle = '#04090f'; c.beginPath(); c.ellipse(ex, ey, 21, 9, 0, 0, TAU); c.fill(); c.fillRect(ex - 50, ey - 3, 40, 4); c.fillRect(ex - 52, ey - 12, 4, 13); const pala = Math.abs(Math.sin(t * 31)) * 40 + 8; c.fillRect(ex - pala, ey - 13, pala * 2, 2); if (t % 1 < .15) luce(c, ex - 50, ey, 16, '#ff4040');
  c.fillStyle = '#05090f'; c.fillRect(0, H - 36, W, 36);
  for (let i = 0; i < 16; i++) { const dx = i % 2, v = 130 + caso(i) * 120, x = resto(caso(i * 7) * 1200 + (dx ? t : -t) * v, W + 240) - 120, y = H - (dx ? 11 : 25), col = dx ? '#ff3b30' : '#fff2cf'; c.fillStyle = alfa(col, .35); c.fillRect(dx ? x - 60 : x, y - 1, 60, 3); luce(c, x, y, 15, col, .9); }
}

// ---------------------------------------------------------------- Semi RP: il giorno che diventa notte sulla spiaggia
function palma(c: C2, x: number, y: number, a: number, t: number) {
  const s = Math.sin(t * 1.1 + x) * a * .035, px = x + a * .16 + s, py = y - a;
  c.strokeStyle = '#090614'; c.lineWidth = a * .05; c.lineCap = 'round'; c.beginPath(); c.moveTo(x, y); c.quadraticCurveTo(x - a * .02, y - a * .55, px, py); c.stroke();
  c.fillStyle = '#090614';
  for (let i = 0; i < 11; i++) { const an = -Math.PI * 1.08 + i * Math.PI * 1.16 / 10 + s * .012, l = a * (.4 + caso(i + x) * .1), ex = px + Math.cos(an) * l, ey = py + Math.sin(an) * l * .5 + a * .17, mx = px + Math.cos(an) * l * .6, my = py + Math.sin(an) * l * .72 - a * .05; c.beginPath(); c.moveTo(px, py); c.quadraticCurveTo(mx, my, ex, ey); c.quadraticCurveTo(mx - a * .01, my + a * .1, px, py + a * .02); c.fill(); }
  c.lineCap = 'butt';
}
function rpsemi({ c, W, H, t }: Quadro) {
  const p = resto(t / 16, 1), notte = dolce((Math.cos(p * TAU) + 1) / 2 * 1.5 - .3), tram = fra(1 - Math.abs(notte - .5) * 2);
  const y = H * .66;
  cielo(c, W, 0, y, mescola('#3a2d86', '#080414', notte), mescola(mescola('#a45fd0', '#ff5f8a', tram), '#2a1056', notte), mescola(mescola('#ffc27a', '#ff8a4a', tram), '#6d2a9a', notte));
  for (let i = 0; i < 70; i++) { c.globalAlpha = notte * (.35 + .65 * Math.abs(Math.sin(t * 1.3 + i))); c.fillStyle = BIANCO; c.fillRect(caso(i) * W, caso(i + 50) * y * .8, 2, 2); } c.globalAlpha = 1;
  const astro = (k: number, col: string, r: number) => { const an = Math.PI * (1.0 + k), x = W * .5 + Math.cos(an) * W * .43, ay = y + Math.sin(an) * H * .52; luce(c, x, ay, r * 4.5, col, .7); c.fillStyle = col; cerchio(c, x, ay, r); c.fill(); return x; };
  const sole = resto(p - .25, 1) * 2, luna = resto(p + .25, 1) * 2; let rx = W / 2;
  c.save(); c.beginPath(); c.rect(0, 0, W, y); c.clip(); if (sole < 1) rx = astro(sole, '#ffd9a0', 34); if (luna < 1) { const x = astro(luna, '#e3d4ff', 25); if (sole >= 1) rx = x; } c.restore();
  cielo(c, W, y, H, mescola('#7d4fc0', '#1a0a3a', notte), '#0a0618');
  for (let i = 0; i < 26; i++) { const k = i / 26, yy = y + 3 + k * k * (H - y), w = (20 + k * 130) * (.5 + .5 * Math.sin(t * 2.2 + i * 1.9)); c.fillStyle = alfa(notte > .5 ? '#cbb2ff' : '#ffd9a0', .5 - k * .35); c.fillRect(rx - w, yy, w * 2, 2); }
  c.fillStyle = '#120a28'; c.beginPath(); c.moveTo(0, y + 1); for (let x = 0; x <= W; x += 24) c.lineTo(x, y - 14 - Math.abs(Math.sin(x * .011 + 1)) * 34 * (x < W * .6 ? 1 : .35)); c.lineTo(W, y + 1); c.fill();
  for (let i = 0; i < 34; i++) { c.fillStyle = alfa('#ffd48a', notte * (.4 + .5 * caso(i + Math.floor(t + caso(i) * 5)))); c.fillRect(caso(i + 7) * W * .62, y - 4 - caso(i + 2) * 15, 3, 3); }
  palma(c, W * .9, H + 6, H * .78, t); palma(c, W * .79, H + 6, H * .58, t + 2); palma(c, W * .985, H + 6, H * .5, t + 4);
}

// ---------------------------------------------------------------- Arena: mirino che salta da un bersaglio all'altro
function arena(q: Quadro) {
  const { c, W, H, t } = q, R = '#ff2a5f'; foto(q, .5);
  cielo(c, W, 0, H, 'rgba(10,4,16,.35)', 'rgba(40,4,22,.75)');
  const oz = H * .56; c.strokeStyle = alfa(R, .4); c.lineWidth = 1.5; c.beginPath();
  for (let i = -14; i <= 14; i++) { c.moveTo(W / 2 + i * 26, oz); c.lineTo(W / 2 + i * 150, H); }
  for (let i = 0; i < 9; i++) { const k = resto(i + t * 1.4, 9) / 9, y = oz + k * k * (H - oz); c.moveTo(0, y); c.lineTo(W, y); } c.stroke();
  for (let i = 0; i < 4; i++) { const a = Math.sin(t * .7 + i * 1.7) * .5, x = W * (.14 + i * .24); c.globalCompositeOperation = 'lighter'; const g = c.createLinearGradient(x, 0, x + a * 300, H * .8); g.addColorStop(0, alfa(i % 2 ? '#7a5cff' : R, .45)); g.addColorStop(1, alfa(R, 0)); c.fillStyle = g; c.beginPath(); c.moveTo(x - 5, 0); c.lineTo(x + 5, 0); c.lineTo(x + a * 330 + 60, H * .85); c.lineTo(x + a * 330 - 60, H * .85); c.fill(); c.globalCompositeOperation = 'source-over'; }
  const P = 1.1, n = Math.floor(t / P), f = (t % P) / P, dove = (i: number) => [W * (.42 + caso(i * 3) * .48), H * (.14 + caso(i * 3 + 1) * .34)];
  const [x0, y0] = dove(n - 1), [x1, y1] = dove(n), k = dolce(f / .45), x = mix(x0, x1, k), y = mix(y0, y1, k), colpo = f > .55, e = fra((f - .55) / .45);
  c.fillStyle = colpo ? alfa(R, 1 - e) : '#ffffff22'; const s = colpo ? 1 + e * .5 : 1;
  c.beginPath(); c.arc(x1, y1 - 13 * s, 9 * s, 0, TAU); c.fill(); c.beginPath(); c.roundRect(x1 - 15 * s, y1 - 2 * s, 30 * s, 36 * s, 9); c.fill();
  if (colpo) { luce(c, x1, y1, 120 * (1 - e * .5), R, 1 - e); for (let i = 0; i < 12; i++) { const a = i / 12 * TAU + n, r = 20 + e * 95; linea(c, alfa(BIANCO, 1 - e), 3, x1 + Math.cos(a) * r * .7, y1 + Math.sin(a) * r * .7, x1 + Math.cos(a) * r, y1 + Math.sin(a) * r); } linea(c, alfa('#ffd48a', (1 - e) * .9), 4, W + 10, H * .75, x1, y1); testo(c, '+1', x1 + 34, y1 - 24 - e * 30, "700 40px 'Barlow Condensed'", alfa(BIANCO, 1 - e)); }
  c.save(); c.translate(x, y); c.rotate(colpo ? .785 * (1 - e) : t * .8); c.strokeStyle = BIANCO; c.lineWidth = 3; cerchio(c, 0, 0, 30 + (colpo ? 16 * (1 - e) : 0)); c.stroke(); c.strokeStyle = R; c.lineWidth = 4; for (let i = 0; i < 4; i++) { c.rotate(Math.PI / 2); c.beginPath(); c.moveTo(17, 0); c.lineTo(46, 0); c.stroke(); } c.restore();
  const u = resto(n, 25) + (colpo ? 1 : 0); testo(c, `${u}/25`, W - 30, 62, "700 58px 'Barlow Condensed'", u === 25 ? R : BIANCO, 'right');
}

// ---------------------------------------------------------------- Rush District: fuga con i lampeggianti dietro e le banconote in aria
function rush({ c, W, H, t }: Quadro) {
  const b = Math.floor(t * 5) % 2 === 0, l = .55 + .45 * Math.abs(Math.sin(t * 15.7)), oz = H * .4;
  cielo(c, W, 0, H, '#050713', '#141a36', '#0a0d1c');
  luce(c, W * .2, oz, 420, '#ff1f3d', b ? l : .12); luce(c, W * .8, oz, 420, '#2766ff', b ? .12 : l);
  c.fillStyle = '#070914'; for (let i = 0; i < 20; i++) { const w = W / 20, a = 40 + caso(i) * 105; c.fillRect(i * w, oz - a, w + 1, a); }
  for (let i = 0; i < 60; i++) if (caso(i + Math.floor(t * .5)) > .35) { c.fillStyle = 'rgba(255,214,140,.55)'; c.fillRect(caso(i * 3) * W, oz - 8 - caso(i * 5) * 62, 3, 4); }
  c.fillStyle = '#0d1122'; c.fillRect(0, oz, W, H - oz); c.fillStyle = '#1a2038'; c.beginPath(); c.moveTo(W / 2 - 22, oz); c.lineTo(W / 2 + 22, oz); c.lineTo(W * 1.18, H); c.lineTo(-W * .18, H); c.fill();
  for (let i = 0; i < 10; i++) { const k0 = resto(i + t * 5, 10) / 10, k1 = k0 + .05, a = k0 ** 3, z = k1 ** 3; c.fillStyle = '#e8ecff'; for (const s of [-.32, .32]) { c.beginPath(); c.moveTo(W / 2 + s * (40 + a * W * 1.3) - 1 - a * 6, oz + a * (H - oz)); c.lineTo(W / 2 + s * (40 + a * W * 1.3) + 1 + a * 6, oz + a * (H - oz)); c.lineTo(W / 2 + s * (40 + z * W * 1.3) + 1 + z * 6, oz + z * (H - oz)); c.lineTo(W / 2 + s * (40 + z * W * 1.3) - 1 - z * 6, oz + z * (H - oz)); c.fill(); } }
  const auto = (x: number, y: number, s: number, pol: boolean) => {
    c.save(); c.translate(x, y); c.scale(s, s); c.fillStyle = 'rgba(0,0,0,.5)'; c.beginPath(); c.ellipse(0, 26, 62, 9, 0, 0, TAU); c.fill();
    c.fillStyle = pol ? '#10131f' : '#c4162f'; c.beginPath(); c.roundRect(-54, -8, 108, 32, 8); c.fill(); c.beginPath(); c.moveTo(-40, -6); c.lineTo(-28, -32); c.lineTo(28, -32); c.lineTo(40, -6); c.fill(); c.fillStyle = '#0b1020'; c.beginPath(); c.moveTo(-32, -8); c.lineTo(-23, -28); c.lineTo(23, -28); c.lineTo(32, -8); c.fill(); c.fillStyle = '#05060c'; c.fillRect(-50, 20, 20, 12); c.fillRect(30, 20, 20, 12); c.restore();
    if (pol) { luce(c, x - 32 * s, y + 4 * s, 34 * s, '#fff6d8', .9); luce(c, x + 32 * s, y + 4 * s, 34 * s, '#fff6d8', .9); luce(c, x - 13 * s, y - 38 * s, 60 * s, '#ff1f3d', b ? 1 : .15); luce(c, x + 13 * s, y - 38 * s, 60 * s, '#2766ff', b ? .15 : 1); }
    else { luce(c, x - 42 * s, y + 5 * s, 36 * s, '#ff2a3a', .95); luce(c, x + 42 * s, y + 5 * s, 36 * s, '#ff2a3a', .95); }
  };
  auto(W * .36 + Math.sin(t * 1.3) * 34, oz + 40, .62, true); auto(W * .61 + Math.sin(t * 1.1 + 2) * 30, oz + 34, .56, true); auto(W * .74 + Math.sin(t * .9) * 60, H * .51, 1.35, false);
  for (let i = 0; i < 26; i++) { const y = resto(caso(i) * 600 + t * (55 + caso(i + 3) * 70), H + 60) - 30, x = caso(i + 8) * W + Math.sin(t * 1.4 + i) * 34, s = .6 + caso(i + 5) * .7; c.save(); c.translate(x, y); c.rotate(t * (caso(i) - .5) * 3 + i); c.scale(s, s * Math.cos(t * 3 + i * 2)); c.fillStyle = '#5fbf7a'; c.fillRect(-19, -9, 38, 18); c.fillStyle = '#d8ffe0'; c.fillRect(-16, -6, 32, 12); c.fillStyle = '#2f8a4c'; cerchio(c, 0, 0, 5); c.fill(); c.restore(); }
}

// ---------------------------------------------------------------- Gungame: la scala dei livelli
const ARMI = [ // profili rivolti a destra
  'M0 0H58V4H62V14H40L37 24H26L24 14H20L13 44H-3L3 14H0Z M29 15H37L35 21H30Z',
  'M0 2H20V-3H70V3H92V9H70V17H58V48H45V17H38L33 38H20L24 17H0Z',
  'M-46 4L-6 0V-4H66V0H112V7H96V12H66L63 17H56L68 46L55 50L41 17H30L22 40H9L14 17H-6L-46 26Z',
  'M-52 8L-8 0H108V5H40V9H96V17H52V12H22L12 18L6 38H-6L-2 18L-52 30Z',
  'M-58 6L-10 0H4V-6H12V-10H-2V-20H50V-10H38V-6H46V0H70V3H140V8H70V15H54V34H42V15H26L18 38H5L10 15H-10L-58 28Z',
].map(d => new Path2D(d));
const CENTRO = [30, 40, 33, 28, 41];
function gungame(q: Quadro) {
  const { c, W, H, t } = q, G = '#eab308'; foto(q, .3); c.fillStyle = 'rgba(16,12,2,.45)'; c.fillRect(0, 0, W, H);
  for (let i = 0; i < 9; i++) { const y = resto(H + 60 - i * 62 - t * 70, 9 * 62) - 60; linea(c, alfa(G, .12), 20, W * .3, y + 60, W * .62, y, W * .94, y + 60); }
  const P = 1.5, n = Math.floor(t / P), f = (t % P) / P, liv = resto(n, 20) + 1, e = dolce(f / .3);
  for (let i = 0; i < 20; i++) { const x = 34 + i * 17, a = 9 + i * 2.6, si = i < liv; c.fillStyle = si ? mescola('#7a5b04', '#ffdd55', i / 19) : 'rgba(255,255,255,.12)'; c.fillRect(x, 150 - a, 12, a); if (i === liv - 1) luce(c, x + 6, 150 - a / 2, 46, '#ffdd55', 1 - f * .6); }
  const cx = W * .71, cy = H * .33;
  luce(c, cx, cy, 190, G, .45 + (1 - f) * .3);
  const arma = (k: number, y: number, a: number, s: number) => { const m = resto(k, ARMI.length); c.save(); c.translate(cx, y); c.scale(s, s); c.rotate(-.1); c.translate(-CENTRO[m], -14); c.globalAlpha = fra(a); c.fillStyle = BIANCO; c.fill(ARMI[m], 'evenodd'); c.restore(); };
  arma(n - 1, cy - e * 105, 1 - e, 2 - e * .7); arma(n, cy + (1 - e) * 115, e, 1.3 + e * .7 + (f > .5 && f < .56 ? .12 : 0));
  if (f > .5 && f < .62) luce(c, cx + 60 + [38, 74, 132, 140, 180][resto(n, 5)], cy - 40, 80, '#fff0b0');
  c.save(); c.translate(W - 28, 84); const z = 1 + (1 - e) * .5; c.scale(z, z); testo(c, due(liv), 0, 0, "400 70px 'Russo One'", '#ffdd55', 'right'); c.restore();
}

// ---------------------------------------------------------------- Duello: due meta' che si scontrano
function duello({ c, W, H, t }: Quadro) {
  const P = 4.2, f = (t % P) / P, n = Math.floor(t / P), arr = dolce(f / .16), via = dolce((f - .9) / .1), d = (1 - arr + via) * W * .55, urto = fra(1 - Math.abs(f - .17) / .09), s = urto * (caso(Math.floor(t * 40)) - .5) * 18, m = W * .56;
  c.fillStyle = '#07070d'; c.fillRect(0, 0, W, H); c.save(); c.translate(s, s * .5);
  const meta = (sx: boolean, a: string, b: string) => {
    c.save(); c.translate(sx ? -d : d, 0); c.beginPath(); if (sx) { c.moveTo(-60, -20); c.lineTo(m + 60, -20); c.lineTo(m - 60, H + 20); c.lineTo(-60, H + 20); } else { c.moveTo(W + 60, -20); c.lineTo(m + 66, -20); c.lineTo(m - 54, H + 20); c.lineTo(W + 60, H + 20); } c.clip();
    const g = c.createLinearGradient(sx ? 0 : W, 0, m, H); g.addColorStop(0, b); g.addColorStop(1, a); c.fillStyle = g; c.fillRect(-60, -20, W + 120, H + 40);
    for (let i = 0; i < 16; i++) { const v = resto(i * 73 + t * (sx ? 420 : -420), W + 200) - 100; c.fillStyle = 'rgba(255,255,255,.07)'; c.fillRect(v, caso(i) * H, 110, 3); }
    const v = sx ? 1 : -1, r = Math.sin(t * 3 + (sx ? 0 : 2)) * 2.5; c.translate(sx ? m - 170 : m + 176, H * .56); c.scale(v * 1.12, 1.12); c.fillStyle = c.strokeStyle = sx ? '#23030b' : '#030d23'; c.lineCap = c.lineJoin = 'round'; // sfidante di profilo, braccio teso
    c.beginPath(); c.ellipse(8, -132 + r, 17, 21, .1, 0, TAU); c.fill(); c.beginPath(); c.moveTo(-3, -118 + r); c.lineTo(14, -116 + r); c.lineTo(19, -104 + r); c.quadraticCurveTo(38, -98 + r, 36, -74 + r); c.lineTo(25, -10); c.lineTo(34, 110); c.lineTo(8, 110); c.lineTo(0, 20); c.lineTo(-22, 110); c.lineTo(-48, 110); c.lineTo(-24, -10); c.lineTo(-32, -72 + r); c.quadraticCurveTo(-34, -98 + r, -3, -104 + r); c.fill();
    c.lineWidth = 17; c.beginPath(); c.moveTo(14, -88 + r); c.lineTo(48, -84 + r); c.lineTo(84, -94 + r); c.stroke(); c.lineWidth = 14; c.beginPath(); c.moveTo(-22, -84 + r); c.lineTo(-40, -48 + r); c.lineTo(-22, -20 + r); c.stroke(); c.translate(82, -108 + r); c.fill(ARMI[0], 'evenodd'); c.restore();
  };
  meta(true, '#f43f5e', '#5c0a1e'); meta(false, '#3b82f6', '#0a1e5c');
  if (arr > .95 && via < .05) { linea(c, BIANCO, 5, m + 63, -20, m - 57, H + 20); for (let i = 0; i < 20; i++) { const k = resto(caso(i + n) + t * (.7 + caso(i)), 1), y = caso(i * 3 + Math.floor(t * 1.2)) * H, x = m + 60 - y / H * 120, a = caso(i * 9) * TAU; c.fillStyle = alfa('#ffe2a0', 1 - k); c.fillRect(x + Math.cos(a) * k * 92, y + Math.sin(a) * k * 62 + k * k * 40, 4, 4); } }
  if (urto) { luce(c, m, H * .45, 520, '#ffffff', urto); }
  const z = 1 + (1 - dolce((f - .12) / .1)) * 1.6; if (f > .12) { c.save(); c.translate(m + 4, H * .37); c.scale(z, z); c.rotate(-.06); c.lineWidth = 12; c.strokeStyle = '#07070d'; c.font = "700 104px 'Rajdhani'"; c.textAlign = 'center'; c.globalAlpha = 1 - via; c.strokeText('VS', 0, 30); testo(c, 'VS', 0, 30, "700 104px 'Rajdhani'", BIANCO, 'center'); c.restore(); }
  c.restore();
  const v = resto(n, 5); for (let i = 0; i < 5; i++) { c.fillStyle = i < v ? (caso(i + 2) > .5 ? '#ff8aa0' : '#8ab8ff') : 'rgba(255,255,255,.25)'; c.save(); c.translate(W - 142 + i * 28, 38); c.rotate(.785); c.fillRect(-8, -8, 16, 16); c.restore(); }
}

// ---------------------------------------------------------------- Gang War: tre zone che cambiano padrone, bombolette sul muro
function gangwar(q: Quadro) {
  const { c, W, H, t } = q, V = '#a855f7', E = '#22c55e'; foto(q, .55); c.fillStyle = 'rgba(12,8,18,.45)'; c.fillRect(0, 0, W, H);
  const fr = W * .62 + Math.sin(t * .6) * W * .2;
  let g = c.createLinearGradient(0, 0, fr, 0); g.addColorStop(0, alfa(V, .55)); g.addColorStop(1, alfa(V, .05)); c.fillStyle = g; c.fillRect(0, 0, fr, H);
  g = c.createLinearGradient(fr, 0, W, 0); g.addColorStop(0, alfa(E, .05)); g.addColorStop(1, alfa(E, .55)); c.fillStyle = g; c.fillRect(fr, 0, W - fr, H);
  for (let i = 0; i < 9; i++) { const p = 6, k = resto(t + i * p / 9, p) / p, giro = Math.floor((t + i * p / 9) / p), x = caso(i + giro * 11) * W, y = H * (.08 + caso(i * 2 + giro) * .4), r = 18 + caso(i) * 32, col = i % 2 ? V : E, a = Math.sin(k * Math.PI) * .75; c.fillStyle = alfa(col, a); for (let j = 0; j < 14; j++) { const an = caso(j + i) * TAU, d = caso(j * 3 + i) * r * dolce(k * 5); cerchio(c, x + Math.cos(an) * d, y + Math.sin(an) * d, 2 + caso(j) * r * .3); c.fill(); } for (let j = 0; j < 3; j++) c.fillRect(x - r * .4 + j * r * .4, y, 3, dolce(k * 1.6) * (26 + caso(j + i) * 44)); }
  const pos = [[W * .5, H * .36], [W * .695, H * .23], [W * .885, H * .36]];
  c.setLineDash([12, 9]); c.lineDashOffset = -t * 40; linea(c, 'rgba(255,255,255,.55)', 3, ...pos.flat()); c.setLineDash([]);
  pos.forEach(([x, y], i) => {
    const p = resto(t / 7 + i * .37, 2), viola = p < 1, k = dolce((p % 1) * 1.7), col = viola ? V : E, prima = viola ? E : V;
    const esa = new Path2D(); for (let j = 0; j < 6; j++) esa.lineTo(Math.cos(j * TAU / 6 + .5236) * 52, Math.sin(j * TAU / 6 + .5236) * 52); esa.closePath(); c.save(); c.translate(x, y); c.fillStyle = 'rgba(8,8,14,.86)'; c.fill(esa); c.save(); c.clip(esa); c.fillStyle = prima; c.fillRect(-60, -60, 120, 120); c.fillStyle = col; const l = 60 - k * 120; c.beginPath(); c.moveTo(-60, 60); for (let u = -60; u <= 60; u += 10) c.lineTo(u, l + Math.sin(u * .09 + t * 5) * 5 * (1 - k)); c.lineTo(60, 60); c.fill(); c.restore();
    c.lineWidth = 5; c.strokeStyle = BIANCO; c.stroke(esa); testo(c, 'ABC'[i], 0, 19, "800 54px 'Exo 2 Variable'", BIANCO, 'center'); if (k >= 1 && (p % 1) < .75) { const e = ((p % 1) - .588) / .162; c.strokeStyle = alfa(col, 1 - e); c.lineWidth = 6; cerchio(c, 0, 0, 52 + e * 60); c.stroke(); } c.restore();
  });
}

// ---------------------------------------------------------------- Battle Royale: il cerchio che si stringe
function battleroyale({ c, W, H, t }: Quadro) {
  const P = 13, f = (t % P) / P, n = Math.floor(t / P);
  c.fillStyle = '#0e4a63'; c.fillRect(0, 0, W, H); c.save(); c.translate(W * .58, H * .42);
  const isola = (k: number, col: string) => { c.fillStyle = col; c.beginPath(); for (let i = 0; i <= 60; i++) { const a = i / 60 * TAU, r = 1 + Math.sin(a * 3 + 1) * .1 + Math.sin(a * 5 + 2) * .07 + Math.sin(a * 9) * .03; c.lineTo(Math.cos(a) * r * W * .46 * k, Math.sin(a) * r * H * .56 * k); } c.fill(); };
  isola(1.06, '#2f8aa0'); isola(1, '#d9c088'); isola(.94, '#5b8a4a'); isola(.68, '#4a7740'); isola(.4, '#6d7a55'); isola(.2, '#8b8a78');
  c.strokeStyle = 'rgba(240,228,190,.65)'; c.lineWidth = 4; c.beginPath(); c.moveTo(-W * .38, 30); c.bezierCurveTo(-120, -90, 60, 90, W * .36, -30); c.moveTo(-40, -H * .45); c.quadraticCurveTo(50, 0, -30, H * .5); c.stroke();
  for (let i = 0; i < 26; i++) { c.fillStyle = '#c8b9a0'; c.fillRect((caso(i) - .5) * W * .62, (caso(i + 9) - .5) * H * .7, 11, 8); } c.restore();
  const k = dolce((f - .1) / .75), cx = mix(W * .56, W * (.5 + caso(n) * .3), k), cy = mix(H * .42, H * (.26 + caso(n + 4) * .16), k), r = mix(W * .52, 34, k);
  c.fillStyle = 'rgba(120,40,200,.5)'; c.beginPath(); c.rect(0, 0, W, H); c.arc(cx, cy, r, 0, TAU, true); c.fill();
  c.save(); c.beginPath(); c.rect(0, 0, W, H); c.arc(cx, cy, r, 0, TAU, true); c.clip(); if (caso(Math.floor(t * 3)) > .6) saetta(c, caso(Math.floor(t * 3) + 1) * W, 0, caso(Math.floor(t * 3) + 2) * W, H * .7, Math.floor(t * 20), '#c79bff', 2, 30); c.restore();
  c.strokeStyle = BIANCO; c.lineWidth = 5; cerchio(c, cx, cy, r); c.stroke(); c.strokeStyle = 'rgba(200,150,255,.55)'; c.lineWidth = 14; cerchio(c, cx, cy, r + 9); c.stroke();
  let vivi = 0; for (let i = 0; i < 32; i++) { const x = mix(caso(i * 5 + n) * W, cx, k * .93) + Math.sin(t + i) * 8, y = mix(caso(i * 7 + n) * H, cy, k * .93) + Math.cos(t * .8 + i) * 8; if (caso(i + n * 3) < k * .97 && i) continue; vivi++; c.fillStyle = i ? '#fff' : '#f59e0b'; cerchio(c, x, y, i ? 5 : 8); c.fill(); if (!i) { c.strokeStyle = '#f59e0b'; c.lineWidth = 3; cerchio(c, x, y, 12 + resto(t * 14, 16)); c.stroke(); } }
  if (f < .32) { const a = f / .32, ax = mix(-80, W + 80, a), ay = H * .18 + a * 36; c.strokeStyle = 'rgba(255,255,255,.4)'; c.lineWidth = 3; c.setLineDash([10, 10]); c.beginPath(); c.moveTo(-80, H * .18); c.lineTo(ax, ay); c.stroke(); c.setLineDash([]); c.save(); c.translate(ax, ay); c.rotate(.06); c.fillStyle = BIANCO; c.beginPath(); c.ellipse(0, 0, 40, 7, 0, 0, TAU); c.fill(); c.beginPath(); c.moveTo(12, 0); c.lineTo(-10, -42); c.lineTo(-20, -42); c.lineTo(-9, 0); c.lineTo(-20, 42); c.lineTo(-10, 42); c.fill(); c.fillRect(-38, -15, 9, 30); c.restore(); }
  c.fillStyle = 'rgba(10,12,20,.75)'; c.beginPath(); c.roundRect(W - 142, 18, 122, 54, 10); c.fill(); testo(c, String(vivi), W - 34, 60, "600 50px 'Teko Variable'", '#ffc35a', 'right'); c.fillStyle = BIANCO; cerchio(c, W - 112, 36, 8); c.fill(); c.beginPath(); c.arc(W - 112, 60, 15, Math.PI, 0); c.fill();
}

// ---------------------------------------------------------------- Extraction: radar, conto alla rovescia e fumogeno
function extraction(q: Quadro) {
  const { c, W, H, t } = q, O = '#f59a23'; foto(q, .5); c.fillStyle = 'rgba(18,11,3,.5)'; c.fillRect(0, 0, W, H);
  for (let i = 0; i < 30; i++) { const k = resto(caso(i) + t * .16, 1); luce(c, W * .37 + Math.sin(k * 5 + i) * 26 * k + k * 90, H * .66 - k * H * .72, 24 + k * 74, '#3ddc6a', (1 - k) * .3); } luce(c, W * .37, H * .66, 44, '#b6ffc8', .7 + Math.sin(t * 20) * .2);
  const ex = W * .47 + Math.sin(t * .5) * 22, ey = H * .2 + Math.sin(t * 1.3) * 7; c.fillStyle = '#080604'; c.beginPath(); c.ellipse(ex, ey, 52, 19, 0, 0, TAU); c.fill(); c.fillRect(ex - 128, ey - 7, 90, 9); c.fillRect(ex - 134, ey - 28, 9, 30); c.fillRect(ex - 34, ey + 24, 74, 4); c.fillRect(ex - 3, ey - 30, 6, 14); const pala = 30 + Math.abs(Math.cos(t * 23)) * 90; c.fillRect(ex - pala, ey - 32, pala * 2, 4); linea(c, '#0a0805', 3, ex + 8, ey + 14, ex + 8 + Math.sin(t) * 8, ey + 104);
  const x = W * .8, y = H * .34, r = 104, a = t * 1.9; c.fillStyle = 'rgba(10,8,3,.82)'; cerchio(c, x, y, r); c.fill();
  c.save(); c.translate(x, y); c.rotate(a); const g = c.createConicGradient(0, 0, 0); g.addColorStop(0, alfa(O, 0)); g.addColorStop(.72, alfa(O, 0)); g.addColorStop(1, alfa(O, .8)); c.fillStyle = g; cerchio(c, 0, 0, r); c.fill(); linea(c, '#ffd79a', 3, 0, 0, r, 0); c.restore();
  c.strokeStyle = alfa(O, .55); c.lineWidth = 2; for (const k of [.34, .67, 1]) { cerchio(c, x, y, r * k); c.stroke(); } linea(c, alfa(O, .3), 1.5, x - r, y, x + r, y); linea(c, alfa(O, .3), 1.5, x, y - r, x, y + r);
  for (let i = 0; i < 7; i++) { const an = caso(i + 3) * TAU, d = r * (.25 + caso(i) * .65), eta = resto(a - an, TAU) / TAU, bx = x + Math.cos(an) * d, by = y + Math.sin(an) * d; luce(c, bx, by, 26, i ? '#ff5533' : '#3ddc6a', 1 - eta); c.fillStyle = alfa(i ? '#ffb19a' : '#c8ffd6', 1 - eta * .8); if (i) { cerchio(c, bx, by, 5); c.fill(); } else c.fillRect(bx - 7, by - 7, 14, 14); }
  const s = 90 - resto(t, 90); testo(c, `${due(s / 60)}:${due(s % 60)}.${Math.floor(s * 10 % 10)}`, 30, 128, "700 50px 'IBM Plex Mono'", s < 20 && t % .6 < .3 ? '#ff5533' : '#ffd79a');
}

// ---------------------------------------------------------------- Zombie: sagome nella nebbia
function zombi(c: C2, x: number, y: number, s: number, t: number, col: string) {
  const p = Math.sin(t * 3), b = Math.sin(t * 1.5) * .09; c.save(); c.translate(x, y + Math.abs(p) * -3 * s); c.scale(s, s); c.rotate(.07 + b); c.fillStyle = c.strokeStyle = col; c.lineCap = 'round'; c.lineWidth = 15;
  c.beginPath(); c.moveTo(-3, -62); c.lineTo(-7 + p * 16, -30); c.lineTo(-11 + p * 24, 0); c.moveTo(4, -62); c.lineTo(5 - p * 14, -30); c.lineTo(-3 - p * 22, 0); c.stroke();
  c.beginPath(); c.moveTo(-15, -58); c.lineTo(-17, -112); c.quadraticCurveTo(2, -126, 19, -110); c.lineTo(15, -58); c.fill(); c.save(); c.translate(9, -130); c.rotate(.3 + b * 3); c.beginPath(); c.ellipse(0, 0, 13, 17, 0, 0, TAU); c.fill(); c.restore();
  c.lineWidth = 10; c.beginPath(); c.moveTo(8, -106); c.lineTo(36, -100 + p * 5); c.lineTo(62, -108 + p * 9); c.moveTo(4, -102); c.lineTo(32, -88 - p * 6); c.lineTo(55, -90 - p * 8); c.stroke(); c.lineCap = 'butt'; c.restore();
}
function survival({ c, W, H, t }: Quadro) {
  const lam = caso(Math.floor(t * 11)) > .93 ? .55 : 1; cielo(c, W, 0, H, '#050a04', '#1d3210', '#5f8a1c'); const mx = W * .7, my = H * .28;
  luce(c, mx, my, 330, '#c6f25a', .75 * lam); c.fillStyle = alfa('#e8ffb8', .92 * lam); cerchio(c, mx, my, 56); c.fill(); c.fillStyle = 'rgba(120,150,50,.3)'; cerchio(c, mx - 17, my - 11, 12); c.fill(); cerchio(c, mx + 20, my + 15, 17); c.fill();
  c.strokeStyle = '#060b04'; for (let i = 0; i < 7; i++) { const x = W * (i / 6.2) + (caso(i) - .5) * 50, h = H * (.6 + caso(i + 3) * .5); const ramo = (x0: number, y0: number, a: number, l: number, w: number, d: number) => { const x1 = x0 + Math.cos(a) * l, y1 = y0 + Math.sin(a) * l; c.lineWidth = w; c.beginPath(); c.moveTo(x0, y0); c.lineTo(x1, y1); c.stroke(); if (d) for (const s of [-1, 1]) ramo(x1, y1, a + s * (.35 + caso(i + d) * .35) + Math.sin(t * .8 + i) * .02, l * .66, w * .6, d - 1); }; ramo(x, H, -Math.PI / 2 + (caso(i + 8) - .5) * .2, h * .4, 13, 4); }
  for (let i = 0; i < 6; i++) zombi(c, resto(caso(i) * W * 1.4 + t * 13, W * 1.4) - 100, H * .72 + caso(i + 2) * 12, .66, t * .9 + i * 2, '#10200a');
  for (let i = 0; i < 12; i++) luce(c, resto(caso(i) * W * 1.5 + t * (14 + i % 3 * 9), W * 1.6) - W * .3, H * (.62 + caso(i + 5) * .2), 210, '#8fc42e', .2, 62);
  for (let i = 0; i < 4; i++) { const x = resto(i * W * .37 + t * 25, W * 1.5) - 130, s = 1.4 + caso(i + 9) * .3; zombi(c, x, H * .93, s, t * 1.1 + i * 1.7, '#030602'); const oy = H * .93 - 130 * s; for (const d of [6, 17]) luce(c, x + (9 + d) * s, oy, 13, '#f3ff5a', .95 * lam); }
  if (lam < 1) { c.fillStyle = 'rgba(0,0,0,.35)'; c.fillRect(0, 0, W, H); }
}

// ---------------------------------------------------------------- Aim Lab: bersagli che scoppiano
function aimlab({ c, W, H, t, en }: Quadro) {
  const A = '#22d3ee', P = .62, n = Math.floor(t / P), f = (t % P) / P; cielo(c, W, 0, H, '#04121c', '#0a3444', '#061722');
  const oz = H * .5; c.strokeStyle = alfa(A, .28); c.lineWidth = 1.5; c.beginPath(); for (let i = -12; i <= 12; i++) { c.moveTo(W * .6 + i * 46, oz); c.lineTo(W * .6 + i * 150, H); c.moveTo(W * .6 + i * 46, oz); c.lineTo(W * .6 + i * 46, 0); } for (let i = 0; i < 6; i++) { const y = oz + (i / 6) ** 2 * (H - oz); c.moveTo(0, y); c.lineTo(W, y); c.moveTo(0, oz - i * 40); c.lineTo(W, oz - i * 40); } c.stroke();
  const dove = (i: number) => { const g = (j: number) => Math.floor(caso(j * 1.7) * 15); let v = g(i); if (v === g(i - 1)) v = (v + 4) % 15; return [W * .36 + (v % 5) * W * .135, H * .15 + Math.floor(v / 5) * H * .165]; };
  const palla = (x: number, y: number, r: number, a: number) => { if (r <= 0) return; c.globalAlpha = a; const g = c.createRadialGradient(x - r * .35, y - r * .4, r * .1, x, y, r); g.addColorStop(0, '#eaffff'); g.addColorStop(.35, A); g.addColorStop(1, '#0a5568'); c.fillStyle = g; cerchio(c, x, y, r); c.fill(); c.globalAlpha = 1; };
  for (let i = 3; i >= 1; i--) { const [x, y] = dove(n + i); palla(x, y, 26 * dolce((3 - i + f) * .9), 1); }
  const [x0, y0] = dove(n), [xp, yp] = dove(n - 1), k = dolce(f / .6), x = mix(xp, x0, k), y = mix(yp, y0, k); if (f < .62) palla(x0, y0, 26, 1);
  const e = f < .62 ? (f + .38) : f - .62, [bx, by] = f < .62 ? [xp, yp] : [x0, y0]; if (e < 1) { luce(c, bx, by, 76 * (1 - e * .4), A, 1 - e); for (let i = 0; i < 11; i++) { const a = i * TAU / 11 + n, d = 18 + e * 66; c.fillStyle = alfa('#c9fbff', 1 - e); cerchio(c, bx + Math.cos(a) * d, by + Math.sin(a) * d + e * e * 22, 5 * (1 - e) + 1); c.fill(); } c.strokeStyle = alfa(BIANCO, 1 - e); c.lineWidth = 3; cerchio(c, bx, by, 26 + e * 40); c.stroke(); }
  linea(c, alfa(BIANCO, .25 * (1 - k)), 3, xp, yp, x, y); c.strokeStyle = '#ffffff'; c.lineWidth = 3.5; c.beginPath(); for (const [dx, dy] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) { c.moveTo(x + dx * 9, y + dy * 9); c.lineTo(x + dx * 25, y + dy * 25); } c.stroke(); c.fillStyle = '#ff3b5c'; cerchio(c, x, y, 3.5); c.fill();
  testo(c, String(resto(n, 100) * 10).padStart(4, '0'), 32, 124, "800 46px 'JetBrains Mono Variable'", '#aef6ff'); testo(c, en ? 'POINTS' : 'PUNTI', 32, 150, "700 19px 'JetBrains Mono Variable'", alfa(A, .9));
}

// ---------------------------------------------------------------- Drift: l'auto disegna un otto e lascia gomma e fumo
function drift({ c, W, H, t }: Quadro) {
  const D = '#06b6d4', v = 1.25; cielo(c, W, 0, H, '#0c1420', '#141d2c'); c.strokeStyle = 'rgba(255,255,255,.05)'; c.lineWidth = 2; for (let i = 0; i < 12; i++) linea(c, 'rgba(255,255,255,.045)', 2, i * 80, 0, i * 80 - 120, H);
  const pos = (a: number) => [W * .6 + Math.sin(a) * W * .31, H * .33 + Math.sin(a * 2) * H * .2], ang = (a: number) => Math.atan2(Math.cos(a * 2) * 2 * H * .2, Math.cos(a) * W * .31) + Math.cos(a) * .62;
  c.strokeStyle = '#1f2c40'; c.lineWidth = 92; c.beginPath(); for (let i = 0; i <= 80; i++) { const [x, y] = pos(i / 80 * TAU); i ? c.lineTo(x, y) : c.moveTo(x, y); } c.stroke(); c.setLineDash([22, 20]); c.lineDashOffset = -t * 30; c.lineWidth = 3; c.strokeStyle = alfa(D, .8); c.stroke(); c.setLineDash([]);
  const a = t * v; for (const s of [-1, 1]) for (let i = 0; i < 90; i++) { const u = a - i * .036, [x, y] = pos(u), g = ang(u), rx = x - Math.cos(g) * 27 - Math.sin(g) * 14 * s, ry = y - Math.sin(g) * 27 + Math.cos(g) * 14 * s, w = u - .036, [X, Y] = pos(w), G = ang(w); linea(c, `rgba(2,4,8,${.85 * (1 - i / 90)})`, 8, rx, ry, X - Math.cos(G) * 27 - Math.sin(G) * 14 * s, Y - Math.sin(G) * 27 + Math.cos(G) * 14 * s); }
  for (let i = 40; i > 0; i--) { const u = a - i * .045, [x, y] = pos(u), g = ang(u), k = i / 40; luce(c, x - Math.cos(g) * 34 + (caso(i + Math.floor(u * 22)) - .5) * 30, y - Math.sin(g) * 34 - k * 12, 16 + k * 50, i % 5 ? '#9fb2c4' : D, (1 - k) * .2); }
  const [x, y] = pos(a); c.save(); c.translate(x, y); c.rotate(ang(a)); c.globalCompositeOperation = 'lighter'; const f = c.createLinearGradient(34, 0, 190, 0); f.addColorStop(0, 'rgba(255,244,200,.55)'); f.addColorStop(1, 'rgba(255,244,200,0)'); c.fillStyle = f; c.beginPath(); c.moveTo(34, -13); c.lineTo(190, -58); c.lineTo(190, 58); c.lineTo(34, 13); c.fill(); c.globalCompositeOperation = 'source-over';
  c.fillStyle = '#05070b'; for (const [rx, ry] of [[-24, -20], [-24, 14]]) c.fillRect(rx - 9, ry, 18, 7); for (const s of [-19, 19]) { c.save(); c.translate(23, s); c.rotate(-Math.cos(a) * .75); c.fillRect(-9, -3.5, 18, 7); c.restore(); }
  c.fillStyle = BIANCO; c.beginPath(); c.roundRect(-40, -18, 80, 36, 11); c.fill(); c.fillStyle = CORALLO; c.fillRect(-38, -5, 76, 10); c.fillStyle = '#101a28'; c.beginPath(); c.roundRect(-18, -14, 36, 28, 7); c.fill(); c.fillStyle = '#dfe9f5'; c.beginPath(); c.roundRect(-11, -12, 20, 24, 4); c.fill(); c.fillStyle = '#0b0f16'; c.fillRect(-45, -19, 7, 38); c.restore(); luce(c, x - Math.cos(ang(a)) * 38, y - Math.sin(ang(a)) * 38, 34, '#ff2a3a', .8);
  const q = resto(t, 9), m = Math.min(5, 1 + Math.floor(q / 1.6)), z = 1 + fra(1 - (q % 1.6) / .25) * .35; c.save(); c.translate(32, 134); c.scale(z, z); testo(c, `x${m}`, 0, 0, "900 58px 'Orbitron Variable'", mescola('#7eeeff', '#ff5a5f', (m - 1) / 4)); c.restore(); testo(c, Math.floor(q * q * 260).toLocaleString('it-IT'), 32, 172, "700 28px 'Orbitron Variable'", BIANCO);
}

// ---------------------------------------------------------------- iPower: due auto, fulmini, onda EMP e batterie
function ipower(q: Quadro) {
  const { c, W, H, t } = q, B = '#3b82f6'; foto(q, .42); cielo(c, W, 0, H, 'rgba(4,8,26,.6)', 'rgba(6,16,50,.7)');
  const P = 4, f = (t % P) / P, seme = Math.floor(t * 18), x0 = W * .42, x1 = W * .88, y = H * .37, emp = f > .62, e = fra((f - .62) / .38);
  const muso = (x: number, col: string, sp: boolean) => { c.save(); c.translate(x, y); const g = c.createLinearGradient(0, -46, 0, 46); g.addColorStop(0, mescola(col, '#ffffff', .18)); g.addColorStop(1, mescola(col, '#02040c', .75)); c.fillStyle = g; c.beginPath(); c.moveTo(-80, 34); c.quadraticCurveTo(-86, -2, -60, -10); c.lineTo(-42, -42); c.quadraticCurveTo(0, -54, 42, -42); c.lineTo(60, -10); c.quadraticCurveTo(86, -2, 80, 34); c.closePath(); c.fill(); c.fillStyle = '#050a18'; c.beginPath(); c.moveTo(-48, -11); c.lineTo(-35, -37); c.quadraticCurveTo(0, -46, 35, -37); c.lineTo(48, -11); c.fill(); c.fillRect(-42, 14, 84, 12); c.fillRect(-76, 32, 26, 18); c.fillRect(50, 32, 26, 18); c.restore(); if (!sp) for (const s of [-61, 61]) { luce(c, x + s, y + 5, 58, '#dff0ff', .95); luce(c, x + s, y + 5, 130, B, .5, 26); } };
  muso(x0, '#1d4ed8', false); muso(x1, '#b4233a', emp && e < .8 && caso(seme) > .25);
  const car = fra(f / .62); if (!emp) { luce(c, x0 + 90, y, 30 + car * 90, '#7cc4ff', .5 + car * .5); for (let i = 0; i < 3; i++) if (caso(seme + i * 5) < .35 + car * .6) saetta(c, x0 + 84, y - 8, x0 + 84 + (60 + car * 90) * Math.cos(caso(seme + i) * 2 - 1), y + (caso(seme + i * 2) - .5) * 190, seme + i * 40, '#6db8ff', 1.6, 17); }
  else { if (e < .5) for (let i = 0; i < 3; i++) saetta(c, x0 + 84, y - 6, x1 - 60, y + (i - 1) * 18, seme + i * 30, '#8fd0ff', 3.2 - i * .7, 34); for (let i = 0; i < 3; i++) { const r = (e * 1.5 - i * .14) * W * .55; if (r > 0) { c.strokeStyle = alfa(i ? B : '#c5e6ff', (1 - e) * .9); c.lineWidth = 9 - i * 2; c.beginPath(); c.ellipse(x0, y + 20, r, r * .42, 0, 0, TAU); c.stroke(); } } luce(c, x1, y, 190, '#a9dbff', (1 - e) * .9); }
  const bat = (x: number, k: number, col: string) => { c.strokeStyle = BIANCO; c.lineWidth = 3; c.strokeRect(x, 24, 128, 24); c.fillStyle = BIANCO; c.fillRect(x + 130, 30, 6, 12); c.fillStyle = col; for (let i = 0; i < 8; i++) if (i < Math.ceil(k * 8)) c.fillRect(x + 5 + i * 15, 29, 12, 14); }; bat(W * .42 - 66, emp ? 1 - e * .7 : .3 + car * .7, '#5ab0ff'); bat(W * .88 - 90, emp ? fra(1 - e * 1.6, .12) : 1, '#ff6b7d');
}

// ---------------------------------------------------------------- Calcio: tiro all'incrocio e rete che si gonfia
function sport({ c, W, H, t, en }: Quadro) {
  const P = 3.4, n = Math.floor(t / P), f = (t % P) / P, oz = H * .47; cielo(c, W, 0, oz, '#06101f', '#123a52'); for (let i = 0; i < 260; i++) { c.fillStyle = ['#ffffff', '#22c55e', '#ff5a5f', '#ffd54a', '#3b82f6'][i % 5]; c.globalAlpha = .3 + .4 * caso(i + Math.floor(t * 4 + caso(i) * 4)); c.fillRect(caso(i) * W, oz * .38 + caso(i + 500) * oz * .5 + Math.sin(t * 6 + i) * 2, 5, 5); } c.globalAlpha = 1;
  for (let i = 0; i < 4; i++) { const x = W * (.1 + i * .27); luce(c, x, 16, 105, '#e8fff0', .8); c.fillStyle = BIANCO; for (let j = 0; j < 4; j++) c.fillRect(x - 24 + j * 13, 10, 9, 9); if (caso(i + Math.floor(t * 7)) > .8) luce(c, caso(i + Math.floor(t * 7) + 3) * W, oz * .7, 40, '#ffffff'); }
  for (let i = 0; i < 9; i++) { const a = (i / 9) ** 1.6, b = ((i + 1) / 9) ** 1.6; c.fillStyle = i % 2 ? '#1c8a45' : '#167038'; c.fillRect(0, oz + a * (H - oz), W, b * (H - oz) + 1); }
  const gx = W * .39, gy = H * .15, gw = W * .54, gh = H * .39, dx = gx + gw * (n % 2 ? .13 : .87), dy = gy + gh * .2, k = fra((f - .12) / .3), gol = f > .42, e = fra((f - .42) / .58), pancia = gol ? Math.sin(Math.min(1, e * 5) * Math.PI / 2) * (1 - e) * 34 : 0;
  linea(c, 'rgba(255,255,255,.75)', 4, gx - 74, H * .7, gx - 26, gy + gh, gx + gw + 26, gy + gh, gx + gw + 74, H * .7);
  c.strokeStyle = 'rgba(255,255,255,.5)'; c.lineWidth = 1.3; const rete = (u: number, v: number) => { const x = gx + u * gw, y = gy + v * gh, d = Math.hypot(x - dx, y - dy), p = Math.exp(-d * d / 6000) * pancia; return [x + (x - dx) * p * .012, y + (y - dy) * p * .012 - p * .75]; }; c.beginPath(); for (let i = 0; i <= 26; i++) for (let j = 0; j <= 10; j++) { const [x, y] = rete(i / 26, j / 10); j ? c.lineTo(x, y) : c.moveTo(x, y); } for (let j = 0; j <= 10; j++) for (let i = 0; i <= 26; i++) { const [x, y] = rete(i / 26, j / 10); i ? c.lineTo(x, y) : c.moveTo(x, y); } c.stroke(); linea(c, BIANCO, 9, gx, gy + gh, gx, gy, gx + gw, gy, gx + gw, gy + gh);
  const px = gx + gw / 2 + (n % 2 ? 1 : -1) * dolce(k * 1.2) * 74, tuf = dolce(k * 1.2) * (n % 2 ? 1 : -1); c.save(); c.translate(px, gy + gh - 4); c.rotate(tuf * .95); c.strokeStyle = c.fillStyle = '#ffb52e'; c.lineWidth = 15; c.lineCap = 'round'; c.beginPath(); c.moveTo(-9, 0); c.lineTo(-4, -34); c.moveTo(10, 0); c.lineTo(4, -34); c.moveTo(0, -38); c.lineTo(0, -66); c.moveTo(0, -66); c.lineTo(-25, -66 - 32 * Math.abs(tuf)); c.moveTo(0, -66); c.lineTo(25, -66 - 32 * Math.abs(tuf)); c.stroke(); c.lineCap = 'butt'; c.fillStyle = '#f2c9a0'; cerchio(c, 0, -89, 12); c.fill(); c.restore();
  const sx = W * .3, sy = H * .8, bx = gol ? dx : mix(sx, dx, k), by = gol ? dy + dolce((e - .15) * 2) * (gh * .78) : mix(sy, dy, k) - Math.sin(k * Math.PI) * 58, r = gol ? 15 : mix(40, 15, k); if (!gol && k > 0) for (let i = 1; i < 9; i++) { const u = fra(k - i * .035); luce(c, mix(sx, dx, u), mix(sy, dy, u) - Math.sin(u * Math.PI) * 58, r * 1.3, '#ffffff', .28 * (1 - i / 9)); }
  c.save(); c.translate(bx, by); c.fillStyle = BIANCO; cerchio(c, 0, 0, r); c.fill(); c.clip(); c.rotate(gol ? e * 3 : k * 13); c.fillStyle = '#12161f'; for (let i = 0; i < 6; i++) { const a = i * TAU / 5, d = i ? r * .88 : 0; c.beginPath(); for (let j = 0; j < 5; j++) c.lineTo(Math.cos(a) * d + Math.cos(j * TAU / 5 + a) * r * .36, Math.sin(a) * d + Math.sin(j * TAU / 5 + a) * r * .36); c.fill(); } c.restore();
  if (gol && e < .75) { for (let i = 0; i < 46; i++) { const a = caso(i) * TAU, v = 90 + caso(i + 4) * 250; c.fillStyle = alfa(['#22c55e', '#ffd54a', '#ff5a5f', '#ffffff'][i % 4], 1 - e / .75); c.save(); c.translate(W * .66 + Math.cos(a) * v * e * 1.5, H * .3 + Math.sin(a) * v * e + e * e * 190); c.rotate(i + t * 6); c.fillRect(-6, -3, 12, 6); c.restore(); } const z = 1 + fra(1 - e * 7) * 1.4; c.save(); c.translate(W * .66, H * .42); c.scale(z, z); c.rotate(-.05); c.lineWidth = 14; c.strokeStyle = '#06301a'; c.lineJoin = 'round'; c.font = "700 104px 'Chakra Petch'"; c.textAlign = 'center'; c.globalAlpha = fra((.75 - e) * 6); c.strokeText(en ? 'GOAL!' : 'GOL!', 0, 0); testo(c, en ? 'GOAL!' : 'GOL!', 0, 0, "700 104px 'Chakra Petch'", BIANCO, 'center'); c.restore(); }
}

// ---------------------------------------------------------------- GTA alle origini: la citta' vista dall'alto, a pixel grossi
let pixel: HTMLCanvasElement | undefined;
function gta1({ c, W, H, t }: Quadro) {
  const w = 256, h = Math.round(256 * H / W); if (!pixel) { pixel = document.createElement('canvas'); pixel.width = w; pixel.height = h; } const p = pixel.getContext('2d')!, L = 96, S = 34;
  // l'auto gira intorno agli isolati: il percorso e' un quadrato che avanza
  const giro = t * 62, lato = Math.floor(giro / L), u = giro % L, dir = lato % 2; let cx = Math.ceil(lato / 2) * L, cy = Math.floor(lato / 2) * L; if (dir) cy += u; else cx += u; cx += S / 2 + 6; cy += S / 2 + 6;
  const ox = Math.round(cx - w * .62), oy = Math.round(cy - h * .4); p.fillStyle = '#4a4a52'; p.fillRect(0, 0, w, h);
  for (let ix = Math.floor(ox / L); ix * L < ox + w; ix++) for (let iy = Math.floor(oy / L); iy * L < oy + h; iy++) {
    const x = ix * L - ox, y = iy * L - oy, k = resto(ix * 7 + iy * 13, 97); p.fillStyle = '#e6d23c'; for (let i = S + 4; i < L; i += 12) { p.fillRect(x + i, y + S / 2 - 1, 6, 1); p.fillRect(x + S / 2 - 1, y + i, 1, 6); } p.fillStyle = '#dcdcdc'; for (let i = 3; i < S - 3; i += 5) { p.fillRect(x + S - 1 + 2, y + i, 5, 3); p.fillRect(x + i, y + S + 1, 3, 5); }
    p.fillStyle = '#8d8d94'; p.fillRect(x + S, y + S, L - S, L - S); const parco = caso(k) > .78; p.fillStyle = parco ? '#3f8a3a' : ['#a8543c', '#8a6f4a', '#5f7488', '#97804f', '#7a4f6d'][Math.floor(caso(k + 2) * 5)]; p.fillRect(x + S + 5, y + S + 5, L - S - 10, L - S - 10);
    if (parco) { for (let i = 0; i < 7; i++) { p.fillStyle = '#1f5a24'; p.fillRect(x + S + 9 + caso(k + i) * 38, y + S + 9 + caso(k + i + 9) * 38, 8, 8); p.fillStyle = '#57a84c'; p.fillRect(x + S + 10 + caso(k + i) * 38, y + S + 10 + caso(k + i + 9) * 38, 4, 4); } } else { p.fillStyle = 'rgba(0,0,0,.35)'; p.fillRect(x + L - 5, y + S + 9, 4, L - S - 10); p.fillRect(x + S + 9, y + L - 5, L - S - 10, 4); p.fillStyle = 'rgba(255,255,255,.2)'; p.fillRect(x + S + 9, y + S + 9, L - S - 18, 2); p.fillRect(x + S + 9, y + S + 9, 2, L - S - 18); p.fillStyle = '#cfcfd6'; p.fillRect(x + S + 14 + caso(k) * 22, y + S + 16 + caso(k + 1) * 20, 9, 7); }
    for (let i = 0; i < 2; i++) { const a = resto(t * (9 + i * 4) + k * 5, L - S), px = x + S + 1 + (i ? 1 : a), py = y + S + 1 + (i ? a : 1); p.fillStyle = ['#ffd54a', '#ff7ad9', '#7ad9ff'][resto(k + i, 3)]; p.fillRect(px, py, 3, 3); p.fillStyle = '#3a2a1a'; p.fillRect(px + 1, py + 1, 1, 1); }
  }
  const auto = (x: number, y: number, vert: boolean, col: string, pol = false) => { x = Math.round(x - ox); y = Math.round(y - oy); if (x < -20 || y < -20 || x > w + 20 || y > h + 20) return; p.save(); p.translate(x, y); if (vert) p.rotate(Math.PI / 2); p.fillStyle = 'rgba(0,0,0,.35)'; p.fillRect(-8, -4, 19, 11); p.fillStyle = col; p.fillRect(-10, -5, 20, 10); p.fillStyle = '#16202c'; p.fillRect(2, -4, 4, 8); p.fillRect(-7, -4, 3, 8); p.fillStyle = '#fff3b0'; p.fillRect(9, -4, 1, 2); p.fillRect(9, 2, 1, 2); if (pol) { p.fillStyle = t % .4 < .2 ? '#ff2a3a' : '#2a6bff'; p.fillRect(-2, -4, 3, 8); } p.restore(); };
  const bx = Math.floor(ox / L), by = Math.floor(oy / L); for (let i = 0; i < 5; i++) { const col = ['#3b82f6', '#22c55e', '#f5f5f5', '#a855f7', '#f97316'][i]; const g = by + i - 1; auto(bx * L + resto(-t * 34 + i * 71, L * 4), g * L + 11, false, col); auto((bx + i) * L + 11, by * L + resto(-t * 30 + i * 57, L * 3), true, col); }
  const dietro = giro - 34, l2 = Math.floor(dietro / L), u2 = dietro - l2 * L; auto(Math.ceil(l2 / 2) * L + (l2 % 2 ? 0 : u2) + S / 2 + 6, Math.floor(l2 / 2) * L + (l2 % 2 ? u2 : 0) + S / 2 + 6, l2 % 2 === 1, '#f2f2f5', true); auto(cx, cy, dir === 1, '#e5202e');
  c.imageSmoothingEnabled = false; c.drawImage(pixel, 0, 0, W, H); c.imageSmoothingEnabled = true;
  c.lineJoin = 'round'; c.strokeStyle = '#000'; c.lineWidth = 9; c.font = "400 52px 'Russo One'"; c.textAlign = 'right'; const pt = String(Math.floor(t / 1.55) * 100 % 1000000).padStart(6, '0'); c.strokeText(pt, W - 28, 66); testo(c, pt, W - 28, 66, "400 52px 'Russo One'", '#facc15', 'right');
  const e = (t % 1.55) / 1.55; if (e < .6) { c.globalAlpha = 1 - e / .6; c.font = "400 34px 'Russo One'"; c.lineWidth = 7; c.textAlign = 'center'; c.strokeText('+100', W * .62, H * .4 - 40 - e * 50); testo(c, '+100', W * .62, H * .4 - 40 - e * 50, "400 34px 'Russo One'", BIANCO, 'center'); c.globalAlpha = 1; }
}

// ---------------------------------------------------------------- PvP Mappe: formati 1v1/2v2/3v3, pianta dell'arena e una sola arma
function pvp({ c, W, H, t, en }: Quadro) {
  const A = '#f97316', C = '#22d3ee';
  cielo(c, W, 0, H, '#0b0f18', '#151b27', '#090c13');
  const oz = H * .46;
  c.strokeStyle = alfa(A, .16); c.lineWidth = 1.5; c.beginPath();
  for (let i = -14; i <= 14; i++) { c.moveTo(W / 2 + i * 26, oz); c.lineTo(W / 2 + i * 190, H); }
  for (let i = 0; i < 8; i++) { const k = resto(i + t * .3, 8) / 8, y = oz + k * k * (H - oz); c.moveTo(0, y); c.lineTo(W, y); }
  c.stroke();
  const fm = ['1V1', '2V2', '3V3'], P = 1.3, att = Math.floor(t / P) % 3, f = (t % P) / P;
  for (let i = 0; i < 3; i++) {
    const on = i === att, w = W * .11, h = H * .12, x = W * .06 + i * (w + W * .014), y = H * .25 - (on ? dolce(fra(f / .25)) * 5 : 0);
    c.fillStyle = on ? alfa(A, .94) : 'rgba(255,255,255,.07)'; c.beginPath(); c.roundRect(x, y, w, h, 8); c.fill();
    if (on) luce(c, x + w / 2, y + h / 2, 74, A, .55);
    testo(c, fm[i], x + w / 2, y + h * .68, "700 31px 'Barlow Condensed'", on ? '#0b0f18' : BIANCO, 'center');
  }
  const mx = W * .72, my = H * .3, mw = W * .3, mh = H * .33;
  c.save(); c.translate(mx, my); c.rotate(Math.sin(t * .35) * .035);
  c.fillStyle = 'rgba(9,14,24,.8)'; c.strokeStyle = A; c.lineWidth = 3; c.beginPath(); c.roundRect(-mw / 2, -mh / 2, mw, mh, 12); c.fill(); c.stroke();
  c.strokeStyle = alfa(C, .85); c.lineWidth = 4; const e = 15; c.beginPath();
  c.moveTo(-mw / 2, -mh / 2 + e); c.lineTo(-mw / 2, -mh / 2); c.lineTo(-mw / 2 + e, -mh / 2);
  c.moveTo(mw / 2, mh / 2 - e); c.lineTo(mw / 2, mh / 2); c.lineTo(mw / 2 - e, mh / 2); c.stroke();
  c.fillStyle = alfa(A, .32); for (const [u, v, w, h] of [[-.28, -.2, .2, .14], [.1, .02, .24, .16], [-.12, .22, .17, .12]]) c.fillRect(u * mw, v * mh, w * mw, h * mh);
  for (let i = 0; i < 6; i++) {
    const team = i % 2, ph = t * (.45 + caso(i) * .35) + i * 1.7, px = Math.sin(ph) * mw * .26 + (team ? 1 : -1) * mw * .3, py = Math.cos(ph * .8 + i * 2) * mh * .25;
    luce(c, px, py, 16, team ? C : A, .7); c.fillStyle = team ? C : A; cerchio(c, px, py, 5); c.fill();
  }
  if (f < .34) { const g = 1 - f / .34; linea(c, alfa(BIANCO, g), 2, -mw * .3, Math.sin(t * 2) * mh * .16, mw * .12, -Math.cos(t * 1.7) * mh * .14); }
  c.restore();
  const cx = mx + Math.sin(t * 1.1) * mw * .22, cy = my + Math.cos(t * 1.3) * mh * .22;
  luce(c, cx, cy, 44, A, .22); c.strokeStyle = A; c.lineWidth = 3; cerchio(c, cx, cy, 17); c.stroke();
  linea(c, A, 3, cx - 29, cy, cx - 10, cy); linea(c, A, 3, cx + 10, cy, cx + 29, cy); linea(c, A, 3, cx, cy - 29, cx, cy - 10); linea(c, A, 3, cx, cy + 10, cx, cy + 29);
  c.save(); c.translate(W * .9, H * .5); c.rotate(-.1 + Math.sin(t * 1.5) * .035); c.scale(1.05, 1.05); c.fillStyle = BIANCO; c.fill(ARMI[0], 'evenodd'); c.restore();
  testo(c, en ? 'PICK A MAP · ONE WEAPON ONLY' : 'SCEGLI MAPPA · UNA SOLA ARMA', W - 28, 26, "700 20px 'Chakra Petch'", A, 'right');
}

// ---------------------------------------------------------------- PvP Squadre: due squadre schierate, formato 3v3/4v4/5v5
function pvpsquadre({ c, W, H, t, en }: Quadro) {
  const A = '#38bdf8', B = '#e879f9';
  cielo(c, W, 0, H, '#08101e', '#101425', '#080b14');
  luce(c, 0, H * .3, 330, A, .28, 200); luce(c, W, H * .3, 330, B, .28, 200);
  const oz = H * .5;
  c.strokeStyle = alfa(BIANCO, .12); c.lineWidth = 1.5; c.beginPath();
  for (let i = -10; i <= 10; i++) { c.moveTo(W / 2 + i * 30, oz); c.lineTo(W / 2 + i * 150, H); }
  for (let i = 0; i < 6; i++) { const k = resto(i + t * .25, 6) / 6, y = oz + k * k * (H - oz); c.moveTo(0, y); c.lineTo(W, y); }
  c.stroke();
  const P = 2.2, n = Math.floor(t / P) % 3, size = n + 3, f = (t % P) / P, pop = dolce(fra(f / .22));
  const jugador = (x: number, y: number, col: string, s: number, a: number) => {
    if (a <= 0 || s <= 0) return;
    c.save(); c.translate(x, y); c.scale(s, s); c.globalAlpha = fra(a);
    luce(c, 0, 10, 34, col, .55, 42);
    c.fillStyle = col; cerchio(c, 0, -22, 11); c.fill();
    c.beginPath(); c.roundRect(-17, -8, 34, 36, 12); c.fill();
    c.fillStyle = 'rgba(4,7,14,.35)'; c.beginPath(); c.roundRect(-17, 12, 34, 16, 8); c.fill();
    c.restore();
  };
  for (let i = 0; i < size; i++) {
    const e = dolce(fra((f - i * .055) / .2)), y = H * .25 + (i - (size - 1) / 2) * 25;
    jugador(W * .2 - (1 - e) * 70, y, A, .5, .25 + e * .75);
    jugador(W * .8 + (1 - e) * 70, y, B, .5, .25 + e * .75);
  }
  c.save(); c.translate(W / 2, H * .31); c.scale(.8 + pop * .2, .8 + pop * .2);
  luce(c, 0, -8, 90, BIANCO, .16, 60);
  testo(c, `${size}V${size}`, 0, 22, "800 68px 'Exo 2 Variable'", BIANCO, 'center');
  c.restore();
  linea(c, alfa(A, .45), 2, W * .32, H * .12, W * .35, H * .5);
  linea(c, alfa(B, .45), 2, W * .68, H * .12, W * .65, H * .5);
  testo(c, 'A', W * .34, H * .12, "700 24px 'Rajdhani'", A, 'center');
  testo(c, 'B', W * .66, H * .12, "700 24px 'Rajdhani'", B, 'center');
  testo(c, en ? 'ROTATING MAPS · PICK TEAM A OR B' : 'MAPPE IN ROTAZIONE · SCEGLI SQUADRA A O B', W - 26, 26, "700 19px 'Chakra Petch'", B, 'right');
}

export interface Voce { scena: (q: Quadro) => void; nome: [string, string]; sotto: [string, string]; colore: string; font: string; entra: 'lucido' | 'disturbo' | 'onda' | 'battito'; foto?: boolean }
// Colori e caratteri sono quelli del menu F5 (src/lib/theme.ts e src/themes.css).
export const VOCI: Record<string, Voce> = {
  rpfull: { scena: rpfull, nome: ['FULL RP', 'FULL RP'], sotto: ['VIVI IL TUO PERSONAGGIO', 'LIVE YOUR CHARACTER'], colore: '#10b981', font: "800 $px 'Plus Jakarta Sans Variable'", entra: 'lucido' },
  rpsemi: { scena: rpsemi, nome: ['SEMI RP', 'SEMI RP'], sotto: ['LA STESSA CITTÀ, PIÙ LIBERA', 'SAME CITY, MORE FREEDOM'], colore: '#c084fc', font: "900 $px 'Saira Variable'", entra: 'onda' },
  arena: { scena: arena, nome: ['ARENA PVP', 'ARENA PVP'], sotto: ['TUTTI CONTRO TUTTI', 'FREE FOR ALL'], colore: '#ff2a5f', font: "700 $px 'Barlow Condensed'", entra: 'battito', foto: true },
  rush: { scena: rush, nome: ['RUSH DISTRICT', 'RUSH DISTRICT'], sotto: ['RAPINA E SCAPPA', 'ROB AND RUN'], colore: '#ff5b5b', font: "800 $px 'Exo 2 Variable'", entra: 'disturbo' },
  gungame: { scena: gungame, nome: ['GUNGAME', 'GUNGAME'], sotto: ["UN'ARMA PER OGNI LIVELLO", 'ONE GUN PER LEVEL'], colore: '#ffd23f', font: "400 $px 'Russo One'", entra: 'battito', foto: true },
  duello: { scena: duello, nome: ['DUELLO', 'DUEL'], sotto: ['UNO CONTRO UNO', 'ONE ON ONE'], colore: '#ff8aa0', font: "700 $px 'Rajdhani'", entra: 'lucido' },
  gangwar: { scena: gangwar, nome: ['GANG WAR', 'GANG WAR'], sotto: ['CONQUISTA LE TRE ZONE', 'TAKE THE THREE ZONES'], colore: '#fb923c', font: "900 $px 'Exo 2 Variable'", entra: 'disturbo', foto: true },
  battleroyale: { scena: battleroyale, nome: ['BATTLE ROYALE', 'BATTLE ROYALE'], sotto: ["VINCE L'ULTIMO IN PIEDI", 'LAST ONE STANDING WINS'], colore: '#ffc35a', font: "700 $px 'Teko Variable'", entra: 'lucido' },
  extraction: { scena: extraction, nome: ['EXTRACTION', 'EXTRACTION'], sotto: ['PRENDI TUTTO ED ESCI VIVO', 'GRAB IT ALL, GET OUT ALIVE'], colore: '#f59a23', font: "700 $px 'IBM Plex Mono'", entra: 'disturbo', foto: true },
  survival: { scena: survival, nome: ['ZOMBIE', 'ZOMBIE'], sotto: ['RESISTI ALLE ONDATE', 'SURVIVE THE WAVES'], colore: '#b5f03c', font: "700 $px 'Quantico'", entra: 'disturbo' },
  aimlab: { scena: aimlab, nome: ['AIM LAB', 'AIM LAB'], sotto: ['ALLENA LA MIRA', 'TRAIN YOUR AIM'], colore: '#22d3ee', font: "800 $px 'JetBrains Mono Variable'", entra: 'battito' },
  drift: { scena: drift, nome: ['DRIFT', 'DRIFT'], sotto: ['DERAPA E MOLTIPLICA', 'SLIDE AND MULTIPLY'], colore: '#2fd6ee', font: "900 $px 'Orbitron Variable'", entra: 'onda' },
  ipower: { scena: ipower, nome: ['IPOWER', 'IPOWER'], sotto: ['DUELLI IN AUTO CON EMP', 'CAR DUELS WITH EMP'], colore: '#6db0ff', font: "800 $px 'Syne Variable'", entra: 'disturbo', foto: true },
  sport: { scena: sport, nome: ['CALCIO', 'FOOTBALL'], sotto: ['DA 1 CONTRO 1 A 5 CONTRO 5', 'FROM 1 V 1 TO 5 V 5'], colore: '#4ade80', font: "700 $px 'Chakra Petch'", entra: 'onda' },
  gta1: { scena: gta1, nome: ['GTA ALLE ORIGINI', 'GTA ORIGINS'], sotto: ["LOS SANTOS DALL'ALTO", 'LOS SANTOS FROM ABOVE'], colore: '#facc15', font: "400 $px 'Russo One'", entra: 'battito' },
  pvp: { scena: pvp, nome: ['PVP MAPPE', 'PVP MAPS'], sotto: ['MAPPA · ARMA · 1V1 2V2 3V3', 'MAP · WEAPON · 1V1 2V2 3V3'], colore: '#f97316', font: "700 $px 'Barlow Condensed'", entra: 'battito' },
  pvpsquadre: { scena: pvpsquadre, nome: ['PVP SQUADRE', 'PVP TEAMS'], sotto: ['3V3 · 4V4 · 5V5 · MAPPE IN ROTAZIONE', '3V3 · 4V4 · 5V5 · ROTATING MAPS'], colore: '#e879f9', font: "700 $px 'Rajdhani'", entra: 'onda' },
};

/** Titolo uguale per posto e leggibilita', diverso per carattere, colore e movimento. */
export function titolo(q: Quadro, v: Voce) {
  const { c, W, H, t, en, logo } = q, k = en ? 1 : 0, nome = v.nome[k];
  const g = c.createLinearGradient(0, H * .42, 0, H); g.addColorStop(0, 'rgba(5,8,18,0)'); g.addColorStop(.42, 'rgba(5,8,18,.78)'); g.addColorStop(1, 'rgba(5,8,18,.94)'); c.fillStyle = g; c.fillRect(0, H * .42, W, H * .58);
  c.globalAlpha = .55; c.fillStyle = NAVY; c.beginPath(); c.roundRect(20, 20, 172, 48, 10); c.fill(); c.globalAlpha = 1; c.drawImage(logo, 34, 30, 144, 144 * logo.height / logo.width);
  let px = 132; c.font = v.font.replace('$px', px + 'px'); const w0 = c.measureText(nome).width; px = Math.min(px, Math.floor(px * (W - 68) / w0)); const f = v.font.replace('$px', px + 'px'); c.font = f; const w = c.measureText(nome).width, y = H - 62, x = 34, s = t % 5;
  c.textAlign = 'left'; c.textBaseline = 'alphabetic'; c.fillStyle = BIANCO;
  if (v.entra === 'onda') { let ax = x; [...nome].forEach((l, i) => { const e = Math.max(0, Math.sin(t * 2.2 - i * .55)) ** 6; c.fillStyle = mescola(BIANCO, v.colore, e); c.fillText(l, ax, y - e * 9); ax = x + c.measureText(nome.slice(0, i + 1)).width; }); }
  else if (v.entra === 'disturbo' && s < .32) { const d = Math.floor(t * 28); for (let i = 0; i < 5; i++) { const a = px * .95 / 5, dx = (caso(d + i) - .5) * 26; c.save(); c.beginPath(); c.rect(0, y - px * .8 + i * a, W, a); c.clip(); c.fillStyle = TEAL; c.fillText(nome, x + dx - 5, y); c.fillStyle = CORALLO; c.fillText(nome, x + dx + 5, y); c.fillStyle = BIANCO; c.fillText(nome, x + dx, y); c.restore(); } }
  else if (v.entra === 'battito') { const e = Math.exp(-(t % 1.5) * 5); luce(c, x + w / 2, y - px * .33, w * .62, v.colore, e * .5, px * .9); c.fillText(nome, x, y); }
  else c.fillText(nome, x, y);
  if (v.entra === 'lucido') { const bx = x + (s / 1.6) * (w + 160) - 80; if (s < 1.6) { const l = c.createLinearGradient(bx - 55, 0, bx + 55, 30); l.addColorStop(0, alfa(v.colore, 0)); l.addColorStop(.5, v.colore); l.addColorStop(1, alfa(v.colore, 0)); c.fillStyle = l; c.fillText(nome, x, y); } }
  const lw = W - 68, a = dolce(fra(resto(t, 7) / 1.2)); c.fillStyle = 'rgba(255,255,255,.16)'; c.fillRect(x, H - 48, lw, 5); c.fillStyle = v.colore; c.fillRect(x, H - 48, lw * a, 5); luce(c, x + lw * resto(t * .28, 1), H - 45.5, 38, v.colore, .95, 14);
  c.letterSpacing = '3px'; testo(c, v.sotto[k], x, H - 16, "700 23px 'Chakra Petch'", v.colore); c.letterSpacing = '0px';
}
