import type Hls from 'hls.js';
import type { DeckState, Mix, Source, Station } from './types';

/**
 * Motore audio. Ogni stazione che si sente e' un "lettore": flusso -> filtro (ovattato) -> lato -> volume.
 * Cambiando stazione il vecchio lettore sfuma mentre il nuovo sale; finche' il nuovo si collega si sente un filo di fruscio.
 */
const RETRY_MS = [2000, 6000, 15000, 30000];
const LINGER_MS = 3500; // un lettore spento resta collegato un attimo: tornare indietro e' immediato
const STALL_MS = 12000;
const HISS = 0.05;

type Report = (id: string, state: DeckState | null) => void;

class Deck {
  readonly audio = new Audio();
  readonly filter: BiquadFilterNode;
  readonly pan: StereoPannerNode;
  readonly gain: GainNode;
  private readonly input: MediaElementAudioSourceNode;
  private hls: Hls | null = null;
  private retry: ReturnType<typeof setTimeout> | undefined;
  private stall: ReturnType<typeof setTimeout> | undefined;
  private failures = 0;
  private closed = false;
  state: DeckState = 'loading';
  dropAt = 0;

  constructor(
    ctx: AudioContext,
    out: AudioNode,
    readonly station: Station,
    private readonly report: Report,
  ) {
    this.audio.crossOrigin = 'anonymous';
    this.audio.preload = 'none';
    this.input = ctx.createMediaElementSource(this.audio);
    this.filter = ctx.createBiquadFilter();
    this.filter.type = 'lowpass';
    this.filter.frequency.value = 20000;
    this.pan = ctx.createStereoPanner();
    this.gain = ctx.createGain();
    this.gain.gain.value = 0;
    this.input.connect(this.filter).connect(this.pan).connect(this.gain).connect(out);
    this.audio.addEventListener('playing', () => {
      this.failures = 0;
      clearTimeout(this.stall);
      this.set('playing');
    });
    this.audio.addEventListener('waiting', () => this.watch());
    this.audio.addEventListener('ended', () => this.fail('flusso finito'));
    this.audio.addEventListener('error', () => {
      if (!this.hls) this.fail(`errore ${this.audio.error?.code ?? '?'}`);
    });
    this.connect();
  }

  private set(state: DeckState): void {
    if (this.closed || this.state === state) return;
    this.state = state;
    this.report(this.station.id, state);
  }

  private watch(): void {
    this.set('loading');
    clearTimeout(this.stall);
    this.stall = setTimeout(() => this.fail('nessun dato'), STALL_MS);
  }

  private connect(): void {
    if (this.closed) return;
    this.release();
    this.watch();
    const { url } = this.station;
    if (/\.m3u8(\?|$)/i.test(url)) {
      void this.stream(url);
      return;
    }
    this.audio.src = url;
    this.play();
  }

  /** La libreria dei flussi HLS si carica solo se una stazione la usa. */
  private async stream(url: string): Promise<void> {
    const { default: Lib } = await import('hls.js/light');
    if (this.closed || this.retry !== undefined) return;
    if (!Lib.isSupported()) { this.fail('HLS non supportato'); return; }
    // Niente worker: nella pagina del gioco non serve e toglie un possibile blocco.
    const hls = new Lib({ enableWorker: false, backBufferLength: 10, maxBufferLength: 20 });
    this.hls = hls;
    hls.on(Lib.Events.ERROR, (_, data) => { if (data.fatal && this.hls === hls) this.fail(data.details); });
    hls.loadSource(url);
    hls.attachMedia(this.audio);
    this.play();
  }

  private play(): void {
    this.audio.play().catch((e: Error) => {
      // AbortError: il lettore e' stato chiuso o ricollegato mentre partiva.
      if (e.name !== 'AbortError' && !this.closed) this.fail(e.name);
    });
  }

  private fail(reason: string): void {
    if (this.closed || this.retry !== undefined) return;
    console.warn(`[radio] ${this.station.nome}: ${reason}`);
    this.release();
    this.set('error');
    this.retry = setTimeout(() => {
      this.retry = undefined;
      this.connect();
    }, RETRY_MS[Math.min(this.failures++, RETRY_MS.length - 1)]);
  }

  private release(): void {
    clearTimeout(this.stall);
    const old = this.hls;
    this.hls = null;
    old?.destroy();
    this.audio.pause();
    this.audio.removeAttribute('src');
  }

  close(): void {
    this.closed = true;
    clearTimeout(this.retry);
    this.release();
    this.audio.load();
    this.gain.disconnect();
    this.input.disconnect();
    this.report(this.station.id, null);
  }
}

