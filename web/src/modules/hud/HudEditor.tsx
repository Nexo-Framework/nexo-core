import { Eye, EyeOff, Move, RotateCcw } from 'lucide-react';
import { useEffect, useRef, useState, type PointerEvent } from 'react';
import { boxPixels, dialHome, dialRect, DIALS, dialToFactory, sendDial, useDials } from '../../lib/dials';
import { tr } from '../../lib/i18n';
import { takePad } from '../../lib/pad';
import { usePad } from '../../store/pad';
import { useSettings, setSetting } from '../../store/settings';
import { FACTORY, hudItems, placeIn, resetHud, setHud, SIZE, useHudLayout, useMapInfo, type HudPlace } from '../../store/hudLayout';
import { IconLooks } from '../modes/IconLooks';
import { closeMenu, useUi } from '../../store/ui';
import './hudeditor.css';

/** Centro e misura sullo schermo, prima della rotazione. */
interface Box { x: number; y: number; w: number; h: number; empty?: boolean }
const NAMES: Record<string, string> = { arena: 'Arena PvP', gungame: 'Gungame', duello: tr('Duello'), drift: 'Drift', gangwar: 'Gang War', rpfull: 'Full RP', rpsemi: 'Semi RP', moto: 'Moto Sprint', motocross: 'Moto Cross', battleroyale: 'Battle Royale', extraction: 'Extraction', survival: 'Zombie', rush: 'Rush', sport: tr('Calcio'), ipower: 'iPower', aimlab: 'Aim Lab', pvp: 'PvP Mappe', pvpsquadre: 'PvP Squadre', lobby: 'Lobby' };
const KEYS: Record<string, string> = { ArrowUp: 'up', ArrowDown: 'down', ArrowLeft: 'left', ArrowRight: 'right', '+': 'grow', '-': 'shrink', q: 'ccw', e: 'cw', h: 'hide', Tab: 'next' };
const PAD: Record<string, string> = { lb: 'shrink', rb: 'grow', lt: 'ccw', rt: 'cw', x: 'next', y: 'reset' };

/** Pezzi disegnati da altre risorse: il posto di fabbrica si calcola con le stesse regole delle loro pagine. */
function outsideBox(id: string, p: HudPlace): Box | null {
  let r: { left: number; top: number; width: number; height: number } | null = null;
  if (id === 'minimappa') {
    const m = useMapInfo.getState().info;
    if (!m) return null;
    const d = Math.min(m.max, innerHeight * m.part);
    r = { left: m.left, top: innerHeight - m.bottom - d, width: d, height: d };
  } else if (id === 'quadrante') {
    const { style, places } = useDials.getState(), box = DIALS.find((d) => d.id === style)?.box;
    if (!box) return null;
    const size = boxPixels(box);
    r = dialRect(places[style] ?? dialHome(false, size), size);
  } else if (id === 'cruscotto') {
    const height = innerHeight * 0.27, width = Math.min((height * 1460) / 340, innerWidth * 0.66);
    r = { left: (innerWidth - width) / 2, top: innerHeight - height, width, height };
  }
  return r && { x: r.left + r.width / 2 + (p.x / 1000) * innerWidth, y: r.top + r.height / 2 + (p.y / 1000) * innerHeight, w: (r.width * p.s) / 100, h: (r.height * p.s) / 100 };
}

