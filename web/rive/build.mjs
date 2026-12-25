// Crea src/assets/icone.riv: le icone animate dell'HUD (vita, giubbotto, fame, sete), scritte da codice nel formato di Rive.
// Uso: node rive/build.mjs. Il file si puo' sostituire con uno disegnato nell'editor di Rive, purche' tenga gli stessi nomi:
// artboard cuore | scudo | cibo | acqua, state machine "hud", ingressi: livello (numero 0-100), colpo e guadagno (trigger).
import { writeFileSync } from 'node:fs';

// ---------------------------------------------------------------- scrittore del formato .riv (versione 7)
const T = { // tipo di oggetto: [codice, { proprieta': [codice, tipo] }]
  Backboard: 23, Artboard: 1, Node: 2, Shape: 3, PointsPath: 16, Cubic: 6, Ellipse: 4, Rectangle: 7, Fill: 20, Stroke: 24, Solid: 18, Clip: 42, Ease: 28,
  Animation: 31, KeyedObject: 25, KeyedProperty: 26, KeyDouble: 30, KeyColor: 37,
  Machine: 53, Number: 56, Trigger: 58, Layer: 57, AnimState: 61, Any: 62, Entry: 63, Exit: 64, Transition: 65, OnTrigger: 68, OnNumber: 70, Blend: 76, BlendAnim: 75,
};
const P = {
  name: [4, 's'], parent: [5, 'u'], width: [7, 'f'], height: [8, 'f'], x: [13, 'f'], y: [14, 'f'], rotation: [15, 'f'], scaleX: [16, 'f'], scaleY: [17, 'f'], opacity: [18, 'f'],
  w: [20, 'f'], h: [21, 'f'], corner: [31, 'f'], closed: [32, 'u'], vx: [24, 'f'], vy: [25, 'f'], inRot: [84, 'f'], inDist: [85, 'f'], outRot: [86, 'f'], outDist: [87, 'f'],
  color: [37, 'c'], thickness: [47, 'f'], cap: [48, 'u'], join: [49, 'u'], source: [92, 'u'], animName: [55, 's'], fps: [56, 'u'], duration: [57, 'u'], loop: [59, 'u'],
  objectId: [51, 'u'], propertyKey: [53, 'u'], frame: [67, 'u'], interp: [68, 'u'], interpId: [69, 'u'], value: [70, 'f'], colorValue: [88, 'c'],
  smName: [138, 's'], numValue: [140, 'f'], animationId: [149, 'u'], stateTo: [151, 'u'], flags: [152, 'u'], mix: [158, 'u'], exitTime: [160, 'u'],
  inputId: [155, 'u'], op: [156, 'u'], cond: [157, 'f'], blendInput: [167, 'u'], blendAnim: [165, 'u'], blendAt: [166, 'f'], x1: [63, 'f'], y1: [64, 'f'], x2: [65, 'f'], y2: [66, 'f'],
};
const out = [];
const uint = (n) => { do { const b = n & 127; n = Math.floor(n / 128); out.push(n ? b | 128 : b); } while (n); };
const put = (kind, v) => {
  if (kind === 'u') uint(v);
  else if (kind === 's') { const b = Buffer.from(v); uint(b.length); out.push(...b); }
  else { const b = Buffer.alloc(4); kind === 'f' ? b.writeFloatLE(v) : b.writeUInt32LE(v >>> 0); out.push(...b); }
};
const obj = (type, props = {}) => {
  uint(T[type]);
  for (const [k, v] of Object.entries(props)) { uint(P[k][0]); put(P[k][1], v); }
  uint(0);
};

