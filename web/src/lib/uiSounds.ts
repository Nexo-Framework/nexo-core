import { create } from 'zustand';

/**
 * Suoni dell'interfaccia (da ENCH 2), sintetizzati in Web Audio: nessun file da scaricare e nessuna licenza da rispettare.
 * Il volume (0-100) resta nel FiveM del giocatore.
 */
const KEY = 'nexo-volume';
const clamp = (v: number): number => (Number.isFinite(v) ? Math.round(Math.min(100, Math.max(0, v))) : 50);
function saved(): number {
  try { return clamp(Number(localStorage.getItem(KEY) ?? 50)); } catch { return 50; }
}
export const useUiVolume = create<{ volume: number }>(() => ({ volume: saved() }));

export function setUiVolume(value: number): void {
  const volume = clamp(value);
  useUiVolume.setState({ volume });
  try { localStorage.setItem(KEY, String(volume)); } catch { /* solo per questa sessione */ }
}

let ctx: AudioContext | null = null;

/** Nota breve che passa da una frequenza a un'altra. */
function sweep(from: number, to: number, seconds: number, level: number, type: OscillatorType, delay = 0): void {
  const volume = useUiVolume.getState().volume / 100;
  if (volume === 0) return;
  try {
    ctx ??= new AudioContext();
    if (ctx.state === 'suspended') void ctx.resume().catch(() => undefined);
    const start = ctx.currentTime + delay;
    const osc = ctx.createOscillator();
    const gain = ctx.createGain();
    osc.type = type;
    osc.frequency.setValueAtTime(from, start);
    osc.frequency.exponentialRampToValueAtTime(to, start + seconds);
    gain.gain.setValueAtTime(0.0001, start);
    gain.gain.exponentialRampToValueAtTime(Math.max(0.0002, level * volume), start + 0.008);
    gain.gain.exponentialRampToValueAtTime(0.0001, start + seconds);
    osc.connect(gain).connect(ctx.destination);
    osc.start(start);
    osc.stop(start + seconds + 0.02);
  } catch {
    /* audio non disponibile: l'interfaccia funziona lo stesso */
  }
}

export const uiSound = {
  open: () => {
    sweep(90, 42, 0.32, 0.7, 'sine');
    sweep(260, 780, 0.18, 0.12, 'sawtooth', 0.02);
  },
  hover: () => sweep(1500, 1900, 0.035, 0.08, 'triangle'),
  filter: () => sweep(420, 840, 0.07, 0.2, 'triangle'),
  select: () => {
    sweep(220, 660, 0.16, 0.22, 'sawtooth');
    sweep(880, 1760, 0.22, 0.12, 'sine', 0.09);
  },
  click: () => {
    sweep(620, 210, 0.09, 0.32, 'triangle');
    sweep(140, 60, 0.12, 0.45, 'sine');
  },
  hit: () => sweep(1100, 1650, 0.06, 0.3, 'triangle'),
  miss: () => sweep(240, 130, 0.08, 0.25, 'sine'),
  shutter: () => {
    sweep(2600, 900, 0.04, 0.3, 'square');
    sweep(1500, 500, 0.06, 0.25, 'square', 0.09);
  },
};
