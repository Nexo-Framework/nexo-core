// Tre riquadri Nexo 6 per la facciata dell'Internet Café. "gira" e "anelli" vengono dai banner delle moto della Cyber Bar (nexo_cyber/ui/schermi.js).
const NAVY = '#0a1022', CORAL = '#ff5a5f', TEAL = '#21c7c4', WHITE = '#f7f8ff', TAU = Math.PI * 2;
const tela = id => document.getElementById(id).getContext('2d', { alpha: false });
const grande = tela('grande'), gira = tela('gira'), anelli = tela('anelli');
const logo = new Image();
const caso = i => { const v = Math.sin(i * 127.1 + 311.7) * 43758.5453; return v - Math.floor(v); };

function marchio(c, x, w) { const g = c.createLinearGradient(x, 0, x + w, 0); g.addColorStop(0, TEAL); g.addColorStop(1, CORAL); return g; }
function alone(c, x, y, r, col, a) { const g = c.createRadialGradient(x, y, 0, x, y, r); g.addColorStop(0, col + Math.round(a * 255).toString(16).padStart(2, '0')); g.addColorStop(1, col + '00'); c.fillStyle = g; c.fillRect(x - r, y - r, r * 2, r * 2); }
function cornice(c, W, H, s) { c.strokeStyle = marchio(c, 0, W); c.lineWidth = s; c.strokeRect(s / 2, s / 2, W - s, H - s); }
function rete(c, p, lungo) {
  for (let i = 0; i < p.length; i++) {
    c.fillStyle = c.strokeStyle = p[i][2]; c.globalAlpha = .9; c.fillRect(p[i][0] - 2.5, p[i][1] - 2.5, 5, 5);
    for (let j = i + 1; j < p.length; j++) { const d = Math.hypot(p[i][0] - p[j][0], p[i][1] - p[j][1]); if (d < lungo) { c.globalAlpha = (1 - d / lungo) * .55; c.beginPath(); c.moveTo(p[i][0], p[i][1]); c.lineTo(p[j][0], p[j][1]); c.stroke(); } }
  }
  c.globalAlpha = 1;
}

// Riflesso che passa solo sulle lettere: il logo si copia una volta in una tela sua.
const lampo = document.createElement('canvas'); lampo.width = 900; lampo.height = 179; const lc = lampo.getContext('2d');
function riflesso(c, x, y, w, h, k) {
  lc.globalCompositeOperation = 'source-over'; lc.clearRect(0, 0, 900, 179); lc.drawImage(logo, 0, 0, 900, 179); lc.globalCompositeOperation = 'source-in';
  const g = lc.createLinearGradient(k * 1200 - 260, 0, k * 1200, 70); g.addColorStop(0, 'rgba(33,199,196,0)'); g.addColorStop(.5, 'rgba(120,255,250,.95)'); g.addColorStop(1, 'rgba(255,90,95,0)');
  lc.fillStyle = g; lc.fillRect(0, 0, 900, 179); c.drawImage(lampo, x, y, w, h);
}

const nodi = Array.from({ length: 54 }, (_, i) => ({ x: caso(i) * 2160, y: caso(i + 90) * 512, a: i * 2.4, v: 10 + i % 5 * 5 }));
function disegnaGrande(t) {
  const c = grande, W = 2048, H = 512;
  const f = c.createLinearGradient(0, 0, W, 0); f.addColorStop(0, '#0b3a48'); f.addColorStop(.32, NAVY); f.addColorStop(.68, NAVY); f.addColorStop(1, '#5a2030'); c.fillStyle = f; c.fillRect(0, 0, W, H);
  c.lineWidth = 2; rete(c, nodi.map(o => { const x = (o.x + t * o.v) % 2160 - 56; return [x, o.y + Math.sin(t * .6 + o.a) * 20, x < W / 2 ? TEAL : CORAL]; }), 190);
  alone(c, W / 2 - 380, H / 2, 420, TEAL, .22 + Math.sin(t * 1.3) * .05); alone(c, W / 2 + 480, H / 2, 420, CORAL, .24 + Math.sin(t * 1.3 + 2) * .05);
  const w = 1480, h = w * 179 / 900, x = (W - w) / 2, y = (H - h) / 2 - 14;
  const om = c.createLinearGradient(x - 160, 0, x + w + 160, 0); om.addColorStop(0, NAVY + '00'); om.addColorStop(.12, NAVY + 'a0'); om.addColorStop(.88, NAVY + 'a0'); om.addColorStop(1, NAVY + '00'); c.fillStyle = om; c.fillRect(x - 160, 10, w + 320, H - 20);
  c.drawImage(logo, x, y, w, h);
  const k = (t % 5) / 1.6; if (k < 1) riflesso(c, x, y, w, h, k);
  // Riga del marchio che si apre dal centro e respira
  const m = .7 + .3 * Math.sin(t * .9), rw = w * m; c.fillStyle = marchio(c, x, w); c.fillRect(W / 2 - rw / 2, y + h + 42, rw, 12);
  // Luci che corrono sul bordo
  cornice(c, W, H, 10);
  const giro = 2 * (W + H); for (let i = 0; i < 4; i++) { let d = (t * 520 + i * giro / 4) % giro, px, py; if (d < W) [px, py] = [d, 5]; else if ((d -= W) < H) [px, py] = [W - 5, d]; else if ((d -= H) < W) [px, py] = [W - d, H - 5]; else [px, py] = [5, H - (d - W)]; alone(c, px, py, 90, WHITE, .95); }
}