export class RadioEngine {
  private ctx: AudioContext | null = null;
  private master!: GainNode;
  private duck!: GainNode;
  private hiss!: GainNode;
  private analyser!: AnalyserNode;
  private stations = new Map<string, Station>();
  private readonly decks = new Map<string, Deck>();
  private mix: Mix = { own: '', duck: 1, sources: [] };
  private volume = 0.55;
  private hissOn = true;
  private seeking = false;
  private sweep: ReturnType<typeof setInterval> | undefined;

  constructor(private readonly report: Report) {}

  setStations(list: Station[]): void {
    this.stations = new Map(list.map((s) => [s.id, s]));
  }

  setPrefs(volume: number, hiss: boolean): void {
    this.volume = volume / 100;
    this.hissOn = hiss;
    this.levels();
  }

  /** true mentre si gira la manopola: si sente il fruscio fra una stazione e l'altra. */
  setSeeking(on: boolean): void {
    this.seeking = on;
    this.levels();
  }

  setMix(mix: Mix): void {
    this.mix = mix;
    if (!this.ctx && mix.sources.length === 0) return;
    const ctx = this.open();
    const now = ctx.currentTime;
    const wanted = new Map<string, Source>(mix.sources.map((s) => [s.id, s]));
    for (const [id, source] of wanted) {
      const station = this.stations.get(id);
      if (!station) continue;
      let deck = this.decks.get(id);
      if (!deck) {
        deck = new Deck(ctx, this.duck, station, (sid, state) => {
          this.report(sid, state);
          this.levels();
        });
        deck.pan.pan.value = source.pan;
        deck.filter.frequency.value = source.cutoff;
        this.decks.set(id, deck);
        this.report(id, 'loading');
      }
      deck.dropAt = 0;
      deck.gain.gain.setTargetAtTime(source.gain, now, 0.16);
      deck.pan.pan.setTargetAtTime(source.pan, now, 0.1);
      deck.filter.frequency.setTargetAtTime(source.cutoff, now, 0.14);
    }
    for (const [id, deck] of this.decks) {
      if (wanted.has(id) || deck.dropAt) continue;
      deck.gain.gain.setTargetAtTime(0, now, 0.18);
      deck.dropAt = Date.now() + LINGER_MS;
    }
    this.levels();
  }

  /** Riempie out con lo spettro (0-255) di cio' che si sente davvero. false = silenzio. */
  spectrum(out: Uint8Array<ArrayBuffer>): boolean {
    if (!this.ctx || this.decks.size === 0) return false;
    this.analyser.getByteFrequencyData(out);
    return true;
  }

  /** Solo browser: l'audio parte dopo il primo clic. */
  resume(): void {
    void this.ctx?.resume();
  }

  private levels(): void {
    if (!this.ctx) return;
    const now = this.ctx.currentTime;
    this.master.gain.setTargetAtTime(this.volume ** 1.6, now, 0.05);
    this.duck.gain.setTargetAtTime(this.mix.duck, now, this.mix.duck < 1 ? 0.08 : 0.35);
    const own = this.mix.own ? this.decks.get(this.mix.own) : undefined;
    const searching = own !== undefined && own.state === 'loading';
    this.hiss.gain.setTargetAtTime(this.hissOn && (this.seeking || searching) && this.mix.duck > 0 ? HISS : 0, now, 0.07);
  }

  private open(): AudioContext {
    if (this.ctx) return this.ctx;
    const ctx = new AudioContext({ latencyHint: 'playback', sampleRate: 48000 });
    this.ctx = ctx;
    this.master = ctx.createGain();
    this.master.gain.value = 0;
    this.duck = ctx.createGain();
    this.analyser = ctx.createAnalyser();
    this.analyser.fftSize = 256;
    this.analyser.smoothingTimeConstant = 0.78;
    this.duck.connect(this.analyser);
    this.duck.connect(this.master).connect(ctx.destination);

    const buffer = ctx.createBuffer(1, ctx.sampleRate * 2, ctx.sampleRate);
    const data = buffer.getChannelData(0);
    for (let i = 0; i < data.length; i++) data[i] = Math.random() * 2 - 1;
    const noise = ctx.createBufferSource();
    noise.buffer = buffer;
    noise.loop = true;
    const band = ctx.createBiquadFilter();
    band.type = 'bandpass';
    band.frequency.value = 2400;
    band.Q.value = 0.6;
    this.hiss = ctx.createGain();
    this.hiss.gain.value = 0;
    noise.connect(band).connect(this.hiss).connect(this.master);
    noise.start();

    this.sweep = setInterval(() => this.clean(), 1000);
    return ctx;
  }

  private clean(): void {
    for (const [id, deck] of this.decks) {
      if (!deck.dropAt || Date.now() < deck.dropAt) continue;
      deck.close();
      this.decks.delete(id);
    }
    // Nessuna radio da un po': si libera tutto, finche' non serve di nuovo.
    if (this.decks.size > 0 || !this.ctx) return;
    clearInterval(this.sweep);
    void this.ctx.close();
    this.ctx = null;
  }
}
