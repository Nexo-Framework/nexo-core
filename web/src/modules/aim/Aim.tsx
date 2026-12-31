import { useEffect } from 'react';
import { usePlay } from '../../store/play';
import { Crosshair, Reticle } from './Crosshair';
import { BASE, tellGame, useProfile } from './profile';

/** Mirino a schermo e ottica dei fucili di precisione. Il gioco dice quando mostrarli. */
export function Aim() {
  const aim = usePlay((s) => s.aim);
  const p = useProfile();
  useEffect(tellGame, []);
  if (aim.scope && p.reticle !== 'gioco') {
    return (
      <svg aria-hidden className="pointer-events-none fixed left-1/2 top-1/2 h-[100vh] w-[100vw] -translate-x-1/2 -translate-y-1/2" viewBox="0 0 200 200" preserveAspectRatio="xMidYMid meet">
        <Reticle id={p.reticle} />
        {/* tubo dell'ottica: tutto nero fuori dal cerchio */}
        <circle cx="100" cy="100" r="295" fill="none" stroke="#000" strokeWidth="400" />
        <circle cx="100" cy="100" r="94" fill="none" stroke="#000" strokeOpacity="0.55" strokeWidth="3" />
      </svg>
    );
  }
  // Mirino personale spento: il gioco chiede quello semplice solo dove GTA non disegna il suo (visuale di sporgenza).
  return aim.show ? <div className="pointer-events-none fixed inset-0"><Crosshair p={p.on ? p : BASE} spread={aim.spread} enemy={aim.enemy} /></div> : null;
}
