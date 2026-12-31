// Cinque riquadri Nexo 6 per i cartelloni di RB Ring. Stessi colori dell'Internet Café e della Cyber Bar.
// EN: five animated Nexo 6 tiles for the RB Ring billboards.
const NAVY = '#0a1022', CORAL = '#ff5a5f', TEAL = '#21c7c4', WHITE = '#f7f8ff', TAU = Math.PI * 2, RAPPORTO = 179 / 900;
const tela = id => document.getElementById(id).getContext('2d', { alpha: false });
const onda = tela('onda'), corsa = tela('corsa'), corto = tela('corto'), breve = tela('breve'), giri = tela('giri');
const logo = new Image();
const caso = i => { const v = Math.sin(i * 127.1 + 311.7) * 43758.5453; return v - Math.floor(v); };
const alfa = a => Math.round(Math.max(0, Math.min(1, a)) * 255).toString(16).padStart(2, '0');

function marchio(c, x, w) { const g = c.createLinearGradient(x, 0, x + w, 0); g.addColorStop(0, TEAL); g.addColorStop(1, CORAL); return g; }
function alone(c, x, y, r, col, a) { const g = c.createRadialGradient(x, y, 0, x, y, r); g.addColorStop(0, col + alfa(a)); g.addColorStop(1, col + '00'); c.fillStyle = g; c.fillRect(x - r, y - r, r * 2, r * 2); }

// Bordo al neon con le luci che corrono: si vede da lontano e tiene insieme tutti i cartelloni.
function neon(c, W, H, s, t) {
  c.strokeStyle = marchio(c, 0, W); c.globalAlpha = .35; c.lineWidth = s * 2.4; c.strokeRect(s, s, W - s * 2, H - s * 2);
  c.globalAlpha = 1; c.lineWidth = s; c.strokeRect(s, s, W - s * 2, H - s * 2);
  const giro = 2 * (W + H), n = W > 1500 ? 6 : 3;
  for (let i = 0; i < n; i++) { let d = (t * 640 + i * giro / n) % giro, x, y; if (d < W) [x, y] = [d, s]; else if ((d -= W) < H) [x, y] = [W - s, d]; else if ((d -= H) < W) [x, y] = [W - d, H - s]; else [x, y] = [s, H - (d - W)]; alone(c, x, y, 58, WHITE, 1); }
}

// Riflesso che passa solo sulle lettere: il logo si copia in una tela sua.
const lampo = document.createElement('canvas'); lampo.width = 900; lampo.height = 179; const lc = lampo.getContext('2d');
function scritta(c, cx, cy, w, k) {
  const h = w * RAPPORTO, x = cx - w / 2, y = cy - h / 2;
  c.drawImage(logo, x, y, w, h);
  if (!(k > 0 && k < 1)) return;
  lc.globalCompositeOperation = 'source-over'; lc.clearRect(0, 0, 900, 179); lc.drawImage(logo, 0, 0); lc.globalCompositeOperation = 'source-in';
  const g = lc.createLinearGradient(k * 1200 - 260, 0, k * 1200, 70); g.addColorStop(0, 'rgba(33,199,196,0)'); g.addColorStop(.5, 'rgba(120,255,250,.95)'); g.addColorStop(1, 'rgba(255,90,95,0)');
  lc.fillStyle = g; lc.fillRect(0, 0, 900, 179); c.drawImage(lampo, x, y, w, h);
}
const passa = (t, ogni, dopo) => ((t + dopo) % ogni) / 1.3;

// Freccia piena a V, in avanti.
function freccia(c, x, y, h, col, a) { const p = h * .5; c.globalAlpha = a; c.fillStyle = col; c.beginPath(); c.moveTo(x, y - h / 2); c.lineTo(x + p, y - h / 2); c.lineTo(x + p * 2, y); c.lineTo(x + p, y + h / 2); c.lineTo(x, y + h / 2); c.lineTo(x + p, y); c.closePath(); c.fill(); c.globalAlpha = 1; }

function fondo(c, W, H, t) {
  const f = c.createLinearGradient(0, 0, W, 0); f.addColorStop(0, '#0e5560'); f.addColorStop(.36, NAVY); f.addColorStop(.64, NAVY); f.addColorStop(1, '#7c2838'); c.fillStyle = f; c.fillRect(0, 0, W, H);
  alone(c, W * (.5 + .42 * Math.sin(t * .5)), H / 2, H * 1.9, TEAL, .3); alone(c, W * (.5 - .42 * Math.sin(t * .5)), H / 2, H * 1.9, CORAL, .3);
}

function disegnaOnda(t) { // due onde di luce che scorrono dietro tre loghi
  const c = onda, W = 2048, H = 160;
  fondo(c, W, H, t);
  for (let k = 0; k < 5; k++) {
    c.strokeStyle = k % 2 ? CORAL : TEAL; c.lineWidth = 2 + k % 3; c.globalAlpha = .55; c.beginPath();
    for (let x = 0; x <= W; x += 16) { const y = H / 2 + Math.sin(x / (150 + k * 34) + t * (1.4 + k * .23) + k * 1.7) * (30 + k * 9); x ? c.lineTo(x, y) : c.moveTo(x, y); }
    c.stroke();
  }
  c.globalAlpha = 1;
  for (const [x, w, d] of [[W / 2, 560, 0], [330, 380, 4.4], [W - 330, 380, .6]]) { const o = c.createRadialGradient(x, H / 2, 0, x, H / 2, w * .62); o.addColorStop(0, NAVY + 'd8'); o.addColorStop(.75, NAVY + '90'); o.addColorStop(1, NAVY + '00'); c.fillStyle = o; c.fillRect(x - w * .62, 0, w * 1.24, H); scritta(c, x, H / 2, w, passa(t, 5, d)); }
  neon(c, W, H, 5, t);
}

