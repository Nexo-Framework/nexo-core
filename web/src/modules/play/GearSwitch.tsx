import { useEffect } from 'react';
import { sendGear, useGearbox, type GearId } from '../../lib/gearbox';
import { tr } from '../../lib/i18n';
import './play.css';

/** Cambio automatico o manuale e pulsante della frizione: nel menu F6 di Moto Sprint e nelle guide F1 di Drift e moto. */
export function GearSwitch({ id, className = '' }: { id: GearId; className?: string }) {
  const { manual, clutch } = useGearbox((s) => s[id]);
  useEffect(() => sendGear(id, 'leggi'), [id]);
  return (
    <div className={`ipw-level ${className}`} role="group" aria-label={tr('Cambio marce')}>
      <span>{tr('Cambio')}</span>
      <button type="button" aria-pressed={!manual} className={manual ? '' : 'is-on'} onClick={() => manual && sendGear(id, 'manuale')}>{tr('Automatico')}</button>
      <button type="button" aria-pressed={manual} className={manual ? 'is-on' : ''} onClick={() => manual || sendGear(id, 'manuale')}>{tr('Manuale')}</button>
      {manual && <button type="button" role="switch" aria-checked={clutch} className={clutch ? 'is-on' : ''} onClick={() => sendGear(id, 'frizione')}>{clutch ? tr('Frizione: sì') : tr('Frizione: no')}</button>}
    </div>
  );
}
