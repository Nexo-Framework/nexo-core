<script lang="ts">
  // Schermata di caricamento. Il nome NEXO e' anche la barra: si riempie da sinistra a destra.
  // Tutto CSS e testo, niente video né immagini: deve pesare zero mentre il PC carica il gioco.
  import { fade } from 'svelte/transition';
  import { tr } from '../src/lib/i18n';

  /** Nel browser, senza FiveM, l'avanzamento e' finto. */
  let { demo = false }: { demo?: boolean } = $props();

  const KEYS = [['F1', tr('Guida')], ['F5', tr('Modalità')], ['F4', 'RP'], ['F3', tr('Telefono')], ['TAB', tr('Inventario')], ['T', 'Chat']];
  const TIPS = [
    tr('Nel Gungame il coltello ruba un livello a chi elimini.'),
    tr('Nel Drift i punti si moltiplicano se non interrompi la derapata.'),
    tr('In Gang War le zone danno punti finché le tieni.'),
    tr('Soldi e oggetti restano al personaggio con cui li hai presi.'),
    tr('Ogni eliminazione dà esperienza: a ogni livello ricevi soldi.'),
    tr('Nel Full RP, se muori, perdi le armi e metà dei contanti.'),
    tr('Nel Duello basta entrare in coda: la partita parte da sola.'),
  ];

  // Logo 3D: si spegne da ench_loading/ui/config.js. Se la scheda video non lo regge, resta solo la scritta grande.
  const with3d = (window as { NEXO?: { logo3d?: boolean } }).NEXO?.logo3d !== false;
  let logo: HTMLCanvasElement | undefined = $state();

  let progress = $state(0);
  let step = $state(tr('Collegamento al server'));
  let tip = $state(0);
  let seconds = $state(0);

  // La percentuale di FiveM (loadProgress) segue i tempi registrati su un altro PC e puo' restare ferma quasi per tutto il
  // caricamento. Qui si contano le fasi vere; le fette vengono dai tempi letti nei log (la piu' lunga e' la fine di INIT_SESSION).
  const STAGE = {
    start: [0, 0.06], before: [0.06, 0.1], map: [0.1, 0.36], after: [0.36, 0.4],
    session1: [0.4, 0.44], session2: [0.44, 0.48], session3: [0.48, 0.88], last: [0.88, 0.99],
  };
  let stage: keyof typeof STAGE = 'start';
  let files = 0;
  let fileCount = 1;
  let calls = 1;
  let floor = 0;

  function enter(next: keyof typeof STAGE, text: string) {
    if (STAGE[next][0] < STAGE[stage][0]) return; // mai indietro
    stage = next;
    step = text;
    floor = Math.max(floor, STAGE[next][0]);
  }
  /** Quanta parte della fase e' fatta, da 0 a 1. */
  function done(part: number) {
    const [a, b] = STAGE[stage];
    floor = Math.max(floor, a + (b - a) * Math.min(1, Math.max(0, part || 0)));
  }

  function onMessage({ data }: MessageEvent) {
    switch (data?.eventName) {
      case 'startInitFunction':
        if (data.type === 'INIT_BEFORE_MAP_LOADED') enter('before', tr('Preparo il gioco'));
        else if (data.type === 'INIT_AFTER_MAP_LOADED') enter('after', tr('Preparo la città'));
        else if (data.type === 'INIT_SESSION') enter('session1', tr('Preparo la partita'));
        break;
      case 'startInitFunctionOrder':
        calls = Math.max(1, Number(data.count) || 1);
        if (data.type === 'INIT_SESSION' && data.order === 2) enter('session2', tr('Preparo la partita'));
        else if (data.type === 'INIT_SESSION' && data.order === 3) enter('session3', tr('Carico auto, vestiti e oggetti: è la parte più lunga'));
        break;
      case 'initFunctionInvoking':
        if (stage !== 'map' && stage !== 'last') done((Number(data.idx) - 1) / calls);
        break;
      case 'startDataFileEntries':
        fileCount = Math.max(1, Number(data.count) || 1);
        enter('map', tr('Carico la mappa'));
        break;
      case 'onDataFileEntry':
        if (stage === 'map') done(++files / fileCount);
        break;
      case 'loadProgress': // l'unico valore sicuro e' 1: il gioco e' pronto, mancano gli script e la stanza dei personaggi
        if (Number(data.loadFraction) >= 1) enter('last', tr('Preparo il tuo personaggio'));
        break;
      case 'endInitFunction':
        if (data.type === 'INIT_SESSION') enter('last', tr('Preparo il tuo personaggio'));
        break;
    }
  }

  $effect(() => {
    const canvas = logo;
    if (!canvas) return;
    let stop: (() => void) | undefined;
    let gone = false;
    import('./logo3d').then((m) => { if (!gone) stop = m.start(canvas); }).catch(() => canvas.remove());
    return () => { gone = true; stop?.(); };
  });

  $effect(() => {
    const timers = [setInterval(() => (tip = (tip + 1) % TIPS.length), 7000)];
    timers.push(setInterval(() => seconds++, 1000));
    // Tra un avviso e l'altro del gioco la barra avanza piano verso la fine della fase, senza superarla.
    if (!demo) timers.push(setInterval(() => {
      const now = Math.max(progress, floor);
      progress = now + Math.max(0, STAGE[stage][1] - now) * 0.012;
    }, 200));
    if (demo) timers.push(setInterval(() => {
      const next = progress >= 1 ? 0 : Math.min(1, progress + 0.012);
      progress = next;
      step = next < 0.1 ? tr('Collegamento al server') : next < 0.36 ? tr('Carico la mappa') : next < 0.88 ? tr('Carico auto, vestiti e oggetti: è la parte più lunga') : tr('Preparo il tuo personaggio');
    }, 120));
    return () => timers.forEach(clearInterval);
  });
