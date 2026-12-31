import { LocateFixed, MapPin, Minus, Plus, X } from 'lucide-react';
import { useEffect, useRef, type PointerEvent, type ReactNode } from 'react';
import { useStore } from 'zustand';
import { locale, tr } from '../../lib/i18n';
import { fetchNui, isPhoneScreen } from '../../lib/nui';
import { PHONE_W } from '../../lib/phonePose';
import { takePad } from '../../lib/pad';
import { usePad } from '../../store/pad';
import { gpsStore, type GpsPosition } from '../../store/phone';

/** Nomi dei luoghi (posizione indicativa, in metri) per orientarsi. Dal più importante: se non c'è spazio restano i primi. */
const PLACES: [string, number, number][] = [
  [tr('Centro'), 215, -900], [tr('Aeroporto'), -1040, -2740], [tr('Porto'), 900, -3050], ['Davis', 90, -1750], ['Vespucci', -1200, -1450],
  ['Del Perro', -1650, -950], ['Rockford Hills', -800, -150], ['Vinewood', 320, 180], ['Mirror Park', 1120, -560], ['Chumash', -3150, 1100],
  ['Harmony', 560, 2700], ['Sandy Shores', 1850, 3700], ['Grapeseed', 1700, 4800], ['Paleto Bay', -150, 6350],
  [tr('Monte Chiliad'), 500, 5550], ['Fort Zancudo', -2200, 3200],
];
const ZOOM_MIN = 0.018; // pixel per metro: tutta la mappa
const ZOOM_MAX = 1.6;
const GRID_STEPS = [100, 500, 1000, 5000];
const TAP_PX = 5;
const PAD_SPEED = 260; // pixel al secondo con la levetta a fondo
const PAD_ZOOM = 3; // ingrandimento al secondo con il grilletto a fondo

/**
 * Strade disegnate da noi (roads.json: linee ricavate dai percorsi delle auto di GTA, in metri).
 * Tre gruppi: autostrade, strade, sterrate. Si caricano alla prima apertura; senza, resta la griglia.
 */
interface Road { path: Path2D; box: [number, number, number, number] }
let roads: Road[][] | null = null;
let roadsAsked: Promise<void> | null = null;
function loadRoads(): Promise<void> {
  roadsAsked ??= import('./roads.json').then((m) => {
    roads = (m.default as number[][][]).map((lines) =>
      lines.map((line) => {
        const path = new Path2D();
        const box: Road['box'] = [Infinity, Infinity, -Infinity, -Infinity];
        let x = 0;
        let y = 0;
        for (let i = 0; i < line.length; i += 2) {
          x += line[i];
          y += line[i + 1];
          if (i) path.lineTo(x, y);
          else path.moveTo(x, y);
          box[0] = Math.min(box[0], x);
          box[1] = Math.min(box[1], y);
          box[2] = Math.max(box[2], x);
          box[3] = Math.max(box[3], y);
        }
        return { path, box };
      }),
    );
  });
  return roadsAsked;
}
const ROAD_STYLE = [
  { color: '#f1c76b', meters: 16, min: 2, from: 0 },
  { color: '#73839c', meters: 9, min: 1, from: 0.03 },
  { color: '#5d5443', meters: 6, min: 0.8, from: 0.07 },
];

interface View {
  x: number;
  y: number;
  zoom: number;
  /** true = la mappa resta centrata sul giocatore finché non la si trascina. */
  follow: boolean;
}

