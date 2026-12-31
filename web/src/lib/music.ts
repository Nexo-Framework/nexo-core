import { create } from 'zustand';
import type { MenuName } from './types';
import { useUi } from '../store/ui';
import { onNuiMessage } from './nui';
import menu1 from '../assets/music/menu_1.ogg';
import menu2 from '../assets/music/menu_2.ogg';
import menu3 from '../assets/music/menu_3.ogg';
import menu4 from '../assets/music/menu_4.ogg';

/**
 * Musica dei menu di ENCH 2: quattro brani originali, a ogni menu parte il successivo. Pausa, F5 e F10 la ripetono finché restano aperti,
 * inventario, telefono e notifiche ne fanno sentire un pezzo. Con la radio dell'auto accesa tace. Interruttore e volume nel menu di pausa.
 */
const TRACKS = [menu1, menu2, menu3, menu4];
/** entrata in ms; play = durata del pezzo, senza play si ripete */
const PLAY: Partial<Record<MenuName, { fadeIn: number; play?: number }>> = {
  pause: { fadeIn: 1200 },
  modes: { fadeIn: 900 },
  admin: { fadeIn: 800 },
  inventory: { fadeIn: 350, play: 10000 },
  phone: { fadeIn: 120, play: 2200 },
  notify: { fadeIn: 250, play: 6000 },
};
const LEVEL = 0.85, CLOSE_WAIT_MS = 2000, CLOSE_FADE_MS = 1200, SWITCH_FADE_MS = 380, END_FADE_MS = 450;
const ON = 'nexo-musica', VOLUME = 'nexo-musica-volume';

const clamp = (v: number): number => (Number.isFinite(v) ? Math.round(Math.min(100, Math.max(0, v))) : 50);
function saved(): { on: boolean; volume: number } {
  try { return { on: localStorage.getItem(ON) !== 'off', volume: clamp(Number(localStorage.getItem(VOLUME) ?? 50)) }; } catch { return { on: true, volume: 50 }; }
}
export const useMusic = create<{ on: boolean; volume: number }>(saved);

export function setMusic(change: Partial<{ on: boolean; volume: number }>): void {
  useMusic.setState(change);
  const { on, volume } = useMusic.getState();
  try { localStorage.setItem(ON, on ? 'on' : 'off'); localStorage.setItem(VOLUME, String(volume)); } catch { /* solo per questa sessione */ }
}

interface Voice { src: AudioBufferSourceNode; gain: GainNode }
let ctx: AudioContext | null = null;
let master: GainNode | null = null;
let voice: Voice | null = null;
let turn = 0; // cresce a ogni partenza o stop: un brano caricato in ritardo non parte più
let next = Math.floor(Math.random() * TRACKS.length);
let closing: number | undefined;
let radio = false;

const wanted = () => useMusic.getState().on && useMusic.getState().volume > 0 && !radio;

function stop(fadeMs: number): void {
  turn++;
  clearTimeout(closing);
  closing = undefined;
  if (!voice || !ctx) return;
  const { src, gain } = voice, t = ctx.currentTime;
  voice = null;
  gain.gain.cancelScheduledValues(t);
  gain.gain.setTargetAtTime(0, t, fadeMs / 4000);
  src.stop(t + fadeMs / 1000 + 0.1);
}

async function start(menu: MenuName): Promise<void> {
  const how = PLAY[menu];
  stop(SWITCH_FADE_MS);
  if (!how || !wanted()) return;
  const mine = turn;
  try {
    if (!ctx) {
      ctx = new AudioContext();
      master = ctx.createGain();
      master.gain.value = useMusic.getState().volume / 100;
      master.connect(ctx.destination);
    }
    if (ctx.state === 'suspended') void ctx.resume().catch(() => undefined);
    next = (next + 1) % TRACKS.length;
    // Si tiene in memoria solo il brano che suona: decodificato pesa una decina di MB.
    const buffer = await ctx.decodeAudioData(await (await fetch(TRACKS[next])).arrayBuffer());
    if (mine !== turn) return;
    const src = ctx.createBufferSource(), gain = ctx.createGain(), t = ctx.currentTime, fadeIn = how.fadeIn / 1000;
    src.buffer = buffer;
    src.loop = !how.play;
    gain.gain.setValueAtTime(0, t);
    gain.gain.linearRampToValueAtTime(LEVEL, t + fadeIn);
    src.connect(gain).connect(master!);
    src.start(t);
    if (how.play) {
      const end = t + how.play / 1000;
      gain.gain.setValueAtTime(LEVEL, end - END_FADE_MS / 1000);
      gain.gain.linearRampToValueAtTime(0, end);
      src.stop(end + 0.05);
    }
    const me = { src, gain };
    voice = me;
    src.onended = () => { gain.disconnect(); if (voice === me) voice = null; };
  } catch { /* audio non disponibile: i menu funzionano lo stesso */ }
}

export function startMusic(): void {
  useUi.subscribe((s, prev) => {
    if (s.menu === prev.menu) return;
    if (s.menu) void start(s.menu);
    else if (voice) closing = window.setTimeout(() => stop(CLOSE_FADE_MS), CLOSE_WAIT_MS);
    else stop(0);
  });
  useMusic.subscribe((s, prev) => {
    if (ctx && master) master.gain.setTargetAtTime(s.volume / 100, ctx.currentTime, 0.08);
    const was = prev.on && prev.volume > 0, is = s.on && s.volume > 0;
    if (was === is) return;
    const menu = useUi.getState().menu;
    if (is && menu) void start(menu);
    else if (!is) stop(SWITCH_FADE_MS);
  });
  onNuiMessage<{ msg: { action: string; own?: string } }>('radio', ({ msg }) => {
    if (msg?.action !== 'mix') return;
    radio = !!msg.own;
    if (radio && voice) stop(SWITCH_FADE_MS);
  });
}

/** Per l'anteprima: cosa sta suonando. */
export const musicState = () => ({ playing: voice !== null, loop: voice?.src.loop ?? false, track: next + 1, context: ctx?.state ?? 'none' });
