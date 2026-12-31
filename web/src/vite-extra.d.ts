declare module '*.riv?inline' { const src: string; export default src; }
declare module '*.wasm?url' { const src: string; export default src; }
declare module 'hls.js/light' { export { default } from 'hls.js'; export * from 'hls.js'; }
