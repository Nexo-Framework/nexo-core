import { lazy, StrictMode, Suspense } from 'react';
import { createRoot } from 'react-dom/client';
import App from './App';
import { startBridge } from './bridge';
import { isEnvBrowser, isPhoneScreen } from './lib/nui';
import { startMusic } from './lib/music';
import { startPad } from './lib/pad';
import { joinPhoneScreen, servePhoneScreen } from './lib/phoneLink';
import { watchTheme } from './lib/theme';

watchTheme();
startBridge();
startPad();
if (isPhoneScreen) joinPhoneScreen();
else {
  servePhoneScreen();
  startMusic(); // solo nella pagina principale: lo schermo del telefono non la ripete
}

const PhoneScreen = lazy(() => import('./modules/phone/PhoneScreen'));

// Solo anteprima nel browser (npm run dev / npm run preview:build): dati finti e barra delle schermate, esclusi dalla build per il gioco.
const preview = import.meta.env.DEV || import.meta.env.MODE === 'preview';
const PreviewBar = preview ? lazy(() => import('./dev/PreviewBar').then((m) => ({ default: m.PreviewBar }))) : null;
if (preview && isEnvBrowser()) document.body.classList.add('nui-browser');

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    {isPhoneScreen ? <Suspense fallback={null}><PhoneScreen /></Suspense> : <App />}
    {PreviewBar && <Suspense fallback={null}><PreviewBar /></Suspense>}
  </StrictMode>,
);