// ---------------------------------------------------------------- una icona
const SIZE = 100;
/** punti: [x, y, maniglia entrante x,y, maniglia uscente x,y] in coordinate assolute */
function icon(name, { outline, dark, liquid, light, line, extra, alert }) {
  let next = 0;
  const add = (type, props) => { obj(type, props); return next++; };
  const cubic = (parent, [x, y, ix = x, iy = y, ox = x, oy = y]) => add('Cubic', {
    parent, vx: x, vy: y, inRot: Math.atan2(iy - y, ix - x), inDist: Math.hypot(ix - x, iy - y), outRot: Math.atan2(oy - y, ox - x), outDist: Math.hypot(ox - x, oy - y),
  });
  const path = (parent, pts, closed = true) => { const p = add('PointsPath', { parent, closed: closed ? 1 : 0 }); pts.forEach((v) => cubic(p, v)); return p; };
  const fill = (parent, color) => add('Solid', { parent: add('Fill', { parent }), color });
  const stroke = (parent, color, thickness) => add('Solid', { parent: add('Stroke', { parent, thickness, cap: 1, join: 1 }), color });

  add('Artboard', { name, width: SIZE, height: SIZE });
  const ease = add('Ease', { x1: 0.3, y1: 0, x2: 0.2, y2: 1 });
  const root = add('Node', { parent: 0, x: 50, y: 50 });
  const jolt = add('Node', { parent: root });
  const beat = add('Node', { parent: jolt });

  // Rive disegna sopra cio' che viene prima nell'elenco.
  const flash = add('Shape', { parent: beat, opacity: 0 });
  path(flash, outline); fill(flash, 0xffffffff);
  const ids = extra?.({ add, path, fill, stroke, beat, root }) ?? {};
  const border = add('Shape', { parent: beat });
  path(border, outline); stroke(border, line, 4);
  const gloss = add('Shape', { parent: beat, opacity: 0.55 });
  path(gloss, light.path, false); stroke(gloss, light.color, 4.5);
  const inside = add('Node', { parent: beat });
  const mask = add('Shape', { parent: beat });
  path(mask, outline);
  add('Clip', { parent: inside, source: mask });
  // Il liquido: un blocco con l'onda in cima, piu' largo dell'icona perche' scivoli di lato mentre sale.
  const wave = (parent, color, shift) => {
    const s = add('Shape', { parent, y: 42 });
    const pts = [];
    for (let i = 0; i <= 6; i++) { const x = -110 + i * 36 + shift; const y = i % 2 ? 4 : -4; pts.push([x, y, x - 16, y, x + 16, y]); }
    path(s, [...pts, [120, 100], [-130, 100]]);
    fill(s, color);
    return s;
  };
  const front = wave(inside, liquid[0], 0);
  const rear = wave(inside, liquid[1], 22);
  const base = add('Shape', { parent: beat });
  path(base, outline); const baseColor = fill(base, dark);
  const ring = add('Shape', { parent: root, opacity: 0 });
  add('Ellipse', { parent: ring, w: 84, h: 84 }); stroke(ring, liquid[0], 5);

  // ---------------------------------------------- animazioni
  const anims = [];
  /** tracks: [oggetto, proprieta', [[fotogramma, valore], ...]] */
  const anim = (animName, duration, loop, tracks) => {
    obj('Animation', { animName, fps: 60, duration, loop: loop ? 1 : 0 });
    const by = new Map();
    for (const t of tracks) by.set(t[0], [...(by.get(t[0]) ?? []), t]);
    for (const [id, list] of by) {
      obj('KeyedObject', { objectId: id });
      for (const [, prop, keys] of list) {
        obj('KeyedProperty', { propertyKey: P[prop][0] });
        for (const [frame, v] of keys) prop === 'color' ? obj('KeyColor', { frame, interp: 1, colorValue: v }) : obj('KeyDouble', { frame, interp: 2, interpId: ease, value: v });
      }
    }
    return anims.push(animName) - 1;
  };
  const scale = (id, keys) => [[id, 'scaleX', keys], [id, 'scaleY', keys]];
  const empty = anim('vuoto', 1, false, [[front, 'y', [[0, 40]]], [front, 'x', [[0, -30]]], [rear, 'y', [[0, 37]]], [rear, 'x', [[0, 30]]]]);
  const full = anim('pieno', 1, false, [[front, 'y', [[0, -50]]], [front, 'x', [[0, 30]]], [rear, 'y', [[0, -53]]], [rear, 'x', [[0, -30]]]]);
  const calm = anim('calma', 1, false, [...scale(beat, [[0, 1]]), [beat, 'rotation', [[0, 0]]], [baseColor, 'color', [[0, dark]]]]);
  const low = anim('basso', alert.low.frames, true, [...alert.low.tracks(beat, scale), [baseColor, 'color', [[0, dark]]]]);
  const critical = anim('critico', alert.critical.frames, true, [...alert.critical.tracks(beat, scale), [baseColor, 'color', [[0, dark], [Math.round(alert.critical.frames * 0.3), alert.glow], [alert.critical.frames, dark]]]]);
  const still = anim('fermo', 1, false, [[jolt, 'x', [[0, 0]]], [jolt, 'rotation', [[0, 0]]], [flash, 'opacity', [[0, 0]]], ...(ids.rest ?? [])]);
  const hit = anim('colpo', 34, false, [
    [jolt, 'x', [[0, 0], [3, -9], [8, 8], [14, -5], [20, 3], [27, 0]]],
    [jolt, 'rotation', [[0, 0], [3, -0.16], [8, 0.13], [14, -0.07], [22, 0]]],
    [flash, 'opacity', [[0, 0.95], [16, 0]]],
    ...(ids.hit ?? []),
  ]);
  const quiet = anim('quieto', 1, false, [...scale(root, [[0, 1]]), [ring, 'opacity', [[0, 0]]], ...scale(ring, [[0, 0.6]])]);
  const gain = anim('guadagno', 40, false, [
    ...scale(root, [[0, 1], [8, 0.86], [18, 1.14], [28, 0.97], [36, 1]]),
    [ring, 'opacity', [[0, 0], [8, 0.9], [38, 0]]], ...scale(ring, [[0, 0.5], [38, 1.12]]),
  ]);

  // ---------------------------------------------- logica
  obj('Machine', { animName: 'hud' });
  obj('Number', { smName: 'livello', numValue: 100 }); // 0
  obj('Trigger', { smName: 'colpo' });                 // 1
  obj('Trigger', { smName: 'guadagno' });              // 2
  const layer = (smName) => { obj('Layer', { smName }); obj('Any'); }; // stato 0 = qualsiasi, 1 = ingresso, 2 = uscita, poi i nostri
  const go = (stateTo, mix = 0) => obj('Transition', { stateTo, mix });

  // Prima si riporta il liquido a vuoto, poi lo si mescola con il pieno: senza questa base il livello non sarebbe proporzionale.
  layer('base'); obj('Entry'); go(3); obj('Exit');
  obj('AnimState', { animationId: empty });
  layer('livello'); obj('Entry'); go(3); obj('Exit');
  obj('Blend', { blendInput: 0 });
  obj('BlendAnim', { blendAnim: empty, blendAt: 0 });
  obj('BlendAnim', { blendAnim: full, blendAt: 100 });

  const LE = 2, GT = 5; // confronti: minore o uguale, maggiore
  layer('allarme'); obj('Entry'); go(3); obj('Exit');
  const when = (to, ...conds) => { go(to, 200); conds.forEach(([op, cond]) => obj('OnNumber', { inputId: 0, op, cond })); };
  obj('AnimState', { animationId: calm }); when(4, [LE, 50], [GT, 25]); when(5, [LE, 25]);
  obj('AnimState', { animationId: low }); when(3, [GT, 50]); when(5, [LE, 25]);
  obj('AnimState', { animationId: critical }); when(3, [GT, 50]); when(4, [GT, 25], [LE, 50]);

  const oneShot = (smName, input, rest, play) => {
    obj('Layer', { smName });
    obj('Any'); go(4); obj('OnTrigger', { inputId: input }); // da capo anche se l'animazione e' gia' in corso
    obj('Entry'); go(3); obj('Exit');
    obj('AnimState', { animationId: rest });
    obj('AnimState', { animationId: play });
    obj('Transition', { stateTo: 3, flags: 4 | 8, exitTime: 100 }); // alla fine torna a riposo
  };
  oneShot('colpo', 1, still, hit);
  oneShot('guadagno', 2, quiet, gain);
}

