<script lang="ts">
  // Una pagina per tutti gli schermi del bar (?pagina=ingressi), una per i due pannelli del cabinato arcade (?pagina=arcade) e una per i loghi (?pagina=loghi). Le usa resources/nexo_cyber/animati.lua.
  import { onMount } from 'svelte';
  import { PAGINE } from './atlante';
  import Riquadro from './Riquadro.svelte';

  const chiede = new URLSearchParams(location.search);
  const nome = chiede.get('pagina') ?? 'ingressi';
  const pagina = PAGINE[nome] ?? PAGINE.ingressi;
  // ?t=3 disegna un solo fotogramma: serve per le immagini ferme e per le prove. ?tutti=1 li muove tutti.
  const fermo = chiede.has('t') ? Number(chiede.get('t')) : null;

  let en = $state(chiede.get('lingua') === 'en');
  let passi = $state.raw<Record<string, number>>(chiede.has('tutti') ? Object.fromEntries(pagina.posti.map(p => [p.id, 33])) : {});
  let logo = $state.raw<HTMLImageElement | null>(null);

  const FONT = ["800 40px 'Plus Jakarta Sans Variable'", "900 40px 'Saira Variable'", "700 40px 'Barlow Condensed'", "800 40px 'Exo 2 Variable'", "400 40px 'Russo One'", "700 40px 'Rajdhani'", "700 40px 'Teko Variable'",
    "700 40px 'IBM Plex Mono'", "700 40px 'Quantico'", "800 40px 'JetBrains Mono Variable'", "900 40px 'Orbitron Variable'", "800 40px 'Syne Variable'", "700 40px 'Chakra Petch'"];

  onMount(() => {
    const ascolta = (e: MessageEvent) => { if (e.data && typeof e.data === 'object' && e.data.passi) passi = e.data.passi; };
    addEventListener('message', ascolta);
    const img = new Image();
    img.onload = async () => {
      // I caratteri vanno caricati prima: una tela non si ridisegna da sola quando arrivano.
      await Promise.allSettled((nome === 'loghi' ? FONT.slice(-1) : FONT).map(f => document.fonts.load(f, 'ABCÀ019')));
      logo = img;
      const risorsa = (window as unknown as { GetParentResourceName?: () => string }).GetParentResourceName?.() ?? 'nexo_cyber';
      if (fermo === null) setTimeout(() => void fetch(`https://${risorsa}/animati`, { method: 'POST', body: JSON.stringify({ pagina: nome }) }).catch(() => {}), 400);
    };
    img.src = './nexo6.png';
    return () => removeEventListener('message', ascolta);
  });
</script>

{#if logo}
  {#each pagina.posti as posto (posto.id)}
    <Riquadro {posto} {en} {logo} {fermo} passo={passi[posto.id] ?? 0} />
  {/each}
{/if}

<style>
  @font-face { font-family: 'Plus Jakarta Sans Variable'; font-weight: 200 800; src: url('../node_modules/@fontsource-variable/plus-jakarta-sans/files/plus-jakarta-sans-latin-wght-normal.woff2') format('woff2'); }
  @font-face { font-family: 'Saira Variable'; font-weight: 100 900; src: url('../node_modules/@fontsource-variable/saira/files/saira-latin-wght-normal.woff2') format('woff2'); }
  @font-face { font-family: 'Exo 2 Variable'; font-weight: 100 900; src: url('../node_modules/@fontsource-variable/exo-2/files/exo-2-latin-wght-normal.woff2') format('woff2'); }
  @font-face { font-family: 'Orbitron Variable'; font-weight: 400 900; src: url('../node_modules/@fontsource-variable/orbitron/files/orbitron-latin-wght-normal.woff2') format('woff2'); }
  @font-face { font-family: 'Teko Variable'; font-weight: 300 700; src: url('../node_modules/@fontsource-variable/teko/files/teko-latin-wght-normal.woff2') format('woff2'); }
  @font-face { font-family: 'JetBrains Mono Variable'; font-weight: 100 800; src: url('../node_modules/@fontsource-variable/jetbrains-mono/files/jetbrains-mono-latin-wght-normal.woff2') format('woff2'); }
  @font-face { font-family: 'Syne Variable'; font-weight: 400 800; src: url('../node_modules/@fontsource-variable/syne/files/syne-latin-wght-normal.woff2') format('woff2'); }
  @font-face { font-family: 'Barlow Condensed'; font-weight: 700; src: url('../node_modules/@fontsource/barlow-condensed/files/barlow-condensed-latin-700-normal.woff2') format('woff2'); }
  @font-face { font-family: 'Russo One'; font-weight: 400; src: url('../node_modules/@fontsource/russo-one/files/russo-one-latin-400-normal.woff2') format('woff2'); }
  @font-face { font-family: 'Rajdhani'; font-weight: 700; src: url('../node_modules/@fontsource/rajdhani/files/rajdhani-latin-700-normal.woff2') format('woff2'); }
  @font-face { font-family: 'IBM Plex Mono'; font-weight: 700; src: url('../node_modules/@fontsource/ibm-plex-mono/files/ibm-plex-mono-latin-700-normal.woff2') format('woff2'); }
  @font-face { font-family: 'Quantico'; font-weight: 700; src: url('../node_modules/@fontsource/quantico/files/quantico-latin-700-normal.woff2') format('woff2'); }
  @font-face { font-family: 'Chakra Petch'; font-weight: 700; src: url('../node_modules/@fontsource/chakra-petch/files/chakra-petch-latin-700-normal.woff2') format('woff2'); }

  :global(html), :global(body) { margin: 0; overflow: hidden; background: #0a1022; }
</style>
