<script lang="ts">
  // La scheda di Nexo Target. I messaggi li manda resources/nexo_target/client.lua; i testi arrivano gia' tradotti da chi registra il punto.
  import { onMount } from 'svelte';

  interface Card { chiave: string; testo: string; sotto: string; colore: string; tieni: number; tasto: string }

  let card = $state<Card | null>(null);
  let aperta = $state(false);
  let sinistra = $state(false);
  let tieni = $state(0); // ms di pressione richiesti mentre si tiene il tasto, 0 = non premuto
  let fatto = $state(false);
  let ancora: HTMLDivElement;

  // La scheda insegue il pallino con un filo di ritardo: il movimento resta morbido.
  let qui = { x: 0.5, y: 0.5 };
  let meta = { x: 0.5, y: 0.5 };
  let anima = 0;
  let spegni = 0;

  // Lettera scura sui colori chiari, bianca sugli altri.
  const chiaro = (c: string) => {
    const n = parseInt(c.slice(1), 16);
    return (0.299 * (n >> 16) + 0.587 * ((n >> 8) & 255) + 0.114 * (n & 255)) > 135;
  };
  const STRATI = [0, 1, 2, 3, 4, 5, 6];

  const posa = () => { ancora.style.transform = `translate3d(${(qui.x * innerWidth).toFixed(1)}px, ${(qui.y * innerHeight).toFixed(1)}px, 0)`; };
  function segui() {
    qui.x += (meta.x - qui.x) * 0.45;
    qui.y += (meta.y - qui.y) * 0.45;
    const fermo = Math.abs(meta.x - qui.x) < 0.0003 && Math.abs(meta.y - qui.y) < 0.0003;
    if (fermo) qui = { ...meta };
    posa();
    anima = aperta && !fermo ? requestAnimationFrame(segui) : 0;
  }
  function vai(x: number, y: number) {
    meta = { x, y };
    if (x > 0.7) sinistra = true;
    else if (x < 0.62) sinistra = false;
    if (!anima) anima = requestAnimationFrame(segui);
  }

  onMount(() => {
    const ascolta = (e: MessageEvent) => {
      const m = e.data;
      if (!m || typeof m !== 'object') return;
      if (m.a === 'apri') {
        clearTimeout(spegni);
        const nuova = !aperta || card?.chiave !== m.chiave;
        card = { chiave: m.chiave, testo: m.testo, sotto: m.sotto, colore: m.colore, tieni: m.tieni, tasto: m.tasto };
        aperta = true;
        if (nuova) { tieni = 0; fatto = false; sinistra = m.x > 0.66; qui = { x: m.x, y: m.y }; posa(); }
        vai(m.x, m.y);
      } else if (m.a === 'pos') vai(m.x, m.y);
      else if (m.a === 'chiudi') {
        aperta = false;
        tieni = 0;
        clearTimeout(spegni);
        spegni = window.setTimeout(() => { card = null; fatto = false; }, 160);
      } else if (m.a === 'tieni') { fatto = false; tieni = m.ms; }
      else if (m.a === 'lascia') tieni = 0;
      else if (m.a === 'fatto') { tieni = 0; fatto = true; setTimeout(() => (fatto = false), 420); }
    };
    addEventListener('message', ascolta);
    const risorsa = (window as unknown as { GetParentResourceName?: () => string }).GetParentResourceName?.();
    if (risorsa) void fetch(`https://${risorsa}/pronta`, { method: 'POST', body: '{}' }).catch(() => {});
    return () => removeEventListener('message', ascolta);
  });
</script>

