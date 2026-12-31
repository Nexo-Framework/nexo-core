/**
 * Immagine del gioco dentro la pagina, con il metodo ufficiale di FiveM (game view: components/nui-core/include/EpoxyScript.h).
 * Si crea una texture WebGL e una sequenza speciale la collega a quello che il gioco sta disegnando. Niente servizi esterni.
 * Se dopo mezzo secondo la texture e' ancora quella di partenza, la cattura non e' disponibile.
 */
const BIND = 0x47d87380; // CFX_BIND_GAME_VIEW
const VERTEX = 'attribute vec2 p;varying vec2 t;void main(){gl_Position=vec4(p,0.,1.);t=vec2((p.x+1.)/2.,(1.-p.y)/2.);}';
const FRAGMENT = 'precision highp float;varying vec2 t;uniform sampler2D s;void main(){gl_FragColor=vec4(texture2D(s,t).rgb,1.);}';

type Way = 'nuovo' | 'vecchio';
export interface GameView {
  canvas: HTMLCanvasElement;
  way: Way;
  draw: () => void;
  close: () => void;
}

const frame = () => new Promise<void>((r) => requestAnimationFrame(() => r()));

function connect(way: Way, width: number, height: number): Omit<GameView, 'way'> {
  const canvas = document.createElement('canvas');
  canvas.width = width;
  canvas.height = height;
  const gl = canvas.getContext('webgl', { antialias: false, depth: false, alpha: false, stencil: false, preserveDrawingBuffer: true });
  if (!gl) throw new Error('WebGL non disponibile');
  const program = gl.createProgram()!;
  for (const [type, source] of [[gl.VERTEX_SHADER, VERTEX], [gl.FRAGMENT_SHADER, FRAGMENT]] as const) {
    const shader = gl.createShader(type)!;
    gl.shaderSource(shader, source);
    gl.compileShader(shader);
    gl.attachShader(program, shader);
  }
  gl.linkProgram(program);
  if (!gl.getProgramParameter(program, gl.LINK_STATUS)) throw new Error('shader: ' + gl.getProgramInfoLog(program));
  gl.useProgram(program);
  gl.bindBuffer(gl.ARRAY_BUFFER, gl.createBuffer());
  gl.bufferData(gl.ARRAY_BUFFER, new Float32Array([-1, -1, 1, -1, -1, 1, 1, 1]), gl.STATIC_DRAW);
  const at = gl.getAttribLocation(program, 'p');
  gl.enableVertexAttribArray(at);
  gl.vertexAttribPointer(at, 2, gl.FLOAT, false, 0, 0);

  const T = gl.TEXTURE_2D;
  gl.bindTexture(T, gl.createTexture());
  gl.texImage2D(T, 0, gl.RGBA, 1, 1, 0, gl.RGBA, gl.UNSIGNED_BYTE, new Uint8Array([0, 0, 255, 255]));
  gl.texParameterf(T, gl.TEXTURE_MAG_FILTER, gl.LINEAR);
  gl.texParameterf(T, gl.TEXTURE_MIN_FILTER, gl.LINEAR);
  gl.texParameterf(T, gl.TEXTURE_WRAP_S, gl.CLAMP_TO_EDGE);
  if (way === 'nuovo') gl.texParameterf(T, gl.TEXTURE_WRAP_T, BIND);
  else for (const step of [gl.CLAMP_TO_EDGE, gl.MIRRORED_REPEAT, gl.REPEAT]) gl.texParameterf(T, gl.TEXTURE_WRAP_T, step);
  gl.texParameterf(T, gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE);
  while (gl.getError() !== gl.NO_ERROR); // il parametro speciale, se nessuno lo raccoglie, e' un errore innocuo
  return {
    canvas,
    draw: () => {
      gl.drawArrays(gl.TRIANGLE_STRIP, 0, 4);
      gl.finish();
    },
    close: () => gl.getExtension('WEBGL_lose_context')?.loseContext(),
  };
}

/** Blu di partenza o tutto nero = il gioco non e' collegato. */
function alive(canvas: HTMLCanvasElement): boolean {
  const probe = document.createElement('canvas');
  probe.width = probe.height = 24;
  const ctx = probe.getContext('2d', { willReadFrequently: true })!;
  ctx.drawImage(canvas, 0, 0, 24, 24);
  const d = ctx.getImageData(0, 0, 24, 24).data;
  let blue = 0;
  let black = 0;
  for (let i = 0; i < d.length; i += 4) {
    if (d[i] < 3 && d[i + 1] < 3 && d[i + 2] > 252) blue++;
    if (d[i] + d[i + 1] + d[i + 2] === 0) black++;
  }
  return blue < 570 && black < 570;
}

/** null = questo client non da' l'immagine del gioco alla pagina. */
export async function openGameView(): Promise<GameView | null> {
  const width = Math.round(innerWidth * devicePixelRatio);
  const height = Math.round(innerHeight * devicePixelRatio);
  for (const way of ['nuovo', 'vecchio'] as const) {
    const view = connect(way, width, height);
    const until = performance.now() + 500;
    while (performance.now() < until) {
      await frame();
      view.draw();
      if (alive(view.canvas)) return { ...view, way };
    }
    view.close();
  }
  return null;
}
