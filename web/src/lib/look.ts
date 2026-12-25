import { tr } from './i18n';
/** Aspetto del personaggio: elenco fisso di numeri. L'ordine deve combaciare con src/Shared/Look.cs. */
export const L = { sex: 0, parentA: 1, parentB: 2, shapeMix: 3, skinMix: 4, face: 5, hair: 25, hairColor: 26, hairLight: 27, eyes: 28, overlay: 29, cloth: 53, prop: 65 } as const;

export type Look = number[];
export const parseLook = (csv: string): Look => csv.split(',').map(Number);

/** I genitori sono i volti di GTA Online, in ordine di id: 0-20 e 42-44 uomini, 21-41 e 45 donne. */
export const PARENTS = [
  'Benjamin', 'Daniel', 'Joshua', 'Noah', 'Andrew', 'Juan', 'Alex', 'Isaac', 'Evan', 'Ethan', 'Vincent', 'Angel', 'Diego', 'Adrian', 'Gabriel', 'Michael', 'Santiago', 'Kevin', 'Louis', 'Samuel', 'Anthony',
  'Hannah', 'Audrey', 'Jasmine', 'Giselle', 'Amelia', 'Isabella', 'Zoe', 'Ava', 'Camila', 'Violet', 'Sophia', 'Evelyn', 'Nicole', 'Ashley', 'Grace', 'Brianna', 'Natalie', 'Olivia', 'Elizabeth', 'Charlotte', 'Emma',
  'Claude', 'Niko', 'John', 'Misty',
];

/** Tratti del viso di GTA (indice 0-19), raggruppati come li cerca una persona. [indice, nome, a sinistra, a destra] */
export const FACE_GROUPS: { title: string; rows: [number, string, string, string][] }[] = [
  { title: tr('Naso'), rows: [[0, tr('Larghezza'), tr('stretto'), tr('largo')], [1, tr('Altezza punta'), tr('alta'), tr('bassa')], [2, tr('Lunghezza'), tr('lungo'), tr('corto')], [3, tr('Dorso'), tr('curvo'), tr('dritto')], [4, tr('Inclinazione punta'), tr('su'), tr('giù')], [5, tr('Storto'), tr('a destra'), tr('a sinistra')]] },
  { title: tr('Occhi e fronte'), rows: [[11, tr('Apertura occhi'), tr('grandi'), tr('stretti')], [6, tr('Altezza sopracciglia'), tr('alte'), tr('basse')], [7, tr('Sporgenza fronte'), tr('in fuori'), tr('in dentro')]] },
  { title: tr('Guance e bocca'), rows: [[8, tr('Altezza zigomi'), tr('alti'), tr('bassi')], [9, tr('Larghezza zigomi'), tr('larghi'), tr('stretti')], [10, tr('Guance'), tr('piene'), tr('scavate')], [12, tr('Labbra'), tr('grosse'), tr('sottili')]] },
  { title: tr('Mascella e mento'), rows: [[13, tr('Larghezza mascella'), tr('stretta'), tr('larga')], [14, tr('Forma mascella'), tr('tonda'), tr('squadrata')], [15, tr('Altezza mento'), tr('su'), tr('giù')], [16, tr('Sporgenza mento'), tr('in dentro'), tr('in fuori')], [17, tr('Larghezza mento'), tr('a punta'), tr('squadrato')], [18, tr('Fossetta'), tr('no'), tr('marcata')], [19, tr('Collo'), tr('sottile'), tr('grosso')]] },
];

/** Posto nell'elenco overlay, nome, usa un colore, solo uomo. */
export const OVERLAYS: { i: number; label: string; color?: 'hair' | 'makeup'; male?: boolean }[] = [
  { i: 2, label: tr('Sopracciglia'), color: 'hair' },
  { i: 1, label: tr('Barba'), color: 'hair', male: true },
  { i: 3, label: tr('Rughe') },
  { i: 0, label: tr('Imperfezioni') },
  { i: 7, label: tr('Lentiggini e nei') },
  { i: 4, label: tr('Trucco occhi') },
  { i: 5, label: tr('Fard'), color: 'makeup' },
  { i: 6, label: tr('Rossetto'), color: 'makeup' },
];

export const CLOTHES: { at: number; label: string; none?: boolean; hint?: string }[] = [
  { at: L.cloth + 10, label: tr('Maglia o giacca') },
  { at: L.cloth + 8, label: tr('Sotto la giacca') },
  { at: L.cloth, label: tr('Braccia'), hint: tr('Se vedi buchi tra maglia e braccia, cambia questo.') },
  { at: L.cloth + 2, label: tr('Pantaloni') },
  { at: L.cloth + 4, label: tr('Scarpe') },
  { at: L.cloth + 6, label: tr('Collane e sciarpe') },
  { at: L.prop, label: tr('Cappello'), none: true },
  { at: L.prop + 2, label: tr('Occhiali'), none: true },
];

/**
 * Capi per i completi a caso: solo modelli del gioco base, mai pezzi vuoti o intimo.
 * top = [maglia, braccia giuste per quella maglia]: con le braccia sbagliate si vedono buchi.
 */
