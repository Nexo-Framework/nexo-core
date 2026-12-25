import { defineConfig } from 'vite';
import { svelte, vitePreprocess } from '@sveltejs/vite-plugin-svelte';

// Pagina dei maxischermi. Va costruita dopo quella principale, che svuota la cartella ui.
export default defineConfig({
  root: 'screen',
  base: './',
  plugins: [svelte({ configFile: false, preprocess: vitePreprocess() })],
  build: {
    outDir: '../../server-data/resources/[nexo]/ench_nui/ui/screen',
    emptyOutDir: true,
    target: 'chrome103',
    cssTarget: 'chrome103',
    modulePreload: { polyfill: false },
  },
});
