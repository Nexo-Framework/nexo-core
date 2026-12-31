import { Shirt } from 'lucide-react';
import { useEffect, useState, type CSSProperties } from 'react';
import { tr } from '../../lib/i18n';
import { toMod } from '../../lib/nui';
import { uiSound } from '../../lib/uiSounds';
import { setKitAll, setKitPiece, usePvpKit } from '../../store/pvpKit';
import './kit.css';

const ART = import.meta.glob<string>('../../assets/divise/*.webp', { eager: true, query: '?url', import: 'default' });
const art = (name: string) => ART[`../../assets/divise/${name}.webp`];

/** Stesso ordine di KitRules.cs. */
const PIECES = [
  { id: 'maglia', name: tr('Maglietta'), own: false },
  { id: 'short', name: tr('Pantaloncini'), own: false },
  { id: 'scarpe', name: tr('Scarpe'), own: true },
  { id: 'cap', name: tr('Cappellino'), own: true },
];
const STYLES = [tr('Campo'), tr('Notte'), tr('Bianca'), 'Legacy'];
const ACCENT = ['#38bdf8', '#e879f9'];

/** Manichino con i pezzi scelti, uno strato sopra l'altro. */
function Doll({ sex, team, kit }: { sex: 'm' | 'f'; team: number; kit: number[] }) {
  const shoes = kit[2] < 0 ? 'x' : `${team}${kit[2]}`;
  const layers = [`${sex}_corpo`, `${sex}_short_${team}${kit[1]}`, `${sex}_scarpe_${shoes}`, `${sex}_maglia_${team}${kit[0]}`, ...(kit[3] < 0 ? [] : [`${sex}_cap_${team}${kit[3]}`])];
  return <span className="kit-doll" aria-hidden>{layers.map((l) => <img key={l} src={art(l)} alt="" draggable={false} />)}</span>;
}

/** Riquadro "Divisa" dei menu PvP: riepilogo e pulsante che apre la scelta dei pezzi. mine = squadra gia' scelta, se si sa. */
export function KitPicker({ mode, teams, locked, mine, box, note }: { mode: 'pvp' | 'pvpsquadre'; teams: [string, string]; locked: boolean; mine?: number; box: string; note: string }) {
  const { kit, female, ready } = usePvpKit();
  const [open, setOpen] = useState(false);
  const sex = female ? 'f' : 'm';

  useEffect(() => { void toMod(mode, 'kit|sync'); }, [mode]);
  useEffect(() => { if (locked) setOpen(false); }, [locked]);
  useEffect(() => {
    if (!open) return;
    // ESC chiude prima la scelta della divisa, poi il menu.
    const key = (e: KeyboardEvent) => { if (e.key === 'Escape') { e.stopImmediatePropagation(); e.preventDefault(); setOpen(false); } };
    window.addEventListener('keydown', key, true);
    return () => window.removeEventListener('keydown', key, true);
  }, [open]);

  if (Object.keys(ART).length === 0) return null; // senza le divise non c'è niente da scegliere
  const team = mine ?? 0;
  return (
    <section className={box}>
      <h2>{tr('Divisa')}</h2>
      <button type="button" className="kit-open" disabled={locked || !ready} onMouseEnter={uiSound.hover} onClick={() => { uiSound.select(); setOpen(true); }}>
        {PIECES.map((p, i) => <span key={p.id} className="kit-mini">{kit[i] < 0 ? <small>{tr('Il tuo')}</small> : <img src={art(`${sex}_${p.id}_${team}${kit[i]}_mini`)} alt="" draggable={false} />}</span>)}
        <span className="kit-open__go"><Shirt size={17} /> {tr('Cambia')}</span>
      </button>
      <p className={note}>{ready ? tr('Il colore lo decide la squadra. Dopo la partita tornano i tuoi vestiti.') : tr('La divisa si può usare solo con il tuo personaggio.')}</p>

      {open && (
        <div className="kit-layer" role="dialog" aria-label={tr('Scegli la divisa')}>
          <div className="kit-dolls">
            {[0, 1].map((t) => (
              <figure key={t} className={mine === undefined || mine === t ? '' : 'is-other'} style={{ '--accent': ACCENT[t] } as CSSProperties}>
                <Doll sex={sex} team={t} kit={kit} />
                <figcaption>{teams[t]}</figcaption>
              </figure>
            ))}
          </div>
          <div className="kit-rows">
            <header>
              <h2>{tr('Scegli la divisa')}</h2>
              <div className="kit-sets">
                <span>{tr('Completo')}</span>
                {STYLES.map((s, i) => <button key={s} type="button" aria-pressed={kit.every((k) => k === i)} onMouseEnter={uiSound.hover} onClick={() => { uiSound.click(); setKitAll(mode, i); }}>{s}</button>)}
              </div>
            </header>
            {PIECES.map((p, i) => (
              <div key={p.id} className="kit-row" role="group" aria-label={p.name}>
                <h3>{p.name}</h3>
                <div>
                  {STYLES.map((s, n) => (
                    <button key={s} type="button" aria-pressed={kit[i] === n} onMouseEnter={uiSound.hover} onClick={() => { uiSound.click(); setKitPiece(mode, i, n); }}>
                      <img src={art(`${sex}_${p.id}_${team}${n}_mini`)} alt="" draggable={false} />
                      <span>{s}</span>
                    </button>
                  ))}
                  {p.own && <button type="button" aria-pressed={kit[i] < 0} onMouseEnter={uiSound.hover} onClick={() => { uiSound.click(); setKitPiece(mode, i, -1); }}><b>{i === 3 ? tr('Il tuo o niente') : tr('Le tue')}</b></button>}
                </div>
              </div>
            ))}
            <button type="button" className="kit-done" onMouseEnter={uiSound.hover} onClick={() => { uiSound.select(); setOpen(false); }}>{tr('Fatto')}</button>
          </div>
        </div>
      )}
    </section>
  );
}
