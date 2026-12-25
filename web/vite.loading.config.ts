import { defineConfig } from 'vite';
import { svelte, vitePreprocess } from '@sveltejs/vite-plugin-svelte';

// La schermata di caricamento e' una pagina a parte: FiveM la apre prima di qualsiasi altra risorsa.
export default defineConfig({
  root: 'loading',
  base: './',
  plugins: [svelte({ configFile: false, preprocess: vitePreprocess() })],
  build: {
    outDir: '../../server-data/resources/[nexo]/ench_loading/ui',
    emptyOutDir: true,
    target: 'chrome103',
    cssTarget: 'chrome103',
    modulePreload: { polyfill: false },
  },
});
