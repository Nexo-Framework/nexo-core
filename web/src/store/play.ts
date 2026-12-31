import type { ItemStack } from '../lib/types';
import { create } from 'zustand';
import { uiSound } from '../lib/uiSounds';

/** Quello che i pannelli delle singole modalità mostrano: ogni voce arriva pronta dal client C#. */
export type AimExercise = 'grid' | 'flick' | 'track';
export interface AimView {
  phase: 'idle' | 'countdown' | 'running' | 'end'; exercise: AimExercise; level: number; timeMs: number; score: number; hits: number; shots: number;
  lost: number; accuracy: number; avgMs: number; record: number; newRecord: boolean; /** "esercizio:livello" -> record */ bests: Record<string, number>;
}
export interface RushView { show: boolean; dirty: number; vault: number; spot: string; seconds: number; goal: string; meters: number }
export interface RaidView { show: boolean; items: number; max: number; kg: number; maxKg: number; stash: number; /** secondi all'estrazione, -1 = fuori zona */ left: number; total: number; limbs: { head: number; torso: number; arms: number; legs: number } }
export interface RoyaleView { show: boolean; alive: number; seconds: number; closing: boolean; /** metri fuori dal cerchio */ outside: number }
export interface SportView {
  show: boolean; phase: 'training' | 'kickoff' | 'play' | 'setpiece' | 'goal' | 'end'; /** 0 rossi, 1 blu */ team: number; size: number; red: number; blue: number;
  seconds: number; /** secondi al fischio */ wait: number; note: string; /** tocca alla tua squadra */ mine: boolean; shots: number; points: number; record: number;
  /** tiro in carica 0..1, -1 = no */ power: number; /** secondi al prossimo scatto, 0 pronto, -1 attivo */ boost: number; radar: { k: 'me' | 'red' | 'blue' | 'ball'; x: number; y: number }[];
}
export interface PowerView { active: boolean; energy: number; overcharged: boolean; canEmp: boolean; empStunned: boolean }
export type Format = 'round' | 'chase' | 'arena' | 'ring';
export interface DuelQueue { joined: Format | ''; round: number; chase: number; arena: number; ring: number; startsInMs: number; ringInMs: number }
export interface DuelMatch {
  format: Format; phase: 'setup' | 'countdown' | 'running' | 'roundEnd' | 'end'; round: number; myScore: number; enemyScore: number; enemy: string; timeMs: number;
  role: 'fugitive' | 'chaser' | ''; health: number; alive: boolean; aliveCount: number; total: number; step: number; steps: number; progress: number; distance: number; result: string;
  /** solo gara a RB Ring */
  race?: { place: number; lap: number; laps: number; timeMs: number; bestMs: number; done: boolean } | null;
}
export interface WheelItem { icon: string; label: string; ammo: number; /** tante armi: uno spicchio per tipo, arma n di of */ type?: string; n?: number; of?: number; /** ruota dell'inventario: l'oggetto e il suo posto */ stack?: ItemStack; slot?: number }
export interface PvpMap { id: string; name: string; cat: string }
export interface PvpWeapon { id: string; label: string; ammo: number }
export interface PvpSelected { map: string; size: number; weapon: string; /** round da vincere */ rounds: number }
export interface PvpCount { map: string; size: number; count: number }
export interface PvpMatch {
  map: string; mapId: string; size: number; round: number; rounds: number; score0: number; score1: number; myTeam: number;
  phase: 'countdown' | 'live' | 'roundend' | 'over'; seconds: number; alive0: number; alive1: number; pause: number; winner: number;
}
export interface PvpView {
  maps: PvpMap[]; weapons: PvpWeapon[]; selected: PvpSelected; /** round decisi da chi è in coda da più tempo, 0 = nessuno */ queueRounds: number; queued: boolean; queue: number; counts: PvpCount[]; match: PvpMatch | null;
}
export interface PvpSquadreMap { id: string; name: string }
export interface PvpSquadreWeapon { id: string; label: string; ammo: number }
export interface PvpSquadreSelected { size: number; team: number; weapon: string; map: string; rounds: number }
export interface PvpSquadreCount { size: number; a: number; b: number }
export interface PvpSquadreVote { size: number; map: string; count: number }
export interface PvpSquadreMatch {
  map: string; mapId: string; size: number; round: number; rounds: number; scoreA: number; scoreB: number; myTeam: number;
  phase: 'countdown' | 'live' | 'roundend' | 'over'; seconds: number; aliveA: number; aliveB: number; pause: number; winner: number;
}
export interface PvpSquadreView {
  maps: PvpSquadreMap[]; weapons: PvpSquadreWeapon[]; selected: PvpSquadreSelected; queueRounds: number; queued: boolean; rotation: string;
  counts: PvpSquadreCount[]; votes: PvpSquadreVote[]; match: PvpSquadreMatch | null;
}

interface PlayState {
  aimlab: AimView; rush: RushView | null; raid: RaidView | null; royale: RoyaleView | null; sport: SportView | null;
  power: PowerView; queue: DuelQueue; duel: DuelMatch | null; wheel: WheelItem[]; wheelAt: number;
  pvp: PvpView; pvpsquadre: PvpSquadreView;
  aim: { show: boolean; scope: boolean; spread: number; enemy: boolean };
}

export const usePlay = create<PlayState>(() => ({
  aimlab: { phase: 'idle', exercise: 'grid', level: 1, timeMs: 0, score: 0, hits: 0, shots: 0, lost: 0, accuracy: 0, avgMs: 0, record: 0, newRecord: false, bests: {} },
  rush: null, raid: null, royale: null, sport: null,
  power: { active: false, energy: 0, overcharged: false, canEmp: false, empStunned: false },
  queue: { joined: '', round: 0, chase: 0, arena: 0, ring: 0, startsInMs: 0, ringInMs: 0 }, duel: null,
  wheel: [], wheelAt: -1,
  pvp: { maps: [], weapons: [], selected: { map: '', size: 1, weapon: '', rounds: 3 }, queueRounds: 0, queued: false, queue: 0, counts: [], match: null },
  pvpsquadre: { maps: [], weapons: [], selected: { size: 3, team: 0, weapon: '', map: '', rounds: 3 }, queueRounds: 0, queued: false, rotation: '', counts: [], votes: [], match: null },
  aim: { show: false, scope: false, spread: 0, enemy: false },
}));

export function setAimlab(next: Partial<AimView>): void {
  const prev = usePlay.getState().aimlab;
  const aimlab = { ...prev, ...next };
  // Un suono per ogni colpo: a segno o a vuoto.
  if (aimlab.phase === 'running' && prev.phase === 'running' && aimlab.shots > prev.shots) (aimlab.hits > prev.hits ? uiSound.hit : uiSound.miss)();
  usePlay.setState({ aimlab });
}
