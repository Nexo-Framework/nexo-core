import './index.css';
import { EN } from './lib/en';
import { setLang } from './lib/i18n';
import { fetchNui, isEnvBrowser } from './lib/nui';

/** Il gioco risponde solo quando il client C# è partito: si riprova per una decina di secondi, poi si va avanti in italiano. */
async function askLang(): Promise<unknown> {
  if (isEnvBrowser()) return new URLSearchParams(location.search).get('lang'); // anteprima: ?lang=en
  for (const end = Date.now() + 10_000; Date.now() < end; await new Promise((r) => setTimeout(r, 250))) {
    try {
      const r = await fetchNui<{ lang?: string }>('lang', {}, 2000);
      if (r.lang) return r.lang;
    } catch { /* non ancora pronto */ }
  }
  return 'it';
}

// Prima la lingua, poi il resto: anche i testi scritti fuori dai componenti nascono già tradotti.
void askLang().then((l) => setLang(l, EN)).then(() => import('./start'));
