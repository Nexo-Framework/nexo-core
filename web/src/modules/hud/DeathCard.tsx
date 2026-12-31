import { Crosshair, Ruler, Skull } from 'lucide-react';
import { tr } from '../../lib/i18n';
import { TEAM } from '../../lib/teams';
import type { DeathCam } from '../../store/ui';
import './deathcard.css';

/** Cam di morte della Gang War: chi ti ha eliminato, con che arma, da quanto lontano e quanto manca al ritorno. */
export function DeathCard({ card }: { card: DeathCam }) {
  const color = TEAM[card.team] ?? 'var(--accent-primary)';
  return (
      <section className="deathcam" style={{ '--team': color } as React.CSSProperties} role="status">
        <span className="deathcam-top"><Skull size={16} />{card.by ? tr('Eliminato da') : tr('Eliminato')}</span>
        {card.by && <strong className="deathcam-name">{card.by}</strong>}
        {(card.weapon || card.by) && (
          <div className="deathcam-how">
            {card.weapon && <span><Crosshair size={16} />{card.weapon}</span>}
            {card.by && <span><Ruler size={16} />{tr('{0} metri', card.meters)}</span>}
            {card.head && <span className="is-head"><Skull size={16} />{tr('Colpo alla testa')}</span>}
          </div>
        )}
        <div className="deathcam-time"><i style={{ animationDuration: `${card.ms}ms` }} /></div>
        <small>{tr('Stai per tornare in gioco')}</small>
      </section>
  );
}
