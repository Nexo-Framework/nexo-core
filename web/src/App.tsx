import { lazy, Suspense, useEffect } from 'react';
import { Hud } from './modules/hud/Hud';
import { Overlay } from './modules/hud/Overlay';
import { FpsCounter } from './modules/hud/FpsCounter';
import { Aim } from './modules/aim/Aim';
import { Wheel } from './modules/aim/Wheel';
import { HandHint } from './modules/inventory/HandHint';
import ChatSvelte from './modules/chat/Chat.svelte';
import { svelteHost } from './svelte/SvelteHost';
import type { MenuName } from './lib/types';
import { usePhoto } from './store/phone';
import { NoclipHint } from './modules/admin/NoclipHint';
import { closeMenu, useUi } from './store/ui';
import { HudEditor } from './modules/hud/HudEditor';

const Chat = svelteHost(ChatSvelte);
const Moments = lazy(() => import('./modules/hud/Moments'));
const PlayHud = lazy(() => import('./modules/hud/PlayHud'));
const RadioHud = lazy(() => import('./modules/radio/RadioHud'));

// Il codice di ogni menu si carica solo la prima volta che lo apri.
const modules: Record<Exclude<MenuName, 'chat' | 'hud'>, React.LazyExoticComponent<() => React.JSX.Element>> = {
  modes: lazy(() => import('./modules/modes/Modes')),
  phone: lazy(() => import('./modules/phone/Phone')),
  admin: lazy(() => import('./modules/admin/Admin')),
  adminquick: lazy(() => import('./modules/admin/AdminQuick')),
  inventory: lazy(() => import('./modules/inventory/Inventory')),
  lab: lazy(() => import('./modules/inventory/Inventory').then((m) => ({ default: m.Lab }))),
  handedit: lazy(() => import('./modules/inventory/HandEditor')),
  characters: lazy(() => import('./modules/characters/Characters')),
  shop: lazy(() => import('./modules/shop/Shop')),
  cloth: lazy(() => import('./modules/shop/Cloth')),
  armory: lazy(() => import('./modules/shop/Armory')),
  dealer: lazy(() => import('./modules/shop/Dealer')),
  casa: lazy(() => import('./modules/casa/Casa')),
  attivita: lazy(() => import('./modules/crim/Attivita')),
  rp: lazy(() => import('./modules/modes/Rp')),
  pause: lazy(() => import('./modules/pause/Pause.svelte').then((m) => ({ default: svelteHost(m.default) }))),
  notify: lazy(() => import('./modules/notify/NotifyEditor')),
  jobs: lazy(() => import('./modules/jobs/Jobs.svelte').then((m) => ({ default: svelteHost(m.default) }))),
  guide: lazy(() => import('./modules/guide/Guide')),
  aimlab: lazy(() => import('./modules/play/AimlabMenu')),
  ipower: lazy(() => import('./modules/play/IpowerMenu')),
  pvp: lazy(() => import('./modules/play/PvpMenu')),
  pvpsquadre: lazy(() => import('./modules/play/PvpSquadreMenu')),
  motopick: lazy(() => import('./modules/play/MotoMenu')),
  gangpick: lazy(() => import('./modules/play/GangMenu')),
  radio: lazy(() => import('./modules/radio/Radio')),
  mirino: lazy(() => import('./modules/aim/Mirino')),
  creator: lazy(() => import('./modules/characters/Creator')),
  skin: lazy(() => import('./modules/characters/Creator')),
};

export default function App() {
  const menu = useUi((s) => s.menu);
  const hudVisible = useUi((s) => s.hudVisible);
  const photo = usePhoto((s) => s.on);

  // ESC: listener attivo solo mentre un menu e' aperto.
  useEffect(() => {
    if (!menu || menu === 'characters' || menu === 'creator' || menu === 'skin') return; // da qui si esce solo scegliendo
    const onKey = (e: KeyboardEvent) => {
      if (e.key === 'Escape' || ((menu === 'inventory' || menu === 'lab') && e.key === 'Tab')) {
        e.preventDefault();
        closeMenu();
      }
    };
    window.addEventListener('keydown', onKey);
    return () => window.removeEventListener('keydown', onKey);
  }, [menu]);

  const Module = menu && menu !== 'chat' && menu !== 'hud' ? modules[menu] : null;

  return (
    <>
      {/* Con un menu grande aperto l'HUD si dissolve (solo opacity); col telefono resta visibile. */}
      {(hudVisible || menu === 'hud') && (
        <div className="transition-opacity duration-200" style={{ opacity: photo || (menu && menu !== 'phone' && menu !== 'chat' && menu !== 'adminquick' && menu !== 'hud') ? 0 : 1 }}>
          <Hud />
          <Overlay />
          <Chat />
          <Suspense fallback={null}><Moments /><PlayHud /></Suspense>
        </div>
      )}
      <FpsCounter />
      <NoclipHint />
      {/* Mirino e ruota: solo mentre servono, sopra tutto il resto. */}
      <Aim />
      <Wheel />
      <HandHint />
      <Suspense fallback={null}><RadioHud /></Suspense>
      {menu === 'hud' && <HudEditor />}
      {Module && (
        <Suspense fallback={null}>
          <div data-pad-root className="contents"><Module /></div>
        </Suspense>
      )}
    </>
  );
}
