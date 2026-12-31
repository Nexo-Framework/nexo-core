// Dove sta ogni riquadro nella pagina, in pixel. Le stesse misure sono in resources/nexo_cyber/animati.lua: se cambi qui, cambia anche la'.
export interface Posto { id: string; x: number; y: number; w: number; h: number }
const TV = ['rpfull', 'rpsemi', 'arena', 'rush'];
const PC = ['gungame', 'duello', 'gangwar', 'battleroyale', 'extraction', 'survival', 'aimlab', 'drift', 'ipower', 'sport', 'gta1'];
// I due schermi del cabinato arcade (4:3, come i pannelli veri): PvP Squadre a sinistra, PvP Mappe a destra.
const ARCADE = ['pvpsquadre', 'pvp'];

export const PAGINE: Record<string, { w: number; h: number; posti: Posto[] }> = {
  ingressi: {
    w: 3072, h: 1584,
    posti: [
      ...TV.map((id, i) => ({ id, x: i * 768, y: 0, w: 768, h: 432 })),
      ...PC.map((id, i) => ({ id, x: (i % 4) * 768, y: 432 + Math.floor(i / 4) * 384, w: 768, h: 384 })),
    ],
  },
  arcade: {
    w: 1536, h: 600,
    posti: ARCADE.map((id, i) => ({ id, x: i * 768, y: 0, w: 768, h: 600 })),
  },
  loghi: {
    w: 2048, h: 1792,
    posti: [
      { id: 'insegna', x: 0, y: 0, w: 1024, h: 456 },
      { id: 'grande', x: 1024, y: 0, w: 1024, h: 456 },
      { id: 'sala1', x: 0, y: 460, w: 640, h: 284 },
      { id: 'sala2', x: 640, y: 460, w: 640, h: 284 },
      { id: 'porta1', x: 1280, y: 460, w: 512, h: 228 },
      { id: 'porta2', x: 1280, y: 692, w: 512, h: 228 },
      { id: 'manifesto', x: 0, y: 1072, w: 712, h: 720 },
      { id: 'retro', x: 716, y: 1072, w: 556, h: 720 },
    ],
  },
};
