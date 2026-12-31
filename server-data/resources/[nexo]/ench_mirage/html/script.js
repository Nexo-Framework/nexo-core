// Cruscotto delle moto. Il client manda i valori circa 30 volte al secondo, qui si disegna a ogni fotogramma avvicinandosi a quei valori.
(() => {
  const NS = 'http://www.w3.org/2000/svg', el = (id) => document.getElementById(id);
  const add = (to, tag, at) => { const e = document.createElementNS(NS, tag); for (const k in at) e.setAttribute(k, at[k]); to.appendChild(e); return e; };
  const SEGMENTS = 60, LEFT = 336, WIDTH = 328;
  let top = 15000, full = 15000, shown = false, frame = 0, last = 0;
  const goal = { rpm: 0, speed: 0, gear: 0, clutch: 0, front: 0, rear: 0, gas: 0, steer: 0, stalled: false, locked: false, manual: true };
  const now = { rpm: 0, clutch: 0, front: 0, rear: 0, gas: 0, steer: 0 };
  // Colpo di pedale a ogni cambiata: verso (1 su, -1 giu') e momento in cui e' partito.
  const kick = { way: 0, at: 0, gear: null };
  const travel = (ms) => ms < 60 ? ms / 60 : ms < 150 ? 1 : Math.max(0, 1 - (ms - 150) / 130);
  const step = (gear) => gear < 0 ? 0 : gear === 0 ? -1 : gear; // N sta tra la prima e la retro
  const segments = [], leds = [], written = {};

  function build() {
    for (const id of ['tacho', 'scale', 'leds']) el(id).textContent = '';
    segments.length = leds.length = 0;
    const step = WIDTH / SEGMENTS;
    // La scala cresce verso destra: si legge anche con la coda dell'occhio.
    const roof = (i) => 74 - 22 * Math.pow(i / SEGMENTS, 1.6);
    for (let i = 0; i < SEGMENTS; i++) {
      const x = LEFT + i * step, at = (i + 0.5) / SEGMENTS * full;
      const p = add(el('tacho'), 'path', { d: `M${x} 98V${roof(i)}L${x + step - 1.4} ${roof(i + 1)}V98z` });
      p.className.baseVal = at > top * 0.955 ? 'red' : at > top * 0.83 ? 'hi' : '';
      segments.push(p);
    }
    for (let k = 0; k <= full / 1000; k++) {
      if (k % 2) continue;
      const t = add(el('scale'), 'text', { x: LEFT + (k * 1000 / full) * WIDTH, y: 114 });
      t.textContent = k; if (k * 1000 > top * 0.955) t.className.baseVal = 'red';
    }
    for (let i = 0; i < 10; i++) { const c = add(el('leds'), 'circle', { cx: 410 + i * 20, cy: 34, r: 5.5 }); c.className.baseVal = i > 7 ? 'red' : i > 4 ? 'hi' : ''; leds.push(c); }
  }

  // Si tocca la pagina solo quando un valore cambia davvero.
  const write = (key, value, apply) => { if (written[key] !== value) { written[key] = value; apply(value); } };
  const lamp = (id, on) => write(id, on, (v) => el(id).classList.toggle('on', v));

  function draw(t) {
    frame = 0;
    if (!shown) return;
    const dt = Math.min(0.1, (t - last) / 1000 || 0.016); last = t;
    for (const k in now) now[k] += (goal[k] - now[k]) * Math.min(1, dt * (k === 'steer' ? 12 : 28));
    const lit = Math.round(now.rpm / full * SEGMENTS);
    write('lit', lit, (n) => segments.forEach((s, i) => s.classList.toggle('on', i < n)));
    const share = (now.rpm - top * 0.76) / (top * 0.2), flash = now.rpm > top * 0.965 && t % 120 < 60;
    write('leds', flash ? 0 : Math.max(0, Math.min(10, Math.ceil(share * 10))), (n) => leds.forEach((s, i) => s.classList.toggle('on', i < n)));
    write('rpm', Math.round(now.rpm / 50) * 50, (v) => { el('rpm').textContent = v; });
    write('speed', goal.speed, (v) => { el('speed').textContent = v; });
    write('gear', goal.gear, (v) => { el('gear').textContent = v < 0 ? 'N' : v === 0 ? 'R' : v; el('gear').classList.toggle('n', v < 0); });
    write('cut', now.rpm > top * 0.965, (v) => el('gear').classList.toggle('cut', v));
    write('mode', goal.manual, (v) => { el('mode').textContent = v ? 'MANUAL' : 'AUTO'; });
    lamp('l-clutch', goal.clutch > 0.1); lamp('l-brake', goal.front > 0.05 || goal.rear > 0.05); lamp('l-stop', goal.stalled);
    write('a-clutch', now.clutch.toFixed(2), (v) => { el('clutch').style.transform = `rotate(${-9 * v}deg)`; });
    write('a-brake', now.front.toFixed(2), (v) => { el('brake').style.transform = `rotate(${9 * v}deg)`; });
    write('a-pedal', now.rear.toFixed(2), (v) => { el('pedal').style.transform = `rotate(${11 * v}deg)`; el('disc').setAttribute('opacity', v * 0.75); });
    write('locked', goal.locked, (v) => { el('rear').textContent = v ? 'LOCK' : 'REAR'; el('rear').classList.toggle('on', v); });
    const push = kick.way * travel(t - kick.at);
    write('a-shift', push.toFixed(2), (v) => { el('shifter').style.transform = `rotate(${12 * v}deg)`; el('s-up').classList.toggle('on', v > 0.05); el('s-down').classList.toggle('on', v < -0.05); });
    write('a-gas', now.gas.toFixed(2), (v) => { el('gas').style.transform = `translateY(${16 * v}px)`; });
    write('a-steer', now.steer.toFixed(1), (v) => { el('bars').style.transform = `rotate(${-v * 0.3}deg)`; });
    frame = requestAnimationFrame(draw);
  }

  window.addEventListener('message', ({ data }) => {
    if (data && data.action === 'hudPosto') { // da F7: si aggiunge al posto di fabbrica (style.css)
      const m = el('moto').style;
      m.transform = data.x || data.y || data.r || data.s !== 100 ? `translateX(-50%) translate(${data.x / 10}vw, ${data.y / 10}vh) rotate(${data.r}deg) scale(${data.s / 100})` : '';
      m.filter = data.off ? `opacity(${data.off === 2 ? 0.3 : 0})` : '';
      return;
    }
    if (!data || data.action !== 'moto') return;
    if (data.max && data.max !== top) { top = data.max; full = Math.ceil(top / 1000) * 1000; written.lit = written.leds = undefined; build(); }
    if (!data.show) kick.gear = null;
    if (data.show !== shown) { shown = data.show; el('moto').classList.toggle('off', !shown); }
    if (!shown) return;
    if (kick.gear !== null && data.gear !== kick.gear) { kick.way = step(data.gear) > step(kick.gear) ? 1 : -1; kick.at = performance.now(); }
    kick.gear = data.gear;
    Object.assign(goal, data);
    if (!frame) { last = performance.now(); frame = requestAnimationFrame(draw); }
  });
  build();
})();
