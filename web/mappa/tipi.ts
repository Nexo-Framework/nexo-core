import { Bike, Box, Briefcase, Car, Coffee, Crosshair, Flag, Hospital, House, Landmark, Leaf, MapPin, Package, Shield, Shirt, Skull, Store, Swords, Target, Warehouse } from '@lucide/svelte';

/** Categorie dei punti: nome, colore, icona. | EN: point categories. */
export const TIPI: Record<string, { it: string; en: string; c: string; i: typeof MapPin }> = {
  modalita: { it: 'Modalità', en: 'Modes', c: '#2dd4bf', i: Swords },
  locale: { it: 'Locali', en: 'Venues', c: '#22d3ee', i: Coffee },
  ospedale: { it: 'Ospedali', en: 'Hospitals', c: '#f87171', i: Hospital },
  negozio: { it: 'Negozi', en: 'Shops', c: '#4ade80', i: Store },
  abbigliamento: { it: 'Abbigliamento', en: 'Clothing', c: '#60a5fa', i: Shirt },
  armeria: { it: 'Armerie', en: 'Gun shops', c: '#fb7185', i: Crosshair },
  deposito: { it: 'Depositi', en: 'Storage', c: '#a3a3f5', i: Package },
  garage: { it: 'Garage', en: 'Garages', c: '#38bdf8', i: Warehouse },
  sequestro: { it: 'Sequestri', en: 'Impounds', c: '#f97316', i: Shield },
  concessionario: { it: 'Concessionari', en: 'Dealers', c: '#facc15', i: Car },
  casa: { it: 'Case', en: 'Houses', c: '#86efac', i: House },
  lavoro: { it: 'Lavori', en: 'Jobs', c: '#fdba74', i: Briefcase },
  attivita: { it: 'Attività', en: 'Activities', c: '#c4b5fd', i: Leaf },
  base: { it: 'Basi e partenze', en: 'Bases and starts', c: '#f1f5f9', i: Flag },
  gara: { it: 'Gare', en: 'Races', c: '#2dd4bf', i: Bike },
  cassa: { it: 'Casse', en: 'Crates', c: '#fbbf24', i: Box },
  uscita: { it: 'Uscite e rifugi', en: 'Exits and safehouses', c: '#34d399', i: Target },
  rapina: { it: 'Rapine', en: 'Robberies', c: '#f43f5e', i: Landmark },
  zombie: { it: 'Zombie', en: 'Zombies', c: '#a3e635', i: Skull },
};

export interface Punto { t: string; n: string; x: number; y: number }
export interface Luoghi { nome: string; punti: Punto[]; cerchi: { n: string; x: number; y: number; r: number; c: string }[]; linee: { n: string; c: string; p: number[]; chiusa?: boolean }[]; aree: { n: string; c: string; p: number[] }[] }
export interface Emergenza { id: number; n: string; ente: string; x: number; y: number; r: number; c: string; fine: number }
export interface Io { x: number; y: number; h: number; wx?: number; wy?: number; via?: string; zona?: string; amici?: { x: number; y: number }[]; segnali?: { x: number; y: number }[]; anelli?: { x: number; y: number; r: number; c: string }[]; gang?: { n: string; o: number; p: number }[] }