// ---------------------------------------------------------------- i quattro disegni, centrati su 0,0
const pulse = (frames, strong) => ({ frames, tracks: (b, scale) => [...scale(b, [[0, 1], [Math.round(frames * 0.16), 1 + strong], [Math.round(frames * 0.34), 1 - strong * 0.25], [Math.round(frames * 0.5), 1 + strong * 0.6], [Math.round(frames * 0.75), 1], [frames, 1]]), [b, 'rotation', [[0, 0]]]] });
const sway = (frames, rad, squash) => ({ frames, tracks: (b, scale) => [[b, 'rotation', [[0, 0], [Math.round(frames * 0.25), -rad], [Math.round(frames * 0.6), rad], [frames, 0]]], ...scale(b, [[0, 1], [Math.round(frames * 0.45), 1 - squash], [frames, 1]])] });

out.push(...Buffer.from('RIVE')); uint(7); uint(0); uint(0); uint(0);
obj('Backboard');

icon('cuore', {
  outline: [[0, 36, 10, 30, -10, 30], [-37, -7, -37, 12, -37, -24], [-19, -30, -31, -30, -9, -30], [0, -18, -4, -26, 4, -26], [19, -30, 9, -30, 31, -30], [37, -7, 37, -24, 37, 12]],
  dark: 0xff3a0a16, liquid: [0xffff3b5c, 0xffb3183a], line: 0xffffc2cc,
  light: { path: [[-27, -6, -27, -6, -27, -15], [-17, -20, -23, -20, -17, -20]], color: 0xffffffff },
  alert: { low: pulse(66, 0.09), critical: pulse(32, 0.2), glow: 0xffa3122f },
});
icon('scudo', {
  outline: [[0, -38, -8, -32, 8, -32], [32, -27, 18, -27, 32, -27], [32, -2, 32, -10, 32, 20], [0, 39, 14, 32, -14, 32], [-32, -2, -32, 20, -32, -10], [-32, -27, -32, -27, -18, -27]],
  dark: 0xff081a33, liquid: [0xff38a8ff, 0xff1c5fc4], line: 0xffc4e4ff,
  light: { path: [[-22, 2, -22, 2, -22, -8], [-22, -17, -22, -14, -22, -17]], color: 0xffffffff },
  alert: { low: sway(150, 0.03, 0.01), critical: sway(90, 0.06, 0.02), glow: 0xff14407a },
  // Colpito: si crepa per un attimo e volano schegge.
  extra: ({ add, path, fill, stroke, beat, root }) => {
    const crack = add('Shape', { parent: beat, opacity: 0 });
    path(crack, [[-6, -34], [4, -14], [-8, -2], [7, 12], [-3, 32]], false);
    path(crack, [[4, -14], [20, -8]], false);
    path(crack, [[-8, -2], [-24, 8]], false);
    stroke(crack, 0xffffffff, 3.5);
    const bits = [[-1, -0.5, 7], [1, -0.7, 6], [-0.9, 0.6, 5], [1, 0.4, 7], [0.2, -1, 5]].map(([dx, dy, r]) => {
      const s = add('Shape', { parent: root, opacity: 0 });
      path(s, [[0, -r], [r, r * 0.7], [-r * 0.8, r * 0.5]]);
      fill(s, 0xffa9d8ff);
      return [s, dx, dy];
    });
    return {
      rest: [[crack, 'opacity', [[0, 0]]], ...bits.map(([s]) => [s, 'opacity', [[0, 0]]])],
      hit: [[crack, 'opacity', [[0, 1], [18, 1], [33, 0]]], ...bits.flatMap(([s, dx, dy]) => [
        [s, 'opacity', [[0, 1], [14, 1], [30, 0]]], [s, 'x', [[0, dx * 14], [30, dx * 46]]], [s, 'y', [[0, dy * 14], [30, dy * 46 + 8]]], [s, 'rotation', [[0, 0], [30, dx * 4]]],
      ])],
    };
  },
});
icon('cibo', { // mela
  outline: [[0, -18, -6, -23, 6, -23], [23, -23, 14, -25, 37, -20], [32, 12, 36, -2, 27, 30], [8, 36, 16, 38, 3, 34], [-8, 36, -3, 34, -16, 38], [-32, 12, -27, 30, -36, -2], [-23, -23, -37, -20, -14, -25]],
  dark: 0xff33200a, liquid: [0xffffa62b, 0xffc76a0a], line: 0xffffe1b0,
  light: { path: [[-23, 6, -23, 6, -26, -4], [-18, -14, -23, -13, -18, -14]], color: 0xffffffff },
  alert: { low: sway(110, 0.1, 0.03), critical: sway(56, 0.2, 0.08), glow: 0xff7a4306 },
  extra: ({ add, path, fill, stroke, beat }) => {
    const leaf = add('Shape', { parent: beat });
    path(leaf, [[3, -26, 3, -26, 4, -38], [20, -40, 12, -42, 19, -29]]); fill(leaf, 0xff67d36b);
    const stem = add('Shape', { parent: beat });
    path(stem, [[0, -18, 0, -18, 0, -26], [-5, -36, -2, -32, -5, -36]], false); stroke(stem, 0xffffe1b0, 4);
  },
});
icon('acqua', {
  outline: [[0, -40, -3, -34, 3, -34], [28, 10, 20, -10, 31, 27], [0, 38, 17, 38, -17, 38], [-28, 10, -31, 27, -20, -10]],
  dark: 0xff06262e, liquid: [0xff2ad4f0, 0xff0f8fb3], line: 0xffc0f5ff,
  light: { path: [[-17, 14, -17, 14, -16, 24], [-7, 28, -12, 27, -7, 28]], color: 0xffffffff },
  alert: { low: sway(110, 0.08, 0.05), critical: sway(56, 0.16, 0.12), glow: 0xff0b5d70 },
});

const file = new URL('../src/assets/icone.riv', import.meta.url);
writeFileSync(file, Buffer.from(out));
console.log('icone.riv', out.length, 'byte');