const punti = Array.from({ length: 30 }, (_, i) => ({ x: (i * 131) % 800, y: (i * 97) % 440, a: i * 2.4, v: 6 + i % 5 * 3 }));
function disegnaGira(t) { // il logo ruota su se stesso, con spessore, davanti a una rete di punti
  const c = gira, W = 768, H = 440, cy = H / 2;
  c.fillStyle = NAVY; c.fillRect(0, 0, W, H); alone(c, W / 2, cy, 400, TEAL, .42);
  c.lineWidth = 1.5; rete(c, punti.map(o => [(o.x + t * o.v) % 800 - 16, o.y + Math.sin(t * .6 + o.a) * 14, TEAL]), 130);
  // Un giro ogni 6 secondi, fermo di fronte per meta' del tempo cosi' si legge. Oltre il taglio la scritta riparte dritta, mai a specchio.
  const q = (t % 6) / 6, ang = q < .5 ? 0 : (1 - Math.cos((q - .5) * 2 * Math.PI)) / 2 * Math.PI, cs = Math.cos(ang), w = 640, h = w * 179 / 900, larg = Math.max(.02, Math.abs(cs)), lato = Math.sin(ang) * (cs < 0 ? -1 : 1);
  for (let k = 9; k >= 0; k--) { c.save(); c.translate(W / 2 + lato * k * 3.2, cy); c.scale(larg, 1); if (k) c.filter = `brightness(${.28 + (9 - k) * .02})`; c.drawImage(logo, -w / 2, -h / 2, w, h); c.restore(); }
  cornice(c, W, H, 8);
}
function disegnaAnelli(t) { // anelli tecnici che girano, fascio di luce e piccolo disturbo digitale
  const c = anelli, W = 768, H = 440, cy = H / 2;
  c.fillStyle = '#150b1c'; c.fillRect(0, 0, W, H);
  c.strokeStyle = 'rgba(255,90,95,.16)'; c.lineWidth = 1; for (let x = -((t * 24) % 48); x < W; x += 48) { c.beginPath(); c.moveTo(x, 0); c.lineTo(x, H); c.stroke(); } for (let y = 28; y < H; y += 48) { c.beginPath(); c.moveTo(0, y); c.lineTo(W, y); c.stroke(); }
  c.save(); c.translate(W / 2, cy);
  [[150, 10, .5, CORAL, 5], [124, 3, -.9, TEAL, 24], [178, 4, -.35, '#ff8a5c', 3], [206, 14, .22, CORAL, 40]].forEach(([r, w, v, col, n]) => { c.strokeStyle = col; c.lineWidth = w; c.globalAlpha = .75; for (let i = 0; i < n; i++) { const a = t * v * 2 + i * TAU / n; c.beginPath(); c.arc(0, 0, r, a, a + Math.PI * 1.15 / n); c.stroke(); } });
  c.restore(); c.globalAlpha = 1;
  const w = 640, h = w * 179 / 900, x = (W - w) / 2, y = cy - h / 2, s = t % 4;
  c.fillStyle = 'rgba(21,11,28,.66)'; c.fillRect(0, y - 14, W, h + 28); c.drawImage(logo, x, y, w, h);
  if (s < .35) for (let i = 0; i < 6; i++) { const fy = Math.floor(i / 6 * 179), fh = Math.ceil(179 / 6), dx = Math.sin(t * 90 + i * 7) * 26; c.fillStyle = '#150b1c'; c.fillRect(x - 4, y + fy * h / 179, w + 8, fh * h / 179); c.drawImage(logo, 0, fy, 900, fh, x + dx, y + fy * h / 179, w, fh * h / 179); }
  const bx = ((t * 300) % 1100) - 160, l = c.createLinearGradient(bx, 0, bx + 150, 0); l.addColorStop(0, 'rgba(255,255,255,0)'); l.addColorStop(.5, 'rgba(255,255,255,.3)'); l.addColorStop(1, 'rgba(255,255,255,0)'); c.fillStyle = l; c.fillRect(bx, 0, 150, H);
  cornice(c, W, H, 8);
}

const tutto = t => { disegnaGrande(t); disegnaGira(t); disegnaAnelli(t); };
let muovi = true;
addEventListener('message', e => { if (e.data && typeof e.data.muovi === 'boolean') muovi = e.data.muovi; });
const fermo = new URLSearchParams(location.search).get('t'); // ?t=1.5: un solo disegno, per le prove
logo.onload = () => {
  tutto(fermo === null ? 0 : +fermo);
  if (fermo !== null) return;
  let ultimo = 0;
  requestAnimationFrame(function passo(ora) { requestAnimationFrame(passo); if (!muovi || ora - ultimo < 38) return; ultimo = ora; tutto(ora / 1000); });
  setTimeout(() => fetch('https://nexo_internetcafe/pronta', { method: 'POST', body: '{}' }).catch(() => {}), 500);
};
logo.src = 'nexo6.png';
