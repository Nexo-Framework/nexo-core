import { lazy, StrictMode, Suspense } from 'react';
import { createRoot } from 'react-dom/client';
import App from './App';
import { startBridge } from './bridge';
import { isEnvBrowser } from './lib/nui';

startBridge();

// Solo anteprima nel browser (npm run dev / npm run preview:build): dati finti e barra delle schermate, esclusi dalla build per il gioco.
const preview = import.meta.env.DEV || import.meta.env.MODE === 'preview';
const PreviewBar = preview ? lazy(() => import('./dev/PreviewBar').then((m) => ({ default: m.PreviewBar }))) : null;
if (preview && isEnvBrowser()) document.body.classList.add('nui-browser');

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <App />
    {PreviewBar && <Suspense fallback={null}><PreviewBar /></Suspense>}
  </StrictMode>,
);
