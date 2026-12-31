import { defineConfig } from 'vite';
import { svelte, vitePreprocess } from '@sveltejs/vite-plugin-svelte';

// Scheda di Nexo Target: pagina a parte dentro resources/nexo_target. Si costruisce con "npm.cmd run build:target".
export default defineConfig({
  root: 'target',
  base: './',
  plugins: [svelte({ configFile: false, preprocess: vitePreprocess() })],
  build: {
    outDir: '../../server-data/resources/nexo_target/ui',
    emptyOutDir: true,
    target: 'chrome103',
    cssTarget: 'chrome103',
    modulePreload: { polyfill: false },
  },
});
