import { tr } from './i18n';

/** Tasti predefiniti mostrati nel menu pausa, per tastiera e per controller (nomi Xbox). Chi cambia un tasto nel codice aggiorna anche qui. */
export interface KeyHint { keys: string[]; label: string; hold?: boolean }

const WHEEL: KeyHint = { keys: ['TAB'], label: tr('Ruota delle armi'), hold: true };
const USE: KeyHint = { keys: ['E'], label: tr('Usa: negozi, lavori, sedi') };
const LOOT: KeyHint = { keys: ['E'], label: tr('Apri le casse') };
const OWN_MENU: KeyHint = { keys: ['F6'], label: tr('Menu della modalità') };

/** Un comando con il tasto e il pulsante del controller: lo usano sia il menu di pausa sia la guida F1 della modalità. */
export interface DualKey { label: string; keys: string[]; pad: string[]; hold?: boolean; padHold?: boolean }
export const RIDE_KEYS: DualKey[] = [
  { label: tr('Gas'), keys: ['W'], pad: ['RT'] },
  { label: tr('Freno'), keys: ['S'], pad: ['LT'] },
  { label: tr('Freno a mano'), keys: [tr('Spazio')], pad: ['RB'] },
  { label: tr('Curva'), keys: ['A', 'D'], pad: [tr('Levetta sinistra')] },
];
export const RESET_KEY: DualKey = { label: tr('Rimetti la moto in pista'), keys: ['Backspace'], pad: [tr('VISUALE')], padHold: true };
export const GEAR_KEYS: DualKey[] = [
  { label: tr('Moto: cambio automatico o manuale'), keys: ['U'], pad: ['B'], padHold: true },
  { label: tr('Moto, cambio manuale: marcia su'), keys: ['↑'], pad: ['RB'] },
  { label: tr('Moto, cambio manuale: marcia giù'), keys: ['↓'], pad: ['LB'] },
  { label: tr('Moto, cambio manuale: frizione'), keys: ['X'], pad: ['LT'], hold: true, padHold: true },
  { label: tr('Moto, cambio manuale: freno davanti'), keys: [tr('Spazio')], pad: [tr('Levetta destra ↑')], hold: true, padHold: true },
  { label: tr('Moto, cambio manuale: freno dietro'), keys: ['S'], pad: [tr('Levetta destra ↓')], hold: true, padHold: true },
  { label: tr('Moto, cambio manuale: togli o rimetti la frizione'), keys: ['O'], pad: [tr('Menu della modalità')] },
];
/** iPower: marce a mano, con o senza frizione. */
export const IPOWER_KEYS: DualKey[] = [
  { label: tr('iPower: cambio automatico o manuale'), keys: ['U'], pad: ['B'], padHold: true },
  { label: tr('iPower, manuale: marcia su'), keys: ['↑'], pad: ['RB'] },
  { label: tr('iPower, manuale: marcia giù, retro sotto la folle'), keys: ['↓'], pad: ['LB'] },
  { label: tr('iPower, manuale: togli o rimetti la frizione'), keys: ['O'], pad: [tr('Menu della modalità')] },
  { label: tr('iPower, manuale con frizione: frizione'), keys: ['X'], pad: ['LT'], hold: true, padHold: true },
  { label: tr('iPower, manuale con frizione: freno'), keys: ['S'], pad: [tr('Levetta destra ↓')], hold: true, padHold: true },
  { label: tr('iPower, manuale: impulso EMP'), keys: ['E'], pad: ['A'] },
];
/** iPower: NOS e tachimetro, gli stessi del Drift. */
export const IPOWER_NOS: DualKey = { label: tr('NOS'), keys: ['SHIFT'], pad: ['X'], hold: true, padHold: true };
export const IPOWER_DIAL: DualKey = { label: tr('Cambia tachimetro'), keys: ['J'], pad: ['↑'], padHold: true };
export const IPOWER_EMP: DualKey = { label: tr('Impulso EMP'), keys: ['E'], pad: ['LB'] };
export const IPOWER_RESET: DualKey = { label: tr("Rimetti in pista l'auto (gara a RB Ring)"), keys: ['Backspace'], pad: [tr('VISUALE')], padHold: true };
/** Auto del Drift: stessi pedali delle moto in manuale, piu' il tachimetro. */
export const DRIFT_KEYS: DualKey[] = [
  { label: tr('Drift: cambio automatico o manuale'), keys: ['U'], pad: ['B'], padHold: true },
  { label: tr('Drift: cambia tachimetro'), keys: ['J'], pad: ['↑'], padHold: true },
  { label: tr('Drift, cambio manuale: marcia su'), keys: ['↑'], pad: ['RB'] },
  { label: tr('Drift, cambio manuale: marcia giù, retro sotto la folle'), keys: ['↓'], pad: ['LB'] },
  { label: tr('Drift, cambio manuale: frizione'), keys: ['X'], pad: ['LT'], hold: true, padHold: true },
  { label: tr('Drift, cambio manuale: freno'), keys: ['S'], pad: [tr('Levetta destra ↓')], hold: true, padHold: true },
  { label: tr('Drift, cambio manuale: freno a mano'), keys: [tr('Spazio')], pad: [tr('Levetta destra ↑')], hold: true, padHold: true },
  { label: tr('Drift, cambio manuale: NOS'), keys: ['SHIFT'], pad: ['A'], hold: true, padHold: true },
  { label: tr('Drift, cambio manuale: togli o rimetti la frizione'), keys: ['O'], pad: [tr('Guida F1')] },
];
export const DRIFT_RESET: DualKey = { label: tr("Rimetti in pista l'auto (Drift)"), keys: ['Backspace'], pad: [tr('VISUALE')], padHold: true };
const asKeys = (d: DualKey): KeyHint => ({ label: d.label, keys: d.keys, hold: d.hold });
const asPad = (d: DualKey): KeyHint => ({ label: d.label, keys: d.pad, hold: d.padHold });
const SHOULDER: KeyHint = { keys: ['H'], label: tr('Visuale: spalla destra o sinistra') };
const CITY: KeyHint[] = [
  USE,
  { keys: ['TAB', 'F2'], label: tr('Inventario') },
  { keys: ['1 - 5'], label: tr('Oggetti rapidi') },
  { keys: ['K'], label: tr("Baule dell'auto vicina") },
  { keys: ['Q'], label: tr('Radio in auto') },
  SHOULDER,
];

