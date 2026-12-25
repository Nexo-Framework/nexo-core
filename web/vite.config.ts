import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';
import { svelte, vitePreprocess } from '@sveltejs/vite-plugin-svelte';
import tailwindcss from '@tailwindcss/vite';

// chrome103 = il Chromium di FiveM Legacy prima del passaggio al 144: cosi' funziona con entrambi.
export default defineConfig(({ mode }) => ({
  base: './',
  assetsInclude: ['**/*.riv'],
  plugins: [react(), svelte({ preprocess: vitePreprocess() }), tailwindcss()],
  build: {
    outDir: mode === 'preview' ? '../preview' : '../server-data/resources/[nexo]/ench_nui/ui',
    emptyOutDir: true,
    target: 'chrome103',
    cssTarget: 'chrome103',
    cssCodeSplit: false,
    modulePreload: { polyfill: false },
  },
  server: { port: 5173 },
}));