type Box = [number, number, number, number];
function draw(ctx: CanvasRenderingContext2D, w: number, h: number, view: View, me: GpsPosition | null) {
  const { zoom } = view;
  const px = (x: number) => w / 2 + (x - view.x) * zoom;
  const py = (y: number) => h / 2 - (y - view.y) * zoom;

  ctx.fillStyle = '#0a101c';
  ctx.fillRect(0, 0, w, h);

  if (!roads) {
    const step = GRID_STEPS.find((s) => s * zoom >= 34) ?? GRID_STEPS[GRID_STEPS.length - 1];
    ctx.strokeStyle = 'rgba(148, 163, 184, 0.13)';
    ctx.lineWidth = 1;
    ctx.beginPath();
    for (let x = Math.ceil((view.x - w / 2 / zoom) / step) * step; px(x) <= w; x += step) {
      ctx.moveTo(Math.round(px(x)) + 0.5, 0);
      ctx.lineTo(Math.round(px(x)) + 0.5, h);
    }
    for (let y = Math.ceil((view.y - h / 2 / zoom) / step) * step; py(y) >= 0; y += step) {
      ctx.moveTo(0, Math.round(py(y)) + 0.5);
      ctx.lineTo(w, Math.round(py(y)) + 0.5);
    }
    ctx.stroke();
  } else {
    const left = view.x - w / 2 / zoom;
    const right = view.x + w / 2 / zoom;
    const bottom = view.y - h / 2 / zoom;
    const top = view.y + h / 2 / zoom;
    ctx.save();
    ctx.transform(zoom, 0, 0, -zoom, w / 2 - view.x * zoom, h / 2 + view.y * zoom);
    ctx.lineJoin = 'round';
    ctx.lineCap = 'round';
    for (let i = roads.length - 1; i >= 0; i--) {
      const style = ROAD_STYLE[i];
      if (zoom < style.from) continue;
      ctx.strokeStyle = style.color;
      ctx.lineWidth = Math.max(style.meters, style.min / zoom);
      for (const { path, box } of roads[i]) {
        if (box[0] <= right && box[2] >= left && box[1] <= top && box[3] >= bottom) ctx.stroke(path);
      }
    }
    ctx.restore();
  }

  // Un nome si scrive solo se sta tutto nello schermo e non tocca altri nomi, la freccia o i pulsanti.
  const taken: Box[] = [[w - 48, 0, w, 126]];
  if (me) taken.push([px(me.x) - 12, py(me.y) - 12, px(me.x) + 12, py(me.y) + 12]);
  const write = (name: string, x: number, y: number, font: string, size: number, color: string): boolean => {
    ctx.font = font;
    const half = ctx.measureText(name).width / 2 + 5;
    const box: Box = [x - half, y - size / 2 - 4, x + half, y + size / 2 + 4];
    if (box[0] < 0 || box[1] < 0 || box[2] > w || box[3] > h) return false;
    if (taken.some((t) => box[0] < t[2] && box[2] > t[0] && box[1] < t[3] && box[3] > t[1])) return false;
    taken.push(box);
    ctx.lineJoin = 'round';
    ctx.lineWidth = 4;
    ctx.strokeStyle = '#0a101c';
    ctx.strokeText(name, x, y);
    ctx.fillStyle = color;
    ctx.fillText(name, x, y);
    return true;
  };
  ctx.textAlign = 'center';
  ctx.textBaseline = 'middle';

  let left = 6;
  for (const [name, x, y] of PLACES) {
    if (left > 0 && write(name, px(x), py(y), '600 13px "Inter Variable", sans-serif', 13, '#cbd5e1')) left -= 1;
  }

  if (me?.pin) {
    const x = px(me.pinX);
    const y = py(me.pinY);
    ctx.beginPath();
    ctx.moveTo(x, y);
    ctx.lineTo(x - 7, y - 14);
    ctx.arc(x, y - 16, 8, Math.PI * 0.85, Math.PI * 2.15);
    ctx.closePath();
    ctx.fillStyle = '#c084fc'; // il viola del percorso di GTA
    ctx.strokeStyle = '#2e1065';
    ctx.lineWidth = 2;
    ctx.fill();
    ctx.stroke();
  }

  if (me) {
    ctx.save();
    ctx.translate(px(me.x), py(me.y));
    ctx.rotate((-me.heading * Math.PI) / 180);
    ctx.beginPath();
    ctx.moveTo(0, -10);
    ctx.lineTo(7, 8);
    ctx.lineTo(0, 4);
    ctx.lineTo(-7, 8);
    ctx.closePath();
    ctx.fillStyle = '#4ade80';
    ctx.strokeStyle = '#052e16';
    ctx.lineWidth = 2;
    ctx.stroke();
    ctx.fill();
    ctx.restore();
  }
}