const KEYS: Record<string, KeyHint[]> = {
  lobby: [{ keys: ['E'], label: tr('Usa quello che inquadri') }, { keys: ['TAB', 'F2'], label: tr('Inventario') }, { keys: ['1 - 5'], label: tr('Oggetti rapidi') }, SHOULDER],
  rpfull: CITY,
  rpsemi: CITY,
  arena: [
    WHEEL,
    { keys: ['Q', 'E'], label: tr('Mentre miri: sporgiti a sinistra o a destra'), hold: true },
    { keys: ['\\'], label: tr('Riparo, entra ed esci (tasto sopra TAB)') },
    { keys: ['Z'], label: tr('Allontana la minimappa per 2 secondi') },
  ],
  duello: [WHEEL],
  gangwar: [WHEEL, OWN_MENU],
  survival: [WHEEL],
  battleroyale: [WHEEL, LOOT],
  extraction: [WHEEL, LOOT],
  rush: [WHEEL, { keys: ['E'], label: tr('Rapina, raccogli la borsa, usa la cassaforte') }],
  pvp: [OWN_MENU],
  pvpsquadre: [OWN_MENU],
  aimlab: [OWN_MENU],
  ipower: [OWN_MENU, { keys: ['E'], label: tr('Impulso EMP') }, asKeys(IPOWER_NOS), asKeys(IPOWER_DIAL), asKeys(IPOWER_RESET), ...IPOWER_KEYS.map(asKeys)],
  drift: [{ keys: ['SHIFT'], label: 'NOS', hold: true }, { keys: ['Backspace'], label: tr("Rimetti in pista l'auto (Drift)") }, ...DRIFT_KEYS.map(asKeys)],
  moto: [OWN_MENU, asKeys(RESET_KEY), ...GEAR_KEYS.map(asKeys)],
  motocross: [asKeys(RESET_KEY)],
  sport: [
    { keys: ['E'], label: tr('Passaggio') },
    { keys: [tr('Tasto destro')], label: tr('Tiro caricato'), hold: true },
    { keys: ['F'], label: tr('Scivolata') },
    { keys: ['Q'], label: tr('Tuffo del portiere') },
    { keys: ['H'], label: tr('Tiro potente') },
  ],
};

