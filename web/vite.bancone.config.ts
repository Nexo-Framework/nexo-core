import { defineConfig } from 'vite';
import { svelte, vitePreprocess } from '@sveltejs/vite-plugin-svelte';

// Bancone della Cyber Bar: pagina a parte dentro resources/nexo_cyberbar. Si costruisce con "npm.cmd run build:bancone".
export default defineConfig({
  root: 'bancone',
  base: './',
  plugins: [svelte({ configFile: false, preprocess: vitePreprocess() })],
  build: {
    outDir: '../../server-data/resources/nexo_cyberbar/ui',
    emptyOutDir: true,
    target: 'chrome103',
    cssTarget: 'chrome103',
    modulePreload: { polyfill: false },
  },
});