/** Mappa del telefono: posizione e segnaposto. Un tocco mette il segnaposto (e il percorso) di GTA. Si ridisegna solo quando qualcosa cambia. */
export function GpsApp() {
  const canvas = useRef<HTMLCanvasElement>(null);
  const view = useRef<View>({ x: 0, y: 0, zoom: 0.2, follow: true });
  const redraw = useRef(() => {});
  const pointer = useRef<{ x: number; y: number; moved: boolean } | null>(null);
  const pad = usePad((s) => s.active);

  useEffect(() => {
    const el = canvas.current!;
    const ctx = el.getContext('2d')!;
    let frame = 0;
    const paint = () => {
      frame = 0;
      const me = gpsStore.getState().me;
      if (me && view.current.follow) Object.assign(view.current, { x: me.x, y: me.y });
      const w = el.clientWidth;
      const h = el.clientHeight;
      const ratio = isPhoneScreen ? window.innerWidth / PHONE_W : window.devicePixelRatio || 1; // sul modello la pagina e' ingrandita: mappa nitida
      if (el.width !== Math.round(w * ratio) || el.height !== Math.round(h * ratio)) {
        el.width = Math.round(w * ratio);
        el.height = Math.round(h * ratio);
      }
      ctx.setTransform(ratio, 0, 0, ratio, 0, 0);
      draw(ctx, w, h, view.current, me);
    };
    const ask = () => {
      if (!frame) frame = requestAnimationFrame(paint);
    };
    redraw.current = ask;
    ask();
    loadRoads().then(ask, () => undefined);
    const offGps = gpsStore.subscribe(ask);
    // Listener diretto: quello di React è passivo e non può fermare lo scorrimento.
    const onWheel = (e: WheelEvent) => {
      e.preventDefault();
      zoomBy(e.deltaY < 0 ? 1.25 : 0.8, e.offsetX - el.clientWidth / 2, e.offsetY - el.clientHeight / 2);
    };
    el.addEventListener('wheel', onWheel, { passive: false });
    fetchNui('gps', { on: true }).catch(() => undefined);
    return () => {
      fetchNui('gps', { on: false }).catch(() => undefined);
      gpsStore.setState({ me: null });
      el.removeEventListener('wheel', onWheel);
      cancelAnimationFrame(frame);
      offGps();
    };
  }, []);

  /** Zoom tenendo fermo il punto (dx, dy), in pixel dal centro. Se si segue il giocatore il centro resta lui. */
  const zoomBy = (factor: number, dx = 0, dy = 0) => {
    const v = view.current;
    const zoom = Math.min(ZOOM_MAX, Math.max(ZOOM_MIN, v.zoom * factor));
    if (!v.follow) {
      v.x += dx / v.zoom - dx / zoom;
      v.y -= dy / v.zoom - dy / zoom;
    }
    v.zoom = zoom;
    redraw.current();
  };

  const tap = (offsetX: number, offsetY: number) => {
    const v = view.current;
    const el = canvas.current!;
    const x = Math.round(v.x + (offsetX - el.clientWidth / 2) / v.zoom);
    const y = Math.round(v.y - (offsetY - el.clientHeight / 2) / v.zoom);
    fetchNui('gpsPin', { on: true, x, y }).catch(() => undefined);
  };

  // Pad: levetta = sposta, RT/LT = zoom, A = segnaposto al centro, X = toglilo, Y = torna su di me.
  useEffect(() => {
    let stick = { x: 0, y: 0, zoom: 0 };
    let frame = 0;
    let last = 0;
    const step = (now: number) => {
      const dt = Math.min(0.05, (now - last) / 1000);
      last = now;
      const v = view.current;
      if (stick.x || stick.y) {
        v.follow = false;
        v.x += (stick.x * PAD_SPEED * dt) / v.zoom;
        v.y -= (stick.y * PAD_SPEED * dt) / v.zoom;
      }
      if (stick.zoom) zoomBy(PAD_ZOOM ** (stick.zoom * dt));
      redraw.current();
      frame = stick.x || stick.y || stick.zoom ? requestAnimationFrame(step) : 0;
    };
    const release = takePad({
      stick: (x, y, zoom) => {
        stick = { x, y, zoom };
        if (frame || !(x || y || zoom)) return;
        last = performance.now();
        frame = requestAnimationFrame(step);
      },
      press: (key) => {
        if (key === 'a') tap(canvas.current!.clientWidth / 2, canvas.current!.clientHeight / 2);
        else if (key === 'x') clearPin();
        else if (key === 'y') {
          view.current.follow = true;
          redraw.current();
        }
        return true;
      },
    });
    return () => {
      release();
      cancelAnimationFrame(frame);
    };
  }, []);

  const onDown = (e: PointerEvent<HTMLCanvasElement>) => {
    e.currentTarget.setPointerCapture(e.pointerId);
    pointer.current = { x: e.clientX, y: e.clientY, moved: false };
  };
  const onMove = (e: PointerEvent<HTMLCanvasElement>) => {
    const p = pointer.current;
    if (!p) return;
    const dx = e.clientX - p.x;
    const dy = e.clientY - p.y;
    if (!p.moved && Math.hypot(dx, dy) < TAP_PX) return;
    const v = view.current;
    pointer.current = { x: e.clientX, y: e.clientY, moved: true };
    v.follow = false;
    // Il telefono puo' essere disegnato ingrandito: lo spostamento torna nelle misure della mappa.
    const box = e.currentTarget.getBoundingClientRect();
    v.x -= (dx * e.currentTarget.clientWidth) / Math.max(1, box.width) / v.zoom;
    v.y += (dy * e.currentTarget.clientHeight) / Math.max(1, box.height) / v.zoom;
    redraw.current();
  };
  const onUp = (e: PointerEvent<HTMLCanvasElement>) => {
    if (pointer.current && !pointer.current.moved) tap(e.nativeEvent.offsetX, e.nativeEvent.offsetY);
    pointer.current = null;
  };

  return (
    <div className="absolute inset-0">
      <canvas
        ref={canvas}
        className="h-full w-full cursor-grab touch-none active:cursor-grabbing"
        onPointerDown={onDown}
        onPointerMove={onMove}
        onPointerUp={onUp}
        onPointerCancel={() => { pointer.current = null; }}
      />
      <div className="absolute right-2.5 top-2.5 flex flex-col gap-1.5">
        <MapButton label={tr('Ingrandisci')} onClick={() => zoomBy(1.5)}><Plus size={16} /></MapButton>
        <MapButton label={tr('Riduci')} onClick={() => zoomBy(1 / 1.5)}><Minus size={16} /></MapButton>
        <MapButton label={tr('Centra su di me')} onClick={() => { view.current.follow = true; redraw.current(); }}><LocateFixed size={16} /></MapButton>
      </div>
      {pad && (
        <>
          <span className="pointer-events-none absolute left-1/2 top-1/2 h-5 w-5 -translate-x-1/2 -translate-y-1/2 rounded-full border-2 border-white/80 shadow-[0_0_0_1px_rgba(0,0,0,0.6)]" />
          <div className="pointer-events-none absolute left-2.5 top-2.5 rounded-lg bg-slate-900/90 px-2 py-1.5 text-[10px] leading-[1.5] text-white/80">
            {[['LS', tr('sposta')], ['LT RT', 'zoom'], ['A', tr('segnaposto')], ['Y', tr('su di me')]].map(([k, what]) => <div key={k}><b>{k}</b> {what}</div>)}
          </div>
        </>
      )}
      <PinCard />
    </div>
  );
}