/** F7: ogni pezzo dell'HUD si trascina, si ridimensiona, si ruota o si nasconde. Ogni mossa si salva da sola. */
export function HudEditor() {
  const mode = useUi((s) => s.stats.mode);
  const { layouts, pick, all } = useHudLayout();
  const fps = useSettings((s) => s.showFps), hudOn = useSettings((s) => s.hud);
  const map = useMapInfo((s) => s.info?.modes.includes(mode) ?? false);
  const dial = useDials((s) => s.style);
  const pad = usePad((s) => s.active);
  const items = hudItems(mode, { fps, map });
  const [boxes, setBoxes] = useState<Record<string, Box>>({});
  const [sure, setSure] = useState(false);
  const [panel, setPanel] = useState({ x: 0, y: 0 });
  const drag = useRef<((e: PointerEvent) => void) | null>(null);
  const select = (id: string) => useHudLayout.setState({ pick: id });
  const p = placeIn(layouts, mode, pick), box = boxes[pick], item = items.find((i) => i.id === pick);

  useEffect(() => {
    useHudLayout.setState((s) => ({ edit: true, pick: s.pick || 'cuore' }));
    return () => {
      useHudLayout.setState({ edit: false, pick: '' });
      document.querySelectorAll('[data-ghost]').forEach((el) => el.removeAttribute('data-ghost'));
    };
  }, []);

  // Il tachimetro di ench_drift si mostra con valori finti, anche a piedi.
  const outsideDial = (mode === 'drift' || mode === 'ipower') && dial !== 'nexo';
  useEffect(() => {
    if (!outsideDial) return;
    sendDial('sposta', dial);
    return () => sendDial('sposta');
  }, [outsideDial, dial]);

  // I riquadri seguono i pezzi veri, che cambiano misura da soli: si rileggono a ogni fotogramma.
  const ids = items.map((i) => i.id).join();
  useEffect(() => {
    let frame = 0, last = '';
    const read = () => {
      frame = requestAnimationFrame(read);
      const now: Record<string, Box> = {}, l = useHudLayout.getState().layouts;
      for (const id of ids.split(',')) {
        const at = placeIn(l, mode, id);
        const el = document.querySelector<HTMLElement>(`[data-hud="${id}"]`);
        if (!el) { const b = outsideBox(id, at); if (b) now[id] = { ...b, empty: true }; continue; }
        if (el.offsetWidth < 12 || el.offsetHeight < 12) el.dataset.ghost = '';
        const r = el.getBoundingClientRect();
        if (r.width) now[id] = { x: r.left + r.width / 2, y: r.top + r.height / 2, w: (el.offsetWidth * at.s) / 100, h: (el.offsetHeight * at.s) / 100, empty: el.dataset.ghost === '' };
      }
      const text = JSON.stringify(now);
      if (text !== last) { last = text; setBoxes(now); }
    };
    read();
    return () => cancelAnimationFrame(frame);
  }, [ids, mode]);

  /** Sposta il centro lì, senza farlo uscire dallo schermo. */
  const moveTo = (id: string, b: Box, x: number, y: number) => {
    const at = placeIn(useHudLayout.getState().layouts, mode, id);
    const cx = Math.max(0, Math.min(innerWidth, x)), cy = Math.max(0, Math.min(innerHeight, y));
    setHud(mode, id, { x: at.x + ((cx - b.x) / innerWidth) * 1000, y: at.y + ((cy - b.y) / innerHeight) * 1000 });
  };
  const reset = () => { if (pick === 'quadrante') dialToFactory(dial); setHud(mode, pick, { ...FACTORY, off: false }); };
  const press = (key: string, far: boolean): boolean => {
    if (key === 'next') { const i = items.findIndex((n) => n.id === pick); select(items[(i + (far && !pad ? items.length - 1 : 1)) % items.length].id); return true; }
    if (!item) return false;
    const s = innerHeight * (far ? 0.03 : 0.004), go = (dx: number, dy: number) => { if (box) moveTo(pick, box, box.x + dx, box.y + dy); };
    const does: Record<string, () => void> = {
      up: () => go(0, -s), down: () => go(0, s), left: () => go(-s, 0), right: () => go(s, 0),
      grow: () => setHud(mode, pick, { s: p.s + 5 }), shrink: () => setHud(mode, pick, { s: p.s - 5 }),
      ccw: () => setHud(mode, pick, { r: p.r - (far ? 15 : 3) }), cw: () => setHud(mode, pick, { r: p.r + (far ? 15 : 3) }),
      hide: () => setHud(mode, pick, { off: !p.off }), reset,
    };
    does[key]?.();
    return key in does;
  };
  const live = useRef(press);
  useEffect(() => { live.current = press; });
  useEffect(() => {
    const onKey = (e: KeyboardEvent) => {
      if (e.key === 'F7') { e.preventDefault(); closeMenu(); return; }
      const key = KEYS[e.key.length === 1 ? e.key.toLowerCase() : e.key];
      if (!key || (e.target instanceof HTMLInputElement && e.key.startsWith('Arrow'))) return;
      e.preventDefault();
      live.current(key, e.shiftKey);
    };
    window.addEventListener('keydown', onKey);
    const release = takePad({ stick: () => undefined, press: (key) => live.current(PAD[key] ?? key, true) });
    return () => { window.removeEventListener('keydown', onKey); release(); };
  }, []);

  const grab = (e: PointerEvent, how: (e: PointerEvent) => void) => {
    e.stopPropagation();
    e.currentTarget.setPointerCapture(e.pointerId);
    drag.current = how;
  };
  const startMove = (e: PointerEvent, id: string, b: Box) => {
    select(id);
    const at = placeIn(layouts, mode, id), sx = e.clientX, sy = e.clientY;
    grab(e, (m) => {
      const cx = Math.max(0, Math.min(innerWidth, b.x + m.clientX - sx)), cy = Math.max(0, Math.min(innerHeight, b.y + m.clientY - sy));
      setHud(mode, id, { x: at.x + ((cx - b.x) / innerWidth) * 1000, y: at.y + ((cy - b.y) / innerHeight) * 1000 });
    });
  };
  const startSize = (e: PointerEvent, b: Box) => {
    const from = Math.max(8, Math.hypot(e.clientX - b.x, e.clientY - b.y)), size = p.s;
    grab(e, (m) => setHud(mode, pick, { s: (size * Math.hypot(m.clientX - b.x, m.clientY - b.y)) / from }));
  };
  const startTurn = (e: PointerEvent, b: Box) => grab(e, (m) => {
    let r = (Math.atan2(m.clientY - b.y, m.clientX - b.x) * 180) / Math.PI + 90;
    if (r > 180) r -= 360;
    const near = Math.round(r / 45) * 45; // vicino a un angolo comodo scatta
    setHud(mode, pick, { r: Math.abs(r - near) <= 4 ? near : r });
  });
  const track = { onPointerMove: (e: PointerEvent) => drag.current?.(e), onPointerUp: () => { drag.current = null; }, onPointerCancel: () => { drag.current = null; } };

  // I riquadri piccoli stanno sopra i grandi, quello scelto sopra tutti.
  const drawn = items.filter((i) => boxes[i.id]).sort((a, b) => (a.id === pick ? 1 : b.id === pick ? -1 : boxes[b.id].w * boxes[b.id].h - boxes[a.id].w * boxes[a.id].h));

  return (
    <div className="hud-edit" onWheel={(e) => press(e.shiftKey ? (e.deltaY < 0 ? 'cw' : 'ccw') : e.deltaY < 0 ? 'grow' : 'shrink', false)} {...track}>
      {drawn.map(({ id, name }) => {
        const b = boxes[id], at = placeIn(layouts, mode, id), on = id === pick;
        return (
          <div
            key={id} className={`hud-edit-box ${on ? 'is-on' : ''} ${at.off ? 'is-off' : ''} ${b.empty ? 'is-empty' : ''}`} onPointerDown={(e) => startMove(e, id, b)}
            style={{ left: b.x, top: b.y, width: Math.max(18, b.w) + 8, height: Math.max(18, b.h) + 8, transform: `translate(-50%, -50%) rotate(${at.r}deg)` }}
          >
            <span className="hud-edit-name">{name}</span>
            {on && <i className="hud-edit-turn" title={tr('Ruota')} onPointerDown={(e) => startTurn(e, b)} />}
            {on && <i className="hud-edit-size" title={tr('Grandezza')} onPointerDown={(e) => startSize(e, b)} />}
          </div>
        );
      })}

      <section data-pad-root className="ui-panel ui-panel--solid hud-edit-panel" style={{ transform: `translate(calc(-50% + ${panel.x}px), calc(-50% + ${panel.y}px))` }} onPointerDown={(e) => e.stopPropagation()} onWheel={(e) => e.stopPropagation()}>
        <header onPointerDown={(e) => { const sx = e.clientX - panel.x, sy = e.clientY - panel.y; grab(e, (m) => setPanel({ x: m.clientX - sx, y: m.clientY - sy })); }}>
          <Move size={16} /><h1>{tr('Il tuo HUD')}</h1><span>{NAMES[mode] ?? mode}</span>
        </header>
        <div className="hud-edit-where" role="group" aria-label={tr('Dove vale')}>
          <button aria-pressed={!all} onClick={() => useHudLayout.setState({ all: false })}>{tr('Solo in questa modalità')}</button>
          <button aria-pressed={all} onClick={() => useHudLayout.setState({ all: true })}>{tr('In tutte')}</button>
        </div>
        <ul>
          {items.map((i) => {
            const at = placeIn(layouts, mode, i.id);
            return (
              <li key={i.id} className={i.id === pick ? 'is-on' : ''}>
                <button className="is-name" onClick={() => select(i.id)}>{i.name}</button>
                <button aria-label={at.off ? tr('Mostra: {0}', i.name) : tr('Nascondi: {0}', i.name)} onClick={() => { select(i.id); setHud(mode, i.id, { off: !at.off }); }}>{at.off ? <EyeOff size={16} /> : <Eye size={16} />}</button>
              </li>
            );
          })}
        </ul>
        {item && (
          <div className="hud-edit-tune">
            {pick === 'modalita' && <IconLooks mode={mode} />}
            <label>{tr('Grandezza')}<input type="range" className="slider" min={SIZE[0]} max={SIZE[1]} step={5} value={p.s} onChange={(e) => setHud(mode, pick, { s: Number(e.target.value) })} /><b>{p.s}%</b></label>
            <label>{tr('Rotazione')}<input type="range" className="slider" min={-180} max={180} step={1} value={p.r} onChange={(e) => setHud(mode, pick, { r: Number(e.target.value) })} /><b>{p.r}°</b></label>
            <button className="ui-btn" onClick={reset}><RotateCcw size={14} />{tr('Rimetti a posto: {0}', item.name)}</button>
          </div>
        )}
        <p>{pad ? tr('Frecce per spostare, LB e RB grandezza, LT e RT rotazione, X pezzo dopo, Y posto di fabbrica, B per uscire.') : tr('Trascina un pezzo. Rotella: grandezza. Shift e rotella: rotazione. Frecce: piccoli spostamenti. H: nascondi.')}</p>
        <label className="hud-edit-all"><input type="checkbox" checked={hudOn} onChange={(e) => setSetting('hud', e.target.checked)} />{tr('Mostra l\'HUD mentre gioco')}</label>
        <footer>
          <button className="ui-btn" onBlur={() => setSure(false)} onClick={() => { if (!sure) return setSure(true); setSure(false); if (outsideDial || dial === 'nexo') dialToFactory(dial); resetHud(mode, items.map((i) => i.id)); }}>{sure ? (all ? tr('Sicuro? Ovunque') : tr('Sicuro?')) : tr('Tutto di fabbrica')}</button>
          <button className="ui-btn ui-btn--primary" onClick={closeMenu}>{tr('Fatto')}</button>
        </footer>
      </section>
    </div>
  );
}
