import { defineConfig } from 'vite';
import { svelte, vitePreprocess } from '@sveltejs/vite-plugin-svelte';

// Schermi e loghi animati della Cyber Bar: pagina a parte dentro resources/nexo_cyber/ui/animati. Si costruisce con "npm.cmd run build:schermi".
export default defineConfig({
  root: 'schermi',
  base: './',
  plugins: [svelte({ configFile: false, preprocess: vitePreprocess() })],
  build: {
    outDir: '../../server-data/resources/nexo_cyber/ui/animati',
    emptyOutDir: true,
    assetsInlineLimit: 0,
    target: 'chrome103',
    cssTarget: 'chrome103',
    modulePreload: { polyfill: false },
  },
});
