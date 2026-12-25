import { AmbientLight, DirectionalLight, ExtrudeGeometry, Group, Mesh, MeshPhongMaterial, Path, PerspectiveCamera, Scene, Shape, WebGLRenderer } from 'three';

type P = [number, number][];
const shape = (points: P) => {
  const s = new Shape();
  points.forEach(([x, y], i) => (i ? s.lineTo(x, y) : s.moveTo(x, y)));
  s.closePath();
  return s;
};

/** Lettere disegnate a mano (altezza 10): niente font da scaricare. */
function letters(): { s: Shape; w: number }[] {
  const n = shape([[0, 0], [0, 10], [2.6, 10], [5.8, 4.4], [5.8, 10], [8.2, 10], [8.2, 0], [5.6, 0], [2.4, 5.6], [2.4, 0]]);
  const e = shape([[0, 0], [0, 10], [6.8, 10], [6.8, 7.7], [2.5, 7.7], [2.5, 6.1], [6.2, 6.1], [6.2, 3.9], [2.5, 3.9], [2.5, 2.3], [6.8, 2.3], [6.8, 0]]);
  const x = shape([[0, 0], [2.9, 5], [0, 10], [2.9, 10], [4.4, 7.2], [5.9, 10], [8.8, 10], [5.9, 5], [8.8, 0], [5.9, 0], [4.4, 2.8], [2.9, 0]]);
  const o = new Shape().absellipse(4.8, 5, 4.8, 5.1, 0, Math.PI * 2);
  o.holes.push(new Path().absellipse(4.8, 5, 2.3, 2.7, 0, Math.PI * 2));
  return [{ s: n, w: 8.2 }, { s: e, w: 6.8 }, { s: x, w: 8.8 }, { s: o, w: 9.6 }];
}

const FRAME = 1000 / 30; // 30 immagini al secondo bastano, il resto serve al gioco che carica

/** Fa girare il logo finche' non si chiama la funzione restituita. */
export function start(canvas: HTMLCanvasElement): () => void {
  const renderer = new WebGLRenderer({ canvas, alpha: true, antialias: true, powerPreference: 'low-power' });
  renderer.setPixelRatio(Math.min(1.5, window.devicePixelRatio));
  renderer.setSize(canvas.clientWidth, canvas.clientHeight, false);

  const scene = new Scene();
  const camera = new PerspectiveCamera(28, canvas.clientWidth / canvas.clientHeight, 1, 300);
  camera.position.set(0, 4, 57);
  camera.lookAt(0, 0, 0);
  scene.add(new AmbientLight(0xbfffe6, 0.9));
  const key = new DirectionalLight(0xffffff, 3);
  key.position.set(-20, 30, 40);
  const rim = new DirectionalLight(0x34d399, 3);
  rim.position.set(40, -10, -10);
  scene.add(key, rim);

  const face = new MeshPhongMaterial({ color: 0x34d399, specular: 0xffffff, shininess: 70 });
  const side = new MeshPhongMaterial({ color: 0x0b5a44, specular: 0x7df5cd, shininess: 40 });
  const all = letters();
  const width = all.reduce((sum, l) => sum + l.w + 1.2, -1.2);
  const spin = new Group();
  const geometries: ExtrudeGeometry[] = [];
  let x = -width / 2;
  const word = new Group();
  for (const l of all) {
    const g = new ExtrudeGeometry(l.s, { depth: 2.8, bevelEnabled: true, bevelThickness: 0.45, bevelSize: 0.35, bevelSegments: 2, curveSegments: 20 });
    geometries.push(g);
    const mesh = new Mesh(g, [face, side]);
    mesh.position.set(x, -5, -1.4);
    word.add(mesh);
    x += l.w + 1.2;
  }
  // La seconda scritta e' girata al contrario: si scambiano quando il logo e' di taglio, cosi' NEXO si legge sempre dritto.
  const back = word.clone();
  back.rotation.y = Math.PI;
  spin.add(word, back);
  scene.add(spin);

  let id = 0;
  let last = -FRAME;
  const loop = (now: number) => {
    id = requestAnimationFrame(loop);
    if (now - last < FRAME - 2) return;
    last = now;
    const t = now / 1000;
    // Rallenta quando la scritta e' di fronte, accelera quando e' di taglio.
    const a = t * 0.9;
    spin.rotation.y = a - Math.sin(a * 2) * 0.32;
    spin.rotation.x = Math.sin(t * 0.7) * 0.1;
    word.visible = Math.cos(spin.rotation.y) >= 0;
    back.visible = !word.visible;
    renderer.render(scene, camera);
  };
  id = requestAnimationFrame(loop);

  return () => {
    cancelAnimationFrame(id);
    geometries.forEach((g) => g.dispose());
    face.dispose();
    side.dispose();
    renderer.dispose();
  };
}