const scie = Array.from({ length: 46 }, (_, i) => ({ y: 14 + caso(i) * 132, v: 700 + caso(i + 60) * 1100, l: 90 + caso(i + 30) * 240, x: caso(i + 9) * 2600 }));
function disegnaCorsa(t) { // velocita': scie, frecce che si accendono verso il centro e il logo
  const c = corsa, W = 2048, H = 160;
  fondo(c, W, H, t);
  for (const [i, s] of scie.entries()) { const x = (s.x + t * s.v) % 2600 - 300, g = c.createLinearGradient(x, 0, x + s.l, 0), col = i % 2 ? CORAL : TEAL; g.addColorStop(0, col + '00'); g.addColorStop(1, col + 'cc'); c.fillStyle = g; c.fillRect(x, s.y, s.l, 3); }
  const luce = i => .16 + .84 * Math.pow(Math.max(0, Math.cos(t * 5 - i * .75)), 3);
  for (let i = 0; i < 7; i++) {
    freccia(c, 60 + i * 88, H / 2, 92, TEAL, luce(i));
    c.save(); c.translate(W, 0); c.scale(-1, 1); freccia(c, 60 + i * 88, H / 2, 92, CORAL, luce(i)); c.restore();
  }
  const o = c.createLinearGradient(W / 2 - 400, 0, W / 2 + 400, 0); o.addColorStop(0, NAVY + '00'); o.addColorStop(.12, NAVY + 'e0'); o.addColorStop(.88, NAVY + 'e0'); o.addColorStop(1, NAVY + '00'); c.fillStyle = o; c.fillRect(W / 2 - 400, 0, 800, H);
  scritta(c, W / 2, H / 2, 580, passa(t, 4, 0));
  neon(c, W, H, 5, t + 1);
}

function disegnaCorto(c, W, w, t) { // logo che respira tra due file di scacchi che scorrono
  const H = 200, q = 14, passo = (t * 60) % (q * 2);
  fondo(c, W, H, t);
  for (let r = 0; r < 2; r++) for (let x = -q * 2; x < W + q * 2; x += q * 2) { c.fillStyle = WHITE; c.globalAlpha = .82; const o = r ? q : 0; c.fillRect(x + passo + o, 14 + r * q, q, q); c.fillRect(x - passo + q * 2 + o, H - 14 - (r + 1) * q, q, q); }
  c.globalAlpha = 1;
  alone(c, W / 2, H / 2, W * .4, TEAL, .16 + .08 * Math.sin(t * 2));
  scritta(c, W / 2, H / 2, w * (1 + .015 * Math.sin(t * 2)), passa(t, 4.5, W / 500));
  neon(c, W, H, 6, t);
}

function disegnaGiri(t) { // anelli tecnici ai lati, come il contagiri che sale
  const c = giri, W = 1000, H = 200;
  fondo(c, W, H, t);
  for (const [x, col, v] of [[112, TEAL, 1], [W - 112, CORAL, -1]]) {
    c.strokeStyle = col;
    for (const [r, w, k, n] of [[78, 9, .9, 5], [60, 3, -1.5, 18], [42, 6, 1.4, 3]]) { c.lineWidth = w; for (let i = 0; i < n; i++) { const a = t * k * v + i * TAU / n; c.beginPath(); c.arc(x, H / 2, r, a, a + Math.PI * 1.2 / n); c.stroke(); } }
    alone(c, x, H / 2, 46, WHITE, .35 + .3 * Math.sin(t * 5));
  }
  const m = .5 + .5 * Math.sin(t * 1.1), rw = 560 * (.35 + .65 * m); c.fillStyle = marchio(c, W / 2 - 280, 560); c.fillRect(W / 2 - rw / 2, 164, rw, 7); c.fillRect(W / 2 - rw / 2, 29, rw, 7);
  scritta(c, W / 2, H / 2, 560, passa(t, 5, 2));
  neon(c, W, H, 6, t + 2);
}

const tutto = t => { disegnaOnda(t); disegnaCorsa(t); disegnaCorto(corto, 1000, 560, t); disegnaCorto(breve, 640, 470, t); disegnaGiri(t); };
let muovi = true;
addEventListener('message', e => { if (e.data && typeof e.data.muovi === 'boolean') muovi = e.data.muovi; });
const fermo = new URLSearchParams(location.search).get('t'); // ?t=1.5: un solo disegno, per le prove
logo.onload = () => {
  tutto(fermo === null ? 0 : +fermo);
  if (fermo !== null) { document.title = 'pronta'; return; }
  let ultimo = 0;
  requestAnimationFrame(function passo(ora) { requestAnimationFrame(passo); if (!muovi || ora - ultimo < 38) return; ultimo = ora; tutto(ora / 1000); });
  setTimeout(() => fetch('https://nexo_rbring/pronta', { method: 'POST', body: '{}' }).catch(() => {}), 500);
};
logo.src = 'nexo6.png';