const clearPin = () => void fetchNui('gpsPin', { on: false }).catch(() => undefined);

function MapButton({ label, onClick, children }: { label: string; onClick: () => void; children: ReactNode }) {
  return (
    <button aria-label={label} title={label} onClick={onClick} className="grid h-8 w-8 place-items-center rounded-lg border border-white/15 bg-slate-900/90 hover:bg-slate-700">
      {children}
    </button>
  );
}

/** Destinazione scelta, con la distanza in linea d'aria. */
function PinCard() {
  const me = useStore(gpsStore, (s) => s.me);
  if (!me) return null;
  const far = Math.hypot(me.x - me.pinX, me.y - me.pinY);
  return (
    <div className="absolute inset-x-3 bottom-5 flex items-center gap-2 rounded-2xl border border-white/15 bg-slate-900/95 px-3 py-2.5 text-xs">
      <MapPin size={15} className="shrink-0 text-purple-300" />
      <span className="flex-1">{me.pin ? tr('Segnaposto a {0}', far < 1000 ? `${Math.round(far)} m` : `${(far / 1000).toLocaleString(locale(), { maximumFractionDigits: 1 })} km`) : tr('Tocca la mappa per mettere il segnaposto')}</span>
      {me.pin && <button aria-label={tr('Togli segnaposto')} onClick={clearPin} className="rounded p-0.5 hover:bg-white/10"><X size={14} /></button>}
    </div>
  );
}
