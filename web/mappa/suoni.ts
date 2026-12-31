// Suoni fatti dal codice: nessun file, nessuna licenza. | EN: synthesised sounds, no files.
let a: AudioContext | null = null;
function nota(da: number, a_: number, quando: number, dura: number, forza: number, tipo: OscillatorType = 'sine') {
  if (!a) return;
  const t = a.currentTime + quando;
  const o = a.createOscillator();
  const g = a.createGain();
  o.type = tipo;
  o.frequency.setValueAtTime(da, t);
  o.frequency.exponentialRampToValueAtTime(a_, t + dura);
  g.gain.setValueAtTime(0.0001, t);
  g.gain.exponentialRampToValueAtTime(forza, t + dura * 0.18);
  g.gain.exponentialRampToValueAtTime(0.0001, t + dura);
  o.connect(g).connect(a.destination);
  o.start(t);
  o.stop(t + dura + 0.02);
}
export function suona(quale: 'apri' | 'chiudi' | 'tocco' | 'segna') {
  try {
    a ??= new AudioContext();
    void a.resume();
    if (quale === 'apri') { nota(180, 520, 0, 0.32, 0.05, 'triangle'); nota(660, 662, 0.16, 0.22, 0.035); nota(990, 992, 0.27, 0.35, 0.03); }
    else if (quale === 'chiudi') { nota(620, 210, 0, 0.22, 0.04, 'triangle'); }
    else if (quale === 'segna') { nota(780, 1170, 0, 0.12, 0.04); nota(1170, 1172, 0.1, 0.18, 0.03); }
    else nota(1500, 1200, 0, 0.04, 0.015);
  } catch { /* senza audio la mappa funziona lo stesso */ }
}
