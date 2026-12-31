<script lang="ts">
  // Uno schermo: una tela ferma finche' il gioco non dice che qualcuno la sta guardando (passo = millisecondi tra un disegno e l'altro, 0 = ferma).
  import { onMount } from 'svelte';
  import type { Posto } from './atlante';
  import type { Quadro } from './comune';
  import { LOGHI } from './loghi';
  import { VOCI, titolo } from './scene';

  let { posto, passo, en, logo, fermo }: { posto: Posto; passo: number; en: boolean; logo: HTMLImageElement; fermo: number | null } = $props();
  let tela: HTMLCanvasElement;
  let q: Quadro | undefined = $state.raw();

  function disegna(t: number) {
    if (!q) return;
    q.t = t; q.en = en;
    q.c.save();
    const v = VOCI[posto.id];
    if (v) { v.scena(q); q.c.restore(); q.c.save(); titolo(q, v); } else LOGHI[posto.id](q);
    q.c.restore();
  }

  onMount(() => {
    const nuovo: Quadro = { c: tela.getContext('2d', { alpha: false })!, W: posto.w, H: posto.h, t: 0, en, logo };
    if (VOCI[posto.id]?.foto) {
      nuovo.foto = new Image();
      nuovo.foto.onload = () => (q = nuovo);
      nuovo.foto.onerror = () => (q = nuovo); // senza foto la scena si vede lo stesso
      nuovo.foto.src = `./foto/${posto.id}.jpg`;
    } else q = nuovo;
  });

  // Ogni schermo parte da un punto diverso del suo giro.
  const scarto = $derived(posto.x * 0.0031 + posto.y * 0.0047);
  $effect(() => {
    if (!q) return;
    if (fermo !== null) { disegna(fermo); return; }
    const ogni = passo;
    if (!ogni) { disegna(performance.now() / 1000 + scarto); return; }
    let ultimo = 0, giro = requestAnimationFrame(function via(ora) {
      giro = requestAnimationFrame(via);
      if (ora - ultimo < ogni - 4) return;
      ultimo = ora;
      disegna(ora / 1000 + scarto);
    });
    return () => cancelAnimationFrame(giro);
  });
</script>

<canvas bind:this={tela} width={posto.w} height={posto.h} style:left="{posto.x}px" style:top="{posto.y}px"></canvas>

<style>
  canvas { position: absolute; display: block; }
</style>