export const COMMON_KEYS: KeyHint[] = [
  { keys: ['ESC'], label: tr('Menu di pausa') },
  { keys: ['M'], label: tr('Mappa sul tablet') },
  { keys: ['F1'], label: tr("Guida: cosa c'è e come provarlo") },
  { keys: ['F5'], label: tr('Modalità') },
  { keys: ['F4'], label: tr('Full RP e Semi RP') },
  { keys: ['F3'], label: tr('Telefono') },
  { keys: ['T'], label: 'Chat' },
  { keys: ['I'], label: tr('Prima persona') },
  { keys: ['V'], label: tr('Cambia visuale') },
  { keys: ['F7'], label: tr('Sposta e ridimensiona l\'HUD') },
  { keys: ['F10', 'F11'], label: tr('Admin: pannello completo o rapido') },
];

const PAD_WHEEL: KeyHint = { keys: ['LB'], label: tr('Ruota delle armi'), hold: true };
const PAD_USE: KeyHint = { keys: ['▶'], label: tr('Usa quello che inquadri') };
const PAD_LOOT: KeyHint = { keys: ['▶'], label: tr('Apri le casse') };
const PAD: Record<string, KeyHint[]> = {
  lobby: [PAD_USE],
  rpfull: [PAD_USE],
  rpsemi: [PAD_USE],
  arena: [
    { keys: ['LB'], label: tr('Ruota delle armi (senza mirare)'), hold: true },
    { keys: ['LB', 'RB'], label: tr('Mentre miri: sporgiti a sinistra o a destra'), hold: true },
    { keys: ['RB'], label: tr('Riparo (senza mirare)') },
  ],
  duello: [PAD_WHEEL],
  gangwar: [PAD_WHEEL],
  survival: [PAD_WHEEL],
  battleroyale: [PAD_WHEEL, PAD_LOOT],
  extraction: [PAD_WHEEL, PAD_LOOT],
  rush: [PAD_WHEEL, { keys: ['▶'], label: tr('Rapina, raccogli la borsa, usa la cassaforte') }],
  ipower: [{ keys: ['LB'], label: tr('Impulso EMP') }, asPad(IPOWER_NOS), asPad(IPOWER_DIAL), asPad(IPOWER_RESET), ...IPOWER_KEYS.map(asPad)],
  drift: [{ keys: ['LB'], label: 'NOS', hold: true }, { keys: [tr('VISUALE')], label: tr("Rimetti in pista l'auto (Drift)"), hold: true }, ...DRIFT_KEYS.map(asPad)],
  moto: [asPad(RESET_KEY), ...GEAR_KEYS.map(asPad)],
  motocross: [asPad(RESET_KEY)],
  sport: [
    { keys: ['LB'], label: tr('Passaggio') },
    { keys: ['LT'], label: tr('Tiro caricato'), hold: true },
    { keys: ['Y'], label: tr('Scivolata') },
    { keys: ['RB'], label: tr('Tuffo del portiere') },
  ],
};

export const PAD_COMMON: KeyHint[] = [
  { keys: ['▼'], label: tr('Ruota dei menu: scegli con la levetta destra e lascia'), hold: true },
  { keys: ['▲'], label: tr('Telefono') },
  { keys: ['START'], label: tr('Menu di pausa') },
  { keys: ['A', 'B'], label: tr('Nei menu: conferma e indietro') },
  { keys: ['LB', 'RB'], label: tr('Nei menu: cambia scheda') },
  { keys: ['LT', 'RT'], label: tr('Nelle impostazioni: cambia categoria') },
];

export const modeKeys = (mode: string, pad: boolean): KeyHint[] => (pad ? PAD : KEYS)[mode] ?? [];