</script>

<svelte:window onmessage={onMessage} />

<main>
  {#if with3d}<canvas class="logo" bind:this={logo} aria-hidden="true"></canvas>{/if}
  <div class="word" role="progressbar" aria-label={tr('Caricamento')} aria-valuenow={Math.round(progress * 100)} aria-valuemin="0" aria-valuemax="100">
    <span class="empty">NEXO</span>
    <span class="full" aria-hidden="true" style:clip-path={`inset(-10% ${(1 - progress) * 100}% -10% 0)`}>NEXO</span>
  </div>

  <p class="legacy">Legacy</p>

  <div class="status">
    <span>{step}</span>
    <span class="num">{Math.round(progress * 100)}%</span>
  </div>

  <p class="time">
    {seconds < 60 ? tr('{0} secondi. Di solito serve circa un minuto.', seconds) : tr('{0} min {1} s. Il gioco sta ancora caricando: su un PC lento o dopo un aggiornamento ci vuole di più.', Math.floor(seconds / 60), seconds % 60)}
  </p>

  <footer>
    <div class="tip">
      {#key tip}
        <p in:fade={{ duration: 400 }}>{TIPS[tip]}</p>
      {/key}
    </div>
    <ul>
      {#each KEYS as [key, label] (key)}
        <li><kbd>{key}</kbd>{label}</li>
      {/each}
    </ul>
  </footer>
</main>

<style>
  @font-face {
    font-family: "Inter Variable";
    font-weight: 100 900;
    src: url("../node_modules/@fontsource-variable/inter/files/inter-latin-wght-normal.woff2") format("woff2-variations");
  }
  :global(html, body) { margin: 0; height: 100%; overflow: hidden; background: #080c14; }
  main {
    box-sizing: border-box;
    height: 100vh;
    padding: 5vh 5vw;
    display: flex;
    flex-direction: column;
    color: #eef4fb;
    font-family: "Inter Variable", system-ui, sans-serif;
    background: radial-gradient(ellipse at 78% 12%, rgb(56 189 248 / 0.16), transparent 46%), linear-gradient(180deg, #080c14 0%, #0b1322 62%, #10203a 100%);
    user-select: none;
  }
  .logo { position: absolute; top: 2.5vh; right: 3vw; width: min(27vw, 46vh); aspect-ratio: 16 / 9; }
  .word {
    position: relative;
    width: fit-content;
    margin: auto 0 0 -0.045em;
    font-size: min(25vw, 47vh);
    font-weight: 850;
    line-height: 0.82;
    letter-spacing: -0.055em;
  }
  .empty { color: #16233a; }
  .full { position: absolute; inset: 0; color: #38bdf8; transition: clip-path 300ms linear; }
  .legacy { margin-top: 2.2vh; font-size: max(22px, 2.6vw); font-weight: 600; letter-spacing: 0.42em; text-transform: uppercase; color: #38bdf8; }
  .status { display: flex; justify-content: space-between; margin-top: 3.2vh; font-size: max(16px, 1.35vw); font-weight: 600; }
  .time { margin-top: 8px; font-size: max(13px, 0.95vw); font-variant-numeric: tabular-nums; color: #b3c0d2; }
  .num { font-variant-numeric: tabular-nums; color: #38bdf8; }
  footer {
    display: flex;
    justify-content: space-between;
    align-items: center;
    gap: 40px;
    margin-top: auto;
    font-size: max(14px, 1.05vw);
    color: #b3c0d2;
  }
  .tip { min-height: 1.5em; }
  p { margin: 0; line-height: 1.5; }
  ul { display: flex; flex-shrink: 0; gap: 22px; margin: 0; padding: 0; list-style: none; }
  li { display: flex; align-items: center; gap: 8px; }
  kbd { padding: 3px 8px; border: 1px solid #3a4a66; border-radius: 6px; font: 600 0.85em "Inter Variable", system-ui, sans-serif; color: #eef4fb; }
  @media (max-width: 760px) { footer { flex-direction: column; align-items: flex-start; gap: 18px; } ul { flex-wrap: wrap; } }
  @media (prefers-reduced-motion: reduce) { .full { transition: none; } }
</style>
