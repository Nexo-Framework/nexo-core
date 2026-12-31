import { create } from 'zustand';
import { tr } from './i18n';
import { toMod } from './nui';

/** Centro in millesimi dello schermo e grandezza in percento. null = posto di fabbrica. */
export type DialPlace = [x: number, y: number, size: number];
export type DialId = 'corsa' | 'doppio' | 'olografico' | 'touge' | 'nexo';

/** Larghezza e altezza del disegno, le stesse di BOX in ench_drift/html/script.js. Quello di Nexo si misura sullo schermo. */
export const DIALS: { id: DialId; name: string; about: string; box: [number, number] | null }[] = [
  { id: 'corsa', name: tr('Corsa'), about: tr('Arco dei giri con la marcia al centro'), box: [560, 326] },
  { id: 'doppio', name: tr('Doppio quadrante'), about: tr('Contagiri e velocità con le lancette'), box: [704, 316] },
  { id: 'olografico', name: tr('Olografico'), about: tr('Barra dei giri e onde di luce che seguono il motore'), box: [600, 266] },
  { id: 'touge', name: 'Touge', about: tr('Display ambra che lampeggia al limitatore'), box: [586, 250] },
  { id: 'nexo', name: 'Nexo', about: tr('Quello di prima, tondo con angolo e gomme'), box: null },
];

export const SIZE_MIN = 50, SIZE_MAX = 200;
export const useDials = create<{ style: DialId; places: Partial<Record<DialId, DialPlace | null>> }>(() => ({ style: 'corsa', places: {} }));

/** what: leggi, scegli, sposta (mostralo con valori finti), azzera (DriftClient.Dials.cs). */
export const sendDial = (what: string, id = ''): void => void toMod('tachimetri', what, id);
export function dialToFactory(id: DialId): void {
  if (!useDials.getState().places[id]) return;
  useDials.setState((s) => ({ places: { ...s.places, [id]: null } }));
  sendDial('azzera', id);
}

const clamp = (v: number, min: number, max: number) => Math.max(min, Math.min(max, v));
const keep = (c: number, size: number, all: number) => (size >= all ? (all - size) / 2 : clamp(c - size / 2, 0, all - size));

/** Riquadro in pixel: non esce mai dallo schermo. size = misura in pixel a grandezza 100. */
export function dialRect(place: DialPlace, size: [number, number]) {
  const width = (size[0] * place[2]) / 100, height = (size[1] * place[2]) / 100;
  return { left: keep((place[0] / 1000) * innerWidth, width, innerWidth), top: keep((place[1] / 1000) * innerHeight, height, innerHeight), width, height };
}
/** Misura in pixel, a grandezza 100, di un disegno di ench_drift: 330 unità sono il 30% dello schermo in altezza. */
export const boxPixels = (box: [number, number]): [number, number] => [(box[0] * innerHeight * 0.3) / 330, (box[1] * innerHeight * 0.3) / 330];

/** Posto di fabbrica: in basso al centro, quello di Nexo in basso a destra. */
export const dialHome = (nexo: boolean, size: [number, number]): DialPlace => (nexo
  ? dialPlace(innerWidth - 28 - size[0] / 2, innerHeight - 24 - size[1] / 2, 100, size)
  : dialPlace(innerWidth / 2, innerHeight * 0.98 - size[1] / 2, 100, size));

/** Centro del riquadro, rimesso nei limiti: così le frecce rispondono subito anche dopo un bordo. */
export function dialPlace(cx: number, cy: number, percent: number, size: [number, number]): DialPlace {
  const s = clamp(Math.round(percent), SIZE_MIN, SIZE_MAX);
  const r = dialRect([(cx / innerWidth) * 1000, (cy / innerHeight) * 1000, s], size);
  return [Math.round(((r.left + r.width / 2) / innerWidth) * 1000), Math.round(((r.top + r.height / 2) / innerHeight) * 1000), s];
}
