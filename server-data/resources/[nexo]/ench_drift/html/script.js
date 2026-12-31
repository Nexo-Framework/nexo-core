// Quattro tachimetri del Drift, ognuno con il suo posto e la sua grandezza (guida F1). Disegni originali: il client manda i valori circa 30 volte al secondo, qui si disegna a ogni fotogramma.
(() => {
  const NS = 'http://www.w3.org/2000/svg', el = (id) => document.getElementById(id);
  const add = (to, tag, at, text) => { const e = document.createElementNS(NS, tag); for (const k in at) e.setAttribute(k, at[k]); if (text !== undefined) e.textContent = text; to.appendChild(e); return e; };
  const at = (cx, cy, r, deg) => { const a = (deg - 90) * Math.PI / 180; return [cx + r * Math.cos(a), cy + r * Math.sin(a)]; };
  const arc = (cx, cy, r, from, to) => { const [x, y] = at(cx, cy, r, from), [X, Y] = at(cx, cy, r, to); return `M${x} ${y}A${r} ${r} 0 ${to - from > 180 ? 1 : 0} 1 ${X} ${Y}`; };
  const RED = 0.88; // zona rossa: ultimo 12% prima del limitatore
  const TOP_SPEED = 280;
  // Riquadro di ogni tachimetro nel disegno: x, y, larghezza, altezza. Gli stessi numeri sono in web/src/lib/dials.ts.
  const BOX = { corsa: [100, 0, 560, 326], doppio: [28, 10, 704, 316], olografico: [80, 60, 600, 266], touge: [100, 76, 586, 250] };
  const UNIT = 0.3 / 330, LOW = 0.98; // a grandezza 100 il disegno intero (330) e' alto il 30% dello schermo

  let top = 7500, full = 8000, style = 'corsa', shown = false, frame = 0, last = 0;
  const goal = { rpm: 0, speed: 0, gear: 1, clutch: 0, brake: 0, gas: 0, hand: false, stalled: false, manual: false, angle: 0, nos: 100, boost: false, score: 0, mult: 1, tyres: [30, 30, 30, 30] };
  const now = { rpm: 0, speed: 0, clutch: 0, brake: 0, gas: 0, nos: 100 };
  const dials = {};
  let strip, edit = false, place = null;
  const luce = window.Olografico(el('luce'));

  const lamps = (to, x, y, gap, w = 74, down = true) => ['c CLUTCH', 'b BRAKE', 'h HAND', 'e ENGINE'].map((s, i) => {
    const [cls, name] = s.split(' '), X = down ? x : x + i * (w + gap), Y = down ? y + i * (22 + gap) : y, g = add(to, 'g', { class: `lamp ${cls}` });
    add(g, 'rect', { x: X, y: Y, width: w, height: 22, rx: 5 }); add(g, 'text', { x: X + w / 2, y: Y + 16.5 }, name); return g;
  });
  const light = (list) => { const on = [goal.clutch > 0.1, goal.brake > 0.05, goal.hand, goal.stalled]; list.forEach((g, i) => g.classList.toggle('on', on[i])); };
  const gearText = () => (goal.gear < 0 ? 'N' : goal.gear === 0 ? 'R' : String(goal.gear));
  const mode = () => (goal.manual ? 'MANUAL' : 'AUTO');
  const hot = () => now.rpm > top * RED;

  // ---------------------------------------------------------------- 1. Corsa
  function corsa(g) {
    const cx = 380, cy = 140, r = 112, from = -130, sweep = 260, len = 2 * Math.PI * r * sweep / 360, deg = (v) => from + v / full * sweep;
    add(g, 'circle', { cx, cy, r: 138, class: 'panel' });
    add(g, 'path', { d: arc(cx, cy, r, from, from + sweep), class: 'track', 'stroke-width': 13 });
    add(g, 'path', { d: arc(cx, cy, r, deg(top * RED), from + sweep), class: 'red', 'stroke-width': 13 });
    const fill = add(g, 'path', { d: arc(cx, cy, r, from, from + sweep), class: 'fill', 'stroke-width': 13, 'stroke-dasharray': len, 'stroke-dashoffset': len });
    for (let v = 0; v <= full; v += 500) {
      const big = v % 1000 === 0, x = v >= top * RED ? ' x' : '', [a, b] = at(cx, cy, 121, deg(v)), [c, d] = at(cx, cy, big ? 131 : 126, deg(v));
      add(g, 'line', { x1: a, y1: b, x2: c, y2: d, class: `tick${x}`, 'stroke-width': big ? 3 : 1.5 });
      if (big) { const [nx, ny] = at(cx, cy, 91, deg(v)); add(g, 'text', { x: nx, y: ny + 7, class: `n m${x}` }, v / 1000); }
    }
    const gear = add(g, 'text', { x: cx, y: cy + 27, class: 'm', 'font-size': 104 });
    const speed = add(g, 'text', { x: cx, y: cy + 78, class: 'm', 'font-size': 50 });
    add(g, 'text', { x: cx, y: cy + 98, class: 'lab m' }, 'km/h');
    const auto = add(g, 'text', { x: cx, y: cy - 62, class: 'lab m' });
    const l = lamps(g, 532, 88, 6);
    return () => {
      fill.setAttribute('stroke-dashoffset', len * (1 - Math.min(1, now.rpm / full))); fill.classList.toggle('hot', hot());
      gear.textContent = gearText(); speed.textContent = goal.speed; auto.textContent = mode(); light(l);
    };
  }

  // ---------------------------------------------------------------- 2. Doppio quadrante
  function doppio(g) {
    const from = -135, sweep = 270, cy = 140, R = 128;
    const face = (cx, max, step, half, label, red) => {
      add(g, 'circle', { cx, cy, r: R, class: 'face' });
      if (red) add(g, 'path', { d: arc(cx, cy, 116, from + red / max * sweep, from + sweep), class: 'band', 'stroke-width': 7 });
      for (let v = 0; v <= max; v += half) {
        const big = v % step === 0, a = from + v / max * sweep, x = red && v >= red ? ' x' : '', [p, q] = at(cx, cy, 120, a), [s, t] = at(cx, cy, big ? 105 : 112, a);
        add(g, 'line', { x1: p, y1: q, x2: s, y2: t, class: `tick${x}`, 'stroke-width': big ? 3 : 1.5 });
        if (big) { const [nx, ny] = at(cx, cy, 87, a); add(g, 'text', { x: nx, y: ny + 6, class: `n m${x}` }, red ? v / 1000 : v); }
      }
      add(g, 'text', { x: cx, y: cy + 62, class: 'lab m' }, label);
      const hand = add(g, 'path', { d: `M${cx - 4} ${cy + 22}L${cx - 1.5} ${cy - 104}h3L${cx + 4} ${cy + 22}z`, class: 'hand' });
      add(g, 'circle', { cx, cy, r: 14, class: 'hub' });
      return (v) => hand.setAttribute('transform', `rotate(${from + Math.min(1.02, v / max) * sweep} ${cx} ${cy})`);
    };
    const rpm = face(158, full, 1000, 500, 'x1000 rpm', top * RED), kmh = face(602, TOP_SPEED, 40, 20, 'km/h', 0);
    add(g, 'rect', { x: 300, y: 28, width: 160, height: 224, rx: 12, class: 'panel' });
    const gear = add(g, 'text', { x: 380, y: 112, class: 'm', 'font-size': 92 }), speed = add(g, 'text', { x: 380, y: 162, class: 'm', 'font-size': 44 }), auto = add(g, 'text', { x: 380, y: 184, class: 'lab m' });
    const a = lamps(g, 304, 196, 4, 74); a.forEach((x, i) => x.setAttribute('transform', `translate(${i % 2 * 78} ${Math.floor(i / 2) * 26 - i * 26})`));
    return () => { rpm(now.rpm); kmh(now.speed); gear.textContent = gearText(); speed.textContent = goal.speed; auto.textContent = mode(); light(a); };
  }

  const segments = (g, n, shape) => Array.from({ length: n }, (_, i) => { const e = add(g, 'path', { d: shape(i), class: 'seg' }); e.classList.toggle('x', (i + 0.5) / n * full > top * RED); return e; });
  const lit = (list) => { const n = Math.round(now.rpm / full * list.length); list.forEach((e, i) => e.classList.toggle('on', i < n)); };

  // ---------------------------------------------------------------- 3. Olografico
  function olografico(g) {
    // La luce (barra, onde, scintille) e' in olografico.js; senza WebGL resta questa barra.
    const seg = luce ? [] : segments(g, 56, (i) => { const x = 114 + i * 9.5, q = (x - 380) / 300; return `M${x} ${115 + 22 * q * q}h7v20h-7z`; });
    if (!luce) g.insertBefore(add(g, 'rect', { x: 92, y: 84, width: 576, height: 194, rx: 14, class: 'panel' }), g.firstChild);
    for (let k = 0; k <= full / 1000; k++) { const x = 114 + k * 1000 / full * 532, q = (x - 380) / 300; add(g, 'text', { x, y: 168 + 22 * q * q, class: `lab m${k * 1000 >= top * RED ? ' x' : ''}` }, k); }
    // Ogni cifra grande ha due ombre sfalsate, rosa e azzurra, come una proiezione.
    const holo = (x, y, cls, size) => { const t = ['g1', 'g2', ''].map((c, i) => add(g, 'text', { x: x + [-2.2, 2.2, 0][i], y, class: `${cls} ${c}`, 'font-size': size })); return (v) => t.forEach((e) => { if (e.textContent !== v) e.textContent = v; }); };
    const gear = holo(380, 262, 'm gear', 96), speed = holo(274, 256, 'r', 72);
    add(g, 'text', { x: 281, y: 256, class: 'lab' }, 'km/h');
    const auto = add(g, 'text', { x: 281, y: 236, class: 'lab' });
    const l = lamps(g, 470, 206, 4, 78); l.forEach((x, i) => x.setAttribute('transform', `translate(${i % 2 * 84} ${Math.floor(i / 2) * 28 - i * 26})`));
    const box = el('auto');
    return (t) => {
      if (luce) luce(t, box.clientWidth, box.clientHeight, { rpm: Math.min(1, now.rpm / full), red: top * RED / full, angle: goal.angle, boost: goal.boost, hot: hot() }); else lit(seg);
      g.classList.toggle('hot', hot()); gear(gearText()); speed(String(goal.speed)); auto.textContent = mode(); light(l);
    };
  }

  // ---------------------------------------------------------------- 4. Touge
  function touge(root) {
    const g = add(root, 'g', { transform: 'translate(62 0) skewX(-13)' });
    add(g, 'rect', { x: 120, y: 78, width: 520, height: 192, rx: 6, class: 'panel' });
    // La scala sale verso il limitatore, come un gradino per ogni tacca.
    const seg = segments(g, 40, (i) => { const h = 22 + 46 * Math.pow(i / 39, 1.7), x = 136 + i * 12.2; return `M${x} 158v${-h}h9.5v${h}z`; });
    for (let k = 0; k <= full / 1000; k += 1) add(g, 'text', { x: 136 + k * 1000 / full * 488, y: 176, class: 'lab m' }, k);
    add(g, 'text', { x: 372, y: 256, class: 'r ghost', 'font-size': 92 }, '888');
    const speed = add(g, 'text', { x: 372, y: 256, class: 'r', 'font-size': 92 }); add(g, 'text', { x: 382, y: 256, class: 'lab' }, 'km/h');
    const gear = add(g, 'text', { x: 176, y: 256, class: 'm gear', 'font-size': 92 });
    const auto = add(g, 'text', { x: 382, y: 212, class: 'lab' });
    const l = lamps(g, 464, 194, 4, 78); l.forEach((x, i) => x.setAttribute('transform', `translate(${i % 2 * 84} ${Math.floor(i / 2) * 30 - i * 26})`));
    return (t) => {
      const over = now.rpm > top * 0.965 && t % 140 < 70; if (over) seg.forEach((e) => e.classList.remove('on')); else lit(seg);
      root.classList.toggle('hot', hot()); gear.textContent = gearText(); speed.textContent = goal.speed; auto.textContent = mode(); light(l);
    };
  }

  // ---------------------------------------------------------------- striscia comune
  const angleColor = (a) => (a < 12 ? '#b4bdc9' : a > 75 ? '#fb7185' : a > 55 ? '#fbbf24' : '#4ade80');
  const tyreColor = (t) => (t < 50 ? '#38bdf8' : t < 90 ? '#4ade80' : t < 110 ? '#fbbf24' : '#f43f5e');
  function buildStrip(g) {
    add(g, 'rect', { x: 100, y: 284, width: 560, height: 40, rx: 10, class: 'panel' });
    const mult = add(g, 'text', { x: 116, y: 312, 'font-size': 24, fill: '#fbbf24' }), score = add(g, 'text', { x: 146, y: 312, 'font-size': 24 });
    const angle = add(g, 'text', { x: 300, y: 312, class: 'r', 'font-size': 24 });
    add(g, 'text', { x: 322, y: 310, class: 'lab' }, 'NOS'); add(g, 'rect', { x: 352, y: 299, width: 120, height: 9, rx: 4, class: 'bar' });
    const nos = add(g, 'rect', { id: 'nos', x: 352, y: 299, width: 120, height: 9, rx: 4 });
    const tyres = [0, 1, 2, 3].map((i) => add(g, 'rect', { x: 496 + i % 2 * 16, y: 289 + Math.floor(i / 2) * 16, width: 9, height: 14, rx: 2.5 }));
    const pedals = ['clutch', 'brake', 'gas'].map((k, i) => { const y = 291 + i * 10; add(g, 'rect', { x: 546, y, width: 98, height: 6, rx: 3, class: 'bar' }); return [k, add(g, 'rect', { id: `p-${k}`, x: 546, y, width: 0, height: 6, rx: 3 })]; });
    return () => {
      const on = goal.score > 0; mult.textContent = on ? `x${goal.mult}` : ''; mult.style.fill = '#fbbf24'; score.textContent = on ? goal.score : '';
      angle.textContent = `${goal.angle}°`; angle.style.fill = angleColor(goal.angle);
      nos.setAttribute('width', Math.max(0, now.nos * 1.2)); nos.classList.toggle('boost', goal.boost);
      tyres.forEach((e, i) => { e.style.fill = tyreColor(goal.tyres[i]); });
      pedals.forEach(([k, e]) => e.setAttribute('width', 98 * now[k]));
    };
  }

  function build() {
    const make = { corsa, doppio, olografico, touge };
    for (const k in make) { el(k).textContent = ''; dials[k] = make[k](el(k)); }
    el('strip').textContent = ''; strip = buildStrip(el('strip')); pick(style);
  }
  const pick = (s) => { style = s; el('auto').dataset.style = s; for (const k in dials) el(k).classList.toggle('show', k === s); seat(); };

  /** Mette il tachimetro al suo posto: place = [x, y, grandezza], centro in millesimi dello schermo; null = in basso al centro. Non esce mai dallo schermo. */
  function seat() {
    const b = BOX[style]; if (!b) return;
    const W = innerWidth, H = innerHeight, k = H * UNIT * (place ? place[2] : 100) / 100, w = b[2] * k, h = b[3] * k, a = el('auto').style;
    const keep = (c, size, all) => (size >= all ? (all - size) / 2 : Math.max(0, Math.min(all - size, c - size / 2)));
    a.width = `${w}px`; a.height = `${h}px`;
    a.left = `${keep(place ? place[0] / 1000 * W : W / 2, w, W)}px`; a.top = `${keep(place ? place[1] / 1000 * H : H * LOW - h / 2, h, H)}px`;
    el('vista').setAttribute('viewBox', b.join(' '));
  }
  window.addEventListener('resize', seat);

  function draw(t) {
    frame = 0;
    if (!shown && !edit) return;
    const dt = Math.max(0, Math.min(0.1, (t - last) / 1000 || 0.016)); last = t;
    for (const k in now) now[k] += (goal[k] - now[k]) * Math.min(1, dt * 26);
    if (dials[style]) dials[style](t);
    strip();
    frame = requestAnimationFrame(draw);
  }

  const DEMO = { rpm: 5200, speed: 96, gear: 3, clutch: 0, brake: 0, gas: 0.8, hand: true, stalled: false, manual: true, angle: 38, nos: 67, boost: false, score: 4820, mult: 3, tyres: [62, 66, 98, 112] };
  const wake = () => {
    el('auto').classList.toggle('off', !(shown || edit) || !dials[style]);
    if ((shown || edit) && !frame) { last = performance.now(); frame = requestAnimationFrame(draw); }
  };
  const same = (a, b) => String(a) === String(b);

  window.addEventListener('message', ({ data }) => {
    if (!data) return;
    if (data.action === 'hudPosto') { // da F7: si aggiunge al posto di fabbrica
      const a = el('auto').style;
      a.transform = data.x || data.y || data.r || data.s !== 100 ? `translate(${data.x / 10}vw, ${data.y / 10}vh) rotate(${data.r}deg) scale(${data.s / 100})` : '';
      a.filter = data.off ? `opacity(${data.off === 2 ? 0.3 : 0})` : '';
      return;
    }
    if (data.action === 'posto') { // da F7: si sposta, con valori finti
      edit = data.edit === true;
      if (edit) { Object.assign(goal, DEMO); place = data.place || null; pick(data.style); }
      return wake();
    }
    if (data.action !== 'auto') return;
    if (data.max && data.max !== top) { top = data.max; full = Math.ceil(top / 1000) * 1000; build(); }
    shown = data.show;
    if (shown && !edit) {
      Object.assign(goal, data);
      const to = data.place || null;
      if (data.style !== style || !same(to, place)) { place = to; pick(data.style); }
    }
    wake();
  });
  build();
})();
