import { defineConfig } from 'vite';
import { svelte, vitePreprocess } from '@sveltejs/vite-plugin-svelte';

// Scheda del selettore di entita': pagina a parte dentro resources/nexo_selettore. Si costruisce con "npm.cmd run build:selettore".
export default defineConfig({
  root: 'selettore',
  base: './',
  plugins: [svelte({ configFile: false, preprocess: vitePreprocess() })],
  build: {
    outDir: '../../server-data/resources/nexo_selettore/ui',
    emptyOutDir: true,
    target: 'chrome103',
    cssTarget: 'chrome103',
    modulePreload: { polyfill: false },
  },
});