const WARDROBE = [
  { // uomo
    top: [[0, 0], [1, 0], [5, 5], [8, 8], [9, 0], [12, 12], [13, 11], [14, 12], [16, 0], [17, 5], [22, 0], [26, 11], [33, 0], [34, 0], [36, 5], [38, 8], [39, 0], [41, 12], [42, 11], [44, 0], [47, 0]],
    legs: [0, 1, 3, 4, 5, 7, 8, 9, 10, 12, 15, 17, 22, 24, 25, 31],
    shoes: [1, 3, 4, 7, 8, 9, 10, 12, 14, 15, 18, 20, 21, 23, 28, 32, 36],
    neck: [16, 30, 34, 42, 43, 45, 46, 47],
    hat: [2, 4, 5, 6, 7, 12, 13, 14, 20, 21, 25, 26, 29, 30],
    glasses: [2, 3, 4, 5, 7, 8, 9, 10, 12, 13, 17, 18, 19, 20],
  },
  { // donna
    top: [[16, 4], [17, 9], [23, 0], [26, 12], [27, 0], [30, 2], [32, 4], [33, 4], [36, 11], [37, 4], [38, 2], [40, 2]],
    legs: [0, 1, 2, 3, 4, 6, 7, 8, 10, 11, 12, 14, 24, 27, 30, 36, 37],
    shoes: [2, 3, 4, 6, 7, 8, 9, 10, 11, 13, 14, 22, 29, 30, 31, 37],
    neck: [6, 7, 9, 11, 13, 15, 29, 30, 32, 33],
    hat: [4, 5, 6, 7, 9, 12, 13, 14, 20, 21, 22, 26, 28, 29],
    glasses: [0, 1, 2, 3, 4, 7, 9, 11, 14, 18, 19, 20, 21, 24],
  },
];
const NO_UNDERSHIRT = 15;
const pick = <T,>(list: T[]): T => list[Math.floor(Math.random() * list.length)];

/** Accessori: collana, cappello, occhiali (posto del modello; la variante e' il posto dopo). */
export const ACCESSORIES: number[] = [L.cloth + 6, L.prop, L.prop + 2];
/** Vestiti dei completi a caso che hanno un colore da scegliere: maglia, pantaloni, scarpe. */
export const OUTFIT: number[] = [L.cloth + 10, L.cloth + 2, L.cloth + 4];

/** Maglia, pantaloni e scarpe a caso; viso e accessori restano. I colori si scelgono dopo, quando il gioco dice quanti sono. */
export function randomOutfit(look: Look): Look {
  const w = WARDROBE[look[L.sex]];
  const v = [...look];
  const [top, arms] = pick(w.top);
  for (const at of [...OUTFIT, L.cloth, L.cloth + 8]) v[at + 1] = 0;
  v[L.cloth] = arms;
  v[L.cloth + 8] = NO_UNDERSHIRT;
  v[L.cloth + 10] = top;
  v[L.cloth + 2] = pick(w.legs);
  v[L.cloth + 4] = pick(w.shoes);
  return v;
}

export function withoutAccessories(look: Look): Look {
  const v = [...look];
  for (const at of ACCESSORIES) { v[at] = at >= L.prop ? -1 : 0; v[at + 1] = 0; }
  return v;
}
export const hasAccessories = (look: Look): boolean => ACCESSORIES.some((at) => look[at] > (at >= L.prop ? -1 : 0));

/** Collana, cappello e occhiali a caso: almeno uno, non sempre tutti e tre. */
export function randomAccessories(look: Look): Look {
  const w = WARDROBE[look[L.sex]];
  const v = withoutAccessories(look);
  const lists = [w.neck, w.hat, w.glasses];
  const sure = Math.floor(Math.random() * 3);
  ACCESSORIES.forEach((at, i) => { if (i === sure || Math.random() < 0.5) v[at] = pick(lists[i]); });
  return v;
}

/** Colore a caso per i capi indicati, tra le varianti che esistono davvero per i modelli indossati. */
export function randomVariants(look: Look, max: Look, places: number[]): Look {
  const v = [...look];
  for (const at of places) if (v[at] >= 0) v[at + 1] = Math.floor(Math.random() * (Math.min(63, Math.max(0, max[at + 1] ?? 0)) + 1));
  return v;
}
/** true se i due aspetti hanno gli stessi modelli addosso (i colori possono essere diversi). */
export const sameModels = (a: Look, b: Look): boolean => a[L.sex] === b[L.sex] && [...OUTFIT, ...ACCESSORIES].every((at) => a[at] === b[at]);

/** Viso, pelle e capelli a caso; vestiti e sesso restano. */
export function randomLook(look: Look, max: Look): Look {
  const r = (a: number, b: number) => Math.floor(a + Math.random() * (b - a + 1));
  const v = [...look];
  v[L.parentA] = r(0, 20);
  v[L.parentB] = r(21, 41);
  v[L.shapeMix] = v[L.sex] === 0 ? r(0, 55) : r(45, 100);
  v[L.skinMix] = r(0, 100);
  for (let i = 0; i < 20; i++) v[L.face + i] = r(-45, 45);
  v[L.hair] = r(0, Math.max(1, max[L.hair] ?? 20));
  v[L.hairColor] = v[L.hairLight] = v[L.overlay + 8] = r(0, 28);
  v[L.overlay + 6] = r(0, 20);
  v[L.eyes] = r(0, 7);
  return v;
}