<div class="ancora" bind:this={ancora}>
  {#if card}
    {#key card.chiave}
      <div class={["scheda", { aperta, sinistra, fatto }]} style:--colore={card.colore}>
        <span class="filo"></span>
        <div class="corpo">
          {#if card.tasto}
            <div class={["tasto", { giu: tieni > 0 || fatto, lungo: card.tasto !== 'pad' && card.tasto.length > 2 }]}>
              {#if card.tieni > 0}
                <svg class="giro" viewBox="0 0 52 52" aria-hidden="true">
                  <rect x="2" y="2" width="48" height="48" rx="13" pathLength="100" class="fondo" />
                  <rect x="2" y="2" width="48" height="48" rx="13" pathLength="100" class={["pieno", { corre: tieni > 0 }]} style:--ms="{tieni}ms" />
                </svg>
              {/if}
              <div class={["cubo", { scuro: chiaro(card.colore) }]}>
                {#each STRATI as z (z)}<i style:--z={z}></i>{/each}
                <b>
                {#if card.tasto === 'pad'}
                  <svg viewBox="0 0 24 24" class="croce" aria-hidden="true">
                    <path d="M9 2h6v7h7v6h-7v7H9v-7H2V9h7z" />
                    <path class="destra" d="M15 9h7v6h-7l-3-3z" />
                  </svg>
                {:else}{card.tasto}{/if}
                </b>
              </div>
            </div>
          {/if}
          <div class="testi">
            {#if card.sotto}<small>{card.sotto}</small>{/if}
            <strong>{card.testo}</strong>
          </div>
        </div>
      </div>
    {/key}
  {/if}
</div>

<style>
  @font-face { font-family: 'Chakra Petch'; font-weight: 600; font-display: block; src: url('../node_modules/@fontsource/chakra-petch/files/chakra-petch-latin-600-normal.woff2') format('woff2'); }
  @font-face { font-family: 'Chakra Petch'; font-weight: 700; font-display: block; src: url('../node_modules/@fontsource/chakra-petch/files/chakra-petch-latin-700-normal.woff2') format('woff2'); }

  :global(html), :global(body) { margin: 0; height: 100%; overflow: hidden; background: transparent; user-select: none; }

  .ancora { position: fixed; left: 0; top: 0; font-size: calc(100vh / 1080 * 16); font-family: 'Chakra Petch', sans-serif; color: #fff; will-change: transform; }

  .scheda { position: absolute; left: 2em; top: 0; display: flex; align-items: center; transform: translateY(-50%); opacity: 0; transition: opacity 0.14s ease-in; }
  .scheda.sinistra { left: auto; right: 2em; flex-direction: row-reverse; }
  .scheda.aperta { opacity: 1; }

  /* il filo parte dal pallino e la scheda si apre dalla sua parte */
  .filo { width: 1.5em; height: 2px; background: var(--colore); box-shadow: 0 0 0.6em var(--colore); transform-origin: left; animation: filo 0.14s ease-out both; }
  .sinistra .filo { transform-origin: right; }

  .corpo {
    position: relative; display: flex; align-items: center; gap: 0.85em; padding: 0.6em 1.25em 0.6em 0.65em; white-space: nowrap;
    background: linear-gradient(100deg, rgba(8, 12, 20, 0.94), rgba(8, 12, 20, 0.8));
    border-left: 3px solid var(--colore);
    clip-path: polygon(0 0, calc(100% - 0.8em) 0, 100% 0.8em, 100% 100%, 0 100%);
    animation: apre 0.24s cubic-bezier(0.2, 0.9, 0.25, 1) 0.07s both;
  }
  .sinistra .corpo { border-left: 0; border-right: 3px solid var(--colore); clip-path: polygon(0.8em 0, 100% 0, 100% 100%, 0 100%, 0 0.8em); }
  .corpo::before { content: ''; position: absolute; inset: 0; background: var(--colore); opacity: 0.11; }
  .corpo::after { content: ''; position: absolute; inset: 0; background: var(--colore); opacity: 0; }
  .fatto .corpo::after { animation: lampo 0.4s ease-out; }

  /* tasto 3D: sette strati uno dietro l'altro fanno lo spessore, la faccia davanti porta la lettera */
  .tasto { position: relative; display: grid; place-items: center; min-width: 2.9em; height: 2.9em; perspective: 9em; }
  .cubo { position: relative; min-width: 1.95em; height: 1.95em; transform-style: preserve-3d; animation: dondola 3.4s ease-in-out infinite; --inchiostro: #fff; --rilievo: rgba(0, 0, 0, 0.45); }
  .cubo.scuro { --inchiostro: #0b0f17; --rilievo: rgba(255, 255, 255, 0.45); }
  .cubo i, .cubo b { position: absolute; inset: 0; border-radius: 0.42em; background-color: var(--colore); }
  .cubo i { transform: translateZ(calc(var(--z) * 0.11em - 0.55em)); background-image: linear-gradient(rgba(0, 0, 0, 0.3), rgba(0, 0, 0, 0.48)); transition: transform 0.09s; }
  .cubo b {
    position: relative; display: grid; place-items: center; box-sizing: border-box; min-width: 100%; height: 100%; padding: 0 0.3em; transform: translateZ(0.24em);
    font-size: 1.22em; font-weight: 700; color: var(--inchiostro); text-shadow: 0 0.06em 0 var(--rilievo);
    background-image: linear-gradient(145deg, rgba(255, 255, 255, 0.5), rgba(255, 255, 255, 0.06) 42%, rgba(0, 0, 0, 0.2));
    box-shadow: inset 0 0 0 1px rgba(255, 255, 255, 0.35), 0 0 1em -0.2em var(--colore); transition: transform 0.09s;
  }
  .tasto.lungo b { font-size: 0.8em; }
  .tasto.giu .cubo { animation-play-state: paused; }
  .tasto.giu .cubo b { transform: translateZ(-0.3em) scale(0.96); }
  .tasto.giu .cubo i { transform: translateZ(calc(var(--z) * 0.03em - 0.5em)); }
  .croce { width: 1.2em; height: 1.2em; fill: var(--inchiostro); fill-opacity: 0.35; }
  .croce .destra { fill-opacity: 1; }

  .giro { position: absolute; width: 2.9em; height: 2.9em; fill: none; stroke-width: 3; }
  .fondo { stroke: rgba(255, 255, 255, 0.16); }
  .pieno { stroke: var(--colore); stroke-dasharray: 100; stroke-dashoffset: 100; transition: stroke-dashoffset 0.15s ease-out; }
  .pieno.corre { stroke-dashoffset: 0; transition: stroke-dashoffset var(--ms) linear; }
  .lungo .giro { display: none; }

  .testi { position: relative; display: flex; flex-direction: column; gap: 0.1em; animation: testi 0.2s ease-out 0.14s both; }
  small { font-size: 0.78em; font-weight: 600; letter-spacing: 0.09em; text-transform: uppercase; color: var(--colore); }
  strong { font-size: 1.18em; font-weight: 700; line-height: 1.15; }
  .testi:only-child { padding: 0.35em 0 0.35em 0.5em; }

  @keyframes dondola {
    0%, 100% { transform: rotateX(16deg) rotateY(-30deg); }
    50% { transform: rotateX(8deg) rotateY(30deg); }
  }
  @keyframes filo { from { transform: scaleX(0); } }
  @keyframes apre { from { opacity: 0; transform: translateX(-0.7em) scaleX(0.75); } }
  .sinistra .corpo { transform-origin: right; }
  .corpo { transform-origin: left; }
  @keyframes testi { from { opacity: 0; transform: translateX(-0.5em); } }
  @keyframes lampo { from { opacity: 0.55; } to { opacity: 0; } }
</style>
