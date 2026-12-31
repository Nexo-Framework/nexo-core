import { Users } from 'lucide-react';
import type { CSSProperties } from 'react';
import { lookOf } from '../../lib/theme';
import { uiSound } from '../../lib/uiSounds';
import { tr } from '../../lib/i18n';
import { BannerArt, BannerPhoto } from './BannerArt';
import { Hub } from './Hub';
import { ModeIcon } from './ModeIcon';
import { useModes } from './useModes';

// I numeri veri stanno in src/ench_rp/Server/RpModes.cs e src/ench_core/Server/Items.cs.
const CITY = [
  { id: 'rpfull', title: 'Full RP', lead: tr('Sei il tuo personaggio, sempre.'), rows: [[tr('Regole'), tr('Severe')], [tr('Pistola'), '$ 1.500'], [tr('Se muori'), tr('30 secondi a terra, ospedale $ 100')], [tr('Perdi'), tr('Metà contanti e le armi')], [tr('Fame e sete'), tr('Possono ucciderti')]] },
  { id: 'rpsemi', title: 'Semi RP', lead: tr('La stessa città, con meno pensieri.'), rows: [[tr('Regole'), tr('Libere')], [tr('Pistola'), '$ 400'], [tr('Se muori'), tr('5 secondi, ospedale $ 25')], [tr('Perdi'), tr('Niente altro')], [tr('Fame e sete'), tr('Ti indeboliscono soltanto')]] },
];

/** Pagina a parte per l'RP (F4): due città separate con le stesse strade e regole diverse. */
export default function Rp() {
  const { data, error, busy, go } = useModes();
  return (
    <Hub className="hub-shell--rp" title={<>{tr('Entra in')} <em>{tr('città')}</em></>} sub={tr('Soldi, oggetti e fame del tuo personaggio ti seguono in città')}>
      {error && <p className="hub-error mt-3" role="status">{error}</p>}
      <div className="hub-grid hub-grid--rp">
        {CITY.map((c) => {
          const m = data?.modes.find((x) => x.id === c.id);
          const here = data?.current === c.id;
          const locked = !m || here || m.players >= m.max || busy !== '';
          return (
            <button key={c.id} type="button" disabled={locked} onMouseEnter={uiSound.hover} onClick={() => void go(c.id)} style={{ '--accent': lookOf(c.id).accent } as CSSProperties} className={`hub-card mode-icon-host ${here ? 'is-active' : ''} ${data && !m ? 'is-locked' : ''}`}>
              <span className="hub-card__in">
                <span className="hub-banner">
                  <BannerArt code={c.id} />
                  <BannerPhoto code={c.id} />
                  <span className="hub-veil" />
                  <ModeIcon mode={c.id} size="84%" live={here} className="hub-icon" />
                  <span className="hub-meta"><span className={m && m.players > 0 ? 'has-players' : ''}><Users size={15} /> {m ? `${m.players}/${m.max}` : '...'}</span></span>
                </span>
                <span className="hub-text !flex-none"><strong>{c.title}</strong><span className="!min-h-0">{c.lead}</span></span>
                <dl className="hub-rules flex-1">
                  {c.rows.map(([k, v]) => <div key={k}><dt>{k}</dt><dd>{v}</dd></div>)}
                </dl>
                <span className="hub-play">{busy === c.id ? tr('Ingresso…') : here ? tr('Sei qui') : !m && data ? tr('Spento sul server') : <>{tr('Entra in città')} <span aria-hidden>→</span></>}</span>
              </span>
            </button>
          );
        })}
      </div>
      <footer className="hub-foot mt-4"><kbd>F5</kbd> {tr('tutte le modalità e ritorno alla lobby')}</footer>
    </Hub>
  );
}
