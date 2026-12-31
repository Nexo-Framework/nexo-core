import { Flag, Skull, Swords, Users, type LucideIcon } from 'lucide-react';
import type { CSSProperties } from 'react';
import { tr } from '../../lib/i18n';
import { toMod } from '../../lib/nui';
import { TEAM } from '../../lib/teams';
import { uiSound } from '../../lib/uiSounds';
import { closeMenu, useUi } from '../../store/ui';
import { Hub } from '../modes/Hub';
import './play.css';

const ICONS: LucideIcon[] = [Skull, Swords, Flag];

/** Scelta della banda nella Gang War (menu "gangpick"). Si apre da solo all'ingresso; con F6 si cambia quando si vuole. */
export default function GangMenu() {
  const data = useUi((s) => s.gangPick);
  const choose = (id: number) => { uiSound.select(); if (id === data?.mine) closeMenu(); else void toMod('gangwar', 'pick', String(id)); };
  const teams = data?.teams ?? [];
  return (
    <Hub className="ipw-shell" title={<>{tr('Scegli')} <em>{tr('la tua gang')}</em></>} sub={tr('Parti dalla tua zona con tre uomini e tre auto pronte. Con F6 cambi gang quando vuoi.')}>
      <div className="ipw-grid moto-grid">
        {teams.map((t) => {
          const Icon = ICONS[t.id] ?? Flag;
          const active = data?.mine === t.id;
          return (
            <button key={t.id} type="button" onMouseEnter={uiSound.hover} onClick={() => choose(t.id)} style={{ '--accent': TEAM[t.id] } as CSSProperties} className={`hub-card ${active ? 'is-active' : ''}`}>
              <span className="hub-card__in ipw-card">
                <span className="ipw-top"><Icon size={34} /> <b className="inline-flex items-center gap-1.5"><Users size={14} /> {t.players === 1 ? tr('1 giocatore') : tr('{0} giocatori', t.players)}</b></span>
                <strong>{t.name}</strong>
                <span className="ipw-text">{tr('La zona è {0}, difesa da dieci {1}.', t.zone, t.npc)}</span>
                <span className="ipw-win">{t.points === 1 ? tr('1 punto') : tr('{0} punti', t.points)} · {t.zones === 1 ? tr('1 zona') : tr('{0} zone', t.zones)}</span>
                <span className="hub-play">{active ? tr('Resta qui') : tr('Scegli')}</span>
              </span>
            </button>
          );
        })}
        {teams.length === 0 && <p className="hub-empty">{tr('Attendi un attimo...')}</p>}
      </div>
      <footer className="ipw-foot">
        <span>{tr('Se cambi gang riparti dalla sua zona, con uomini nuovi.')}</span>
        <span><kbd>F6</kbd> {tr('questo menu')} <kbd>F5</kbd> {tr('cambia modalità')}</span>
      </footer>
    </Hub>
  );
}
