import { RotateCcw, Users } from 'lucide-react';
import { useState, type CSSProperties } from 'react';
import { lookOf } from '../../lib/theme';
import type { Mode } from '../../lib/types';
import { uiSound } from '../../lib/uiSounds';
import { tr } from '../../lib/i18n';
import { BannerArt, BannerPhoto } from './BannerArt';
import { Hub } from './Hub';
import { ModeIcon } from './ModeIcon';
import { ICON_LOOKS, ICON_SETS, setIconLook, setIconSet, useIconLook } from '../../store/modeIcon';
import { useModes } from './useModes';

type Filter = 'all' | 'rp' | 'pvp' | 'cars' | 'sport' | 'soon';
const FILTERS: [Filter, string][] = [['all', tr('Tutte')], ['rp', 'Roleplay'], ['pvp', 'PvP'], ['cars', tr('Auto e moto')], ['sport', 'Sport'], ['soon', tr('In arrivo')]];
const kindOf = (id: string): Filter => (id.startsWith('rp') ? 'rp' : id === 'drift' || id === 'ipower' || id.startsWith('moto') ? 'cars' : id === 'sport' || id === 'aimlab' ? 'sport' : id === 'lobby' ? 'all' : 'pvp');

// Quando una modalità è pronta: toglierla da qui e accendere la sua risorsa, che compare da sola fra le altre.
const SOON: { id: string; label: string; desc: string; accent: string }[] = [
  { id: 'supereroi', label: tr('Supereroi'), desc: tr('Superpoteri liberi, da Legion Square.'), accent: '#a78bfa' },
];

/** Scelta della modalita' (F5). L'elenco arriva dal server: una modalita' spenta non compare. */
export default function Modes() {
  const { data, error, busy, go } = useModes();
  const [filter, setFilter] = useState<Filter>('all');
  const { look, set } = useIconLook(), at = ICON_LOOKS.findIndex((l) => l.id === look);

  const lobby: Mode = { id: 'lobby', label: tr('Torna alla lobby'), desc: tr('Area sicura: scegli con calma dove giocare.'), max: 0, players: -1 };
  const modes = data ? [...(data.current === 'lobby' ? [] : [lobby]), ...data.modes] : [];
  const shown = modes.filter((m) => filter === 'all' || kindOf(m.id) === filter);

  return (
    <Hub title={<>{tr('Seleziona')} <em>{tr('modalità di gioco')}</em></>} sub={<>{tr('Aspetto e HUD cambiano con la modalità')}{data && <> · <strong>{tr('{0} modalità disponibili', data.modes.length)}</strong></>}</>}>
      <div className="hub-filters" role="tablist" aria-label={tr('Filtra modalità')}>
        {FILTERS.map(([id, label]) => (
          <button key={id} type="button" role="tab" aria-selected={filter === id} className={filter === id ? 'is-on' : ''} onMouseEnter={uiSound.hover} onClick={() => { uiSound.filter(); setFilter(id); }}>
            {id === 'all' && data ? `${label} (${modes.length})` : label}
          </button>
        ))}
        <button type="button" className="hub-look" title={tr('Cambia i disegni delle icone')} onMouseEnter={uiSound.hover} onClick={() => { uiSound.filter(); setIconSet(set === 'nexo' ? 'fluent' : 'nexo'); }}>{tr('Disegni')}: <strong>{ICON_SETS.find((s) => s.id === set)?.name}</strong></button>
      <button type="button" className="hub-look" title={tr('Cambia lo stile delle icone')} onMouseEnter={uiSound.hover} onClick={() => { uiSound.filter(); setIconLook(ICON_LOOKS[(at + 1) % ICON_LOOKS.length].id); }}>{tr('Icone')}: <strong>{ICON_LOOKS[at].name}</strong></button>
      </div>
      {error && <p className="hub-error" role="status">{error}</p>}
      <div className="hub-list">
        <div className="hub-scroll">
          {filter === 'soon' ? (
            <div className="hub-grid" key="soon">
              {SOON.map((m) => (
                <div key={m.id} className="hub-card is-soon" style={{ '--accent': m.accent } as CSSProperties}>
                  <span className="hub-card__in">
                    <span className="hub-banner"><BannerArt code={m.id} /><span className="hub-veil" /><ModeIcon mode={m.id} size="84%" className="hub-icon" /></span>
                    <span className="hub-text"><strong>{m.label}</strong><span>{m.desc}</span></span>
                    <span className="hub-play">{tr('In arrivo')}</span>
                  </span>
                </div>
              ))}
            </div>
          ) : (
            <>
              {data && shown.length === 0 && <p className="hub-empty">{tr('Nessuna modalità accesa sul server.')}</p>}
              <div className="hub-grid" key={filter}>
                {shown.map((m) => <Card key={m.id} mode={m} active={m.id === data?.current} again={m.id === data?.current && kindOf(m.id) !== 'rp'} busy={busy} onGo={() => void go(m.id)} />)}
              </div>
            </>
          )}
        </div>
      </div>
      <footer className="hub-foot"><kbd>F5</kbd> {tr('riapre questa pagina')} · <kbd>F4</kbd> {tr('regole di Full RP e Semi RP')}</footer>
    </Hub>
  );
}

/** again = ci sei già ma puoi ricominciare: esci e rientri dal punto iniziale. In città no, il personaggio resta dov'è. */
function Card({ mode, active, again, busy, onGo }: { mode: Mode; active: boolean; again: boolean; busy: string; onGo: () => void }) {
  const full = mode.max > 0 && mode.players >= mode.max;
  return (
    <button
      type="button"
      disabled={(active ? !again : full) || busy !== ''}
      onMouseEnter={uiSound.hover}
      onClick={onGo}
      aria-current={active ? 'true' : undefined}
      style={{ '--accent': lookOf(mode.id).accent } as CSSProperties}
      className={`hub-card mode-icon-host ${active ? 'is-active' : ''} ${again ? 'can-restart' : ''} ${(busy && busy !== mode.id) || (full && !active) ? 'is-locked' : ''}`}
    >
      <span className="hub-card__in">
        <span className="hub-banner">
          <BannerArt code={mode.id} />
          <BannerPhoto code={mode.id} />
          <span className="hub-veil" />
          <ModeIcon mode={mode.id} size="84%" live={active} className="hub-icon" />
          {mode.players >= 0 && <span className="hub-meta"><span className={mode.players > 0 ? 'has-players' : ''} title={tr('Giocatori in questa modalità')}><Users size={15} /> {mode.players}/{mode.max}</span></span>}
        </span>
        <span className="hub-text"><strong>{mode.label}</strong><span>{mode.desc}</span></span>
        <span className="hub-play">{busy === mode.id ? tr('Ingresso…') : again ? <><RotateCcw size={14} aria-hidden /> {tr('Ricomincia')}</> : active ? tr('Sei qui') : full ? tr('Piena') : <>{tr('Gioca')} <span aria-hidden>→</span></>}</span>
      </span>
    </button>
  );
}
