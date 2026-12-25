/** Animazioni in sequenza con la Web Animations API del browser (Chromium 103): nessuna libreria esterna. */

/** Curve usate da NEXO. */
export const EASE = {
  in: 'cubic-bezier(0.55, 0.085, 0.68, 0.53)',
  strongIn: 'cubic-bezier(0.895, 0.03, 0.685, 0.22)',
  soft: 'cubic-bezier(0.215, 0.61, 0.355, 1)',
  out: 'cubic-bezier(0.165, 0.84, 0.44, 1)',
  strongOut: 'cubic-bezier(0.23, 1, 0.32, 1)',
  back: 'cubic-bezier(0.175, 0.885, 0.32, 1.275)',
};

export const random = (min: number, max: number) => min + Math.random() * (max - min);

/** Rimbalzo finale, da 0 a 1. */
function bounce(t: number) {
  const n = 7.5625;
  if (t < 1 / 2.75) return n * t * t;
  if (t < 2 / 2.75) return n * (t -= 1.5 / 2.75) * t + 0.75;
  if (t < 2.5 / 2.75) return n * (t -= 2.25 / 2.75) * t + 0.9375;
  return n * (t -= 2.625 / 2.75) * t + 0.984375;
}

/** Fotogrammi di un rimbalzo: "at" riceve quanto manca all'arrivo (1 = partenza, 0 = arrivo). */
export function bounceFrames(at: (left: number) => Keyframe, steps = 24): Keyframe[] {
  return Array.from({ length: steps + 1 }, (_, i) => ({ ...at(1 - bounce(i / steps)), easing: 'linear' }));
}

type Step = { at?: number; duration: number; ease?: string; stagger?: number };

/** Sequenza di animazioni sotto un elemento; tempi in secondi dall'inizio. */
export class Sequence {
  /** Fine dell'ultima animazione aggiunta, in secondi. */
  end = 0;
  private readonly running: Animation[] = [];
  private timer = 0;
  private frame = 0;

  constructor(private readonly root: HTMLElement) {}

  /**
   * Anima gli elementi che corrispondono al selettore. enter = lo stato di partenza vale gia' prima dell'inizio;
   * senza, l'elemento resta com'e' finche' non tocca a lui (serve quando un elemento ha piu' animazioni in fila).
   */
  play(selector: string, frames: Keyframe[] | (() => Keyframe[]), { at = 0, duration, ease = 'linear', stagger = 0 }: Step, enter = true) {
    this.root.querySelectorAll<HTMLElement>(selector).forEach((el, i) => {
      const delay = at + i * stagger;
      this.running.push(el.animate(typeof frames === 'function' ? frames() : frames, { delay: delay * 1000, duration: duration * 1000, easing: ease, fill: enter ? 'both' : 'forwards' }));
      this.end = Math.max(this.end, delay + duration);
    });
    return this;
  }

  /** Conta da 0 a 1 rallentando verso la fine. */
  count(at: number, duration: number, draw: (part: number) => void) {
    this.end = Math.max(this.end, at + duration);
    const start = performance.now() + at * 1000;
    const step = (now: number) => {
      const t = Math.min(1, Math.max(0, (now - start) / (duration * 1000)));
      draw(1 - (1 - t) ** 3);
      if (t < 1) this.frame = requestAnimationFrame(step);
    };
    this.frame = requestAnimationFrame(step);
    return this;
  }

  /** Cosa fare quando tutto e' finito. */
  done(call: () => void) {
    this.timer = window.setTimeout(call, this.end * 1000);
    return this;
  }

  stop() {
    window.clearTimeout(this.timer);
    cancelAnimationFrame(this.frame);
    this.running.forEach((a) => a.cancel());
  }
}
