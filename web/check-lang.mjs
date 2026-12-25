// Controlla che ogni tr('...') dell'interfaccia abbia la sua traduzione in src/lib/en.ts, con gli stessi segnaposti.
import fs from 'node:fs';
import path from 'node:path';
import ts from 'typescript';

const js = ts.transpileModule(fs.readFileSync('src/lib/en.ts', 'utf8'), { compilerOptions: { module: ts.ModuleKind.ESNext, target: ts.ScriptTarget.ES2020 } }).outputText;
const { EN } = await import('data:text/javascript;base64,' + Buffer.from(js).toString('base64'));

const files = ['src', 'loading', 'screen'].flatMap(function walk(d) {
  return fs.readdirSync(d, { withFileTypes: true }).flatMap((f) => (f.isDirectory() ? walk(path.join(d, f.name)) : /\.(tsx?|svelte)$/.test(f.name) && !/^(i18n|en)\.ts$/.test(f.name) ? [path.join(d, f.name)] : []));
});
const marks = (s) => [...new Set(s.match(/\{\d\}/g) ?? [])].sort().join();
const errors = Object.entries(EN).filter(([k, v]) => marks(k) !== marks(v)).map(([k]) => `segnaposti diversi: ${k}`);
let n = 0;
for (const f of files)
  for (const m of fs.readFileSync(f, 'utf8').matchAll(/\btr\((?:'((?:[^'\\\n]|\\.)*)'|"((?:[^"\\\n]|\\.)*)")/g)) {
    const key = (m[1] ?? m[2]).replace(/\\(.)/g, '$1');
    n++;
    if (!(key in EN)) errors.push(`${f}: manca in en.ts: ${key}`);
  }
if (n < 500) errors.push(`solo ${n} testi trovati: il controllo non sta leggendo i file giusti`);
if (errors.length) { console.error(errors.join('\n')); process.exit(1); }
console.log(`lingua: ${n} testi dell'interfaccia tradotti in inglese`);
