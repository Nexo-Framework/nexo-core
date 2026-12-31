import { useSettings } from '../../store/settings';
import { Spot } from './Spot';

/** Contatore FPS di ENCH 2: in alto a sinistra, sopra i pannelli dell'HUD. */
export function FpsCounter() {
  const show = useSettings((s) => s.showFps);
  const fps = useSettings((s) => s.fps);
  if (!show || fps < 0) return null;
  return <Spot id="fps" className="pointer-events-none fixed left-7 top-1"><div className="ui-num rounded bg-black/60 px-1.5 text-[11px] font-semibold leading-4 text-white">{fps} FPS</div></Spot>;
}
