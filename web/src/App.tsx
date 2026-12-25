import { lazy, Suspense, useEffect } from 'react';
import { Hud } from './modules/hud/Hud';
import { Overlay } from './modules/hud/Overlay';
import ChatSvelte from './modules/chat/Chat.svelte';
import { svelteHost } from './svelte/SvelteHost';
import type { MenuName } from './lib/types';
import { closeMenu, useUi } from './store/ui';

const Chat = svelteHost(ChatSvelte);
const Moments = lazy(() => import('./modules/hud/Moments'));

// Il codice di ogni menu si carica solo la prima volta che lo apri.
const modules: Record<Exclude<MenuName, 'chat'>, React.LazyExoticComponent<() => React.JSX.Element>> = {
  modes: lazy(() => import('./modules/modes/Modes')),
  phone: lazy(() => import('./modules/phone/Phone')),
  admin: lazy(() => import('./modules/admin/Admin')),
  inventory: lazy(() => import('./modules/inventory/Inventory')),
  characters: lazy(() => import('./modules/characters/Characters')),
  shop: lazy(() => import('./modules/shop/Shop')),
  cloth: lazy(() => import('./modules/shop/Cloth')),
  armory: lazy(() => import('./modules/shop/Armory')),
  casa: lazy(() => import('./modules/casa/Casa')),
  attivita: lazy(() => import('./modules/crim/Attivita')),
  rp: lazy(() => import('./modules/modes/Rp')),
  pause: lazy(() => import('./modules/pause/Pause.svelte').then((m) => ({ default: svelteHost(m.default) }))),
  jobs: lazy(() => import('./modules/jobs/Jobs.svelte').then((m) => ({ default: svelteHost(m.default) }))),
  guide: lazy(() => import('./modules/guide/Guide')),
  creator: lazy(() => import('./modules/characters/Creator')),
  skin: lazy(() => import('./modules/characters/Creator')),
};

export default function App() {
  const menu = useUi((s) => s.menu);
  const hudVisible = useUi((s) => s.hudVisible);

  // ESC: listener attivo solo mentre un menu e' aperto.
  useEffect(() => {
    if (!menu || menu === 'characters' || menu === 'creator' || menu === 'skin') return; // da qui si esce solo scegliendo
    const onKey = (e: KeyboardEvent) => {
      if (e.key === 'Escape' || (menu === 'inventory' && e.key === 'Tab')) {
        e.preventDefault();
        closeMenu();
      }
    };
    window.addEventListener('keydown', onKey);
    return () => window.removeEventListener('keydown', onKey);
  }, [menu]);

  const Module = menu && menu !== 'chat' ? modules[menu] : null;

  return (
    <>
      {/* Con un menu grande aperto l'HUD si dissolve (solo opacity); col telefono resta visibile. */}
      {hudVisible && (
        <div className="transition-opacity duration-200" style={{ opacity: menu && menu !== 'phone' && menu !== 'chat' ? 0 : 1 }}>
          <Hud />
          <Overlay />
          <Chat />
          <Suspense fallback={null}><Moments /></Suspense>
        </div>
      )}
      {Module && (
        <Suspense fallback={null}>
          <Module />
        </Suspense>
      )}
    </>
  );
}
