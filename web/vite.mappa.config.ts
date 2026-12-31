import { defineConfig } from 'vite';
import { svelte, vitePreprocess } from '@sveltejs/vite-plugin-svelte';

// Mappa sul tablet: pagina a parte dentro resources/nexo_mappa. Si costruisce con "npm.cmd run build:mappa".
export default defineConfig({
  root: 'mappa',
  base: './',
  plugins: [svelte({ configFile: false, preprocess: vitePreprocess() })],
  build: {
    outDir: '../../server-data/resources/nexo_mappa/ui',
    emptyOutDir: true,
    target: 'chrome103',
    cssTarget: 'chrome103',
    modulePreload: { polyfill: false },
    chunkSizeWarningLimit: 900,
  },
});
