import { Crosshair, Eye, Gauge, RotateCcw, Save } from 'lucide-react';
import { useEffect, useMemo, useState } from 'react';
import { tr } from '../../lib/i18n';
import { onNuiMessage, toMod } from '../../lib/nui';

interface Sight { back: number; side: number; up: number; fov: number }
interface Car { enabled: boolean; distance: number; height: number; fov: number; lengthFactor: number; pivotHeight: number; elevation: number; lookAhead: number; lookUp: number }
interface Top { height: number; fov: number; tilt: number }
interface Config { weapons: Record<string, Sight>; vehicle: Car; topdown: Top }
interface Loaded { config: Config; sights: string; weapon: string; first: boolean }
type Section = 'weapon' | 'car' | 'top';

/** [nome, etichetta, gruppo di mirini.txt]. I cecchini usano l'ottica di GTA e non stanno qui. */
const WEAPONS: [string, string, string][] = [
  ['WEAPON_PISTOL', tr('Pistola'), 'pistol'],
  ['WEAPON_PISTOL_MK2', tr('Pistola Mk II'), 'pistol'],
  ['WEAPON_COMBATPISTOL', tr('Pistola da combattimento'), 'pistol'],
  ['WEAPON_APPISTOL', tr('AP Pistol'), 'pistol'],
  ['WEAPON_PISTOL50', tr('Pistola .50'), 'pistol'],
  ['WEAPON_SNSPISTOL', tr('Pistola SNS'), 'pistol'],
  ['WEAPON_HEAVYPISTOL', tr('Pistola pesante'), 'pistol'],
  ['WEAPON_VINTAGEPISTOL', tr('Pistola vintage'), 'pistol'],
  ['WEAPON_REVOLVER', tr('Revolver'), 'pistol'],
  ['WEAPON_MICROSMG', tr('Micro SMG'), 'smg'],
  ['WEAPON_SMG', tr('SMG'), 'smg'],
  ['WEAPON_ASSAULTSMG', tr("SMG d'assalto"), 'smg'],
  ['WEAPON_COMBATPDW', tr('PDW da combattimento'), 'smg'],
  ['WEAPON_ASSAULTRIFLE', tr("Fucile d'assalto"), 'rifle'],
  ['WEAPON_ASSAULTRIFLE_MK2', tr("Fucile d'assalto Mk II"), 'rifle'],
  ['WEAPON_CARBINERIFLE', tr('Carabina'), 'rifle'],
  ['WEAPON_CARBINERIFLE_MK2', tr('Carabina Mk II'), 'rifle'],
  ['WEAPON_ADVANCEDRIFLE', tr('Fucile avanzato'), 'rifle'],
  ['WEAPON_SPECIALCARBINE', tr('Carabina speciale'), 'rifle'],
  ['WEAPON_SPECIALCARBINE_MK2', tr('Carabina speciale Mk II'), 'rifle'],
  ['WEAPON_BULLPUPRIFLE', tr('Fucile bullpup'), 'rifle'],
  ['WEAPON_BULLPUPRIFLE_MK2', tr('Fucile bullpup Mk II'), 'rifle'],
  ['WEAPON_COMPACTRIFLE', tr('Fucile compatto'), 'rifle'],
  ['WEAPON_PUMPSHOTGUN', tr('Fucile a pompa'), 'shotgun'],
  ['WEAPON_PUMPSHOTGUN_MK2', tr('Fucile a pompa Mk II'), 'shotgun'],
  ['WEAPON_SAWNOFFSHOTGUN', tr('Fucile a canne mozze'), 'shotgun'],
  ['WEAPON_ASSAULTSHOTGUN', tr("Fucile d'assalto a pompa"), 'shotgun'],
  ['WEAPON_HEAVYSHOTGUN', tr('Fucile a pompa pesante'), 'shotgun'],
  ['WEAPON_MUSKET', tr('Moschetto'), 'shotgun'],
  ['WEAPON_DBSHOTGUN', tr('Doppietta'), 'shotgun'],
  ['WEAPON_MG', tr('Mitragliatrice'), 'mg'],
  ['WEAPON_COMBATMG', tr('Mitragliatrice da combattimento'), 'mg'],
  ['WEAPON_COMBATMG_MK2', tr('Mitragliatrice da combattimento Mk II'), 'mg'],
  ['WEAPON_MINIGUN', tr('Minigun'), 'mg'],
];
const SECTIONS: { id: Section; label: string; icon: typeof Eye }[] = [
  { id: 'weapon', label: tr('Armi in prima persona'), icon: Crosshair },
  { id: 'car', label: tr('Auto'), icon: Gauge },
  { id: 'top', label: tr("Dall'alto (GTA alle origini)"), icon: Eye },
];
const SIGHT: Sight = { back: -0.25, side: 0, up: 0.05, fov: 50 };
const CAR: Car = { enabled: false, distance: 2, height: 0.1, fov: 55, lengthFactor: 0.9, pivotHeight: 1, elevation: 3, lookAhead: 14, lookUp: -0.3 };
const TOP: Top = { height: 35, fov: 50, tilt: -89.5 };

/** Una riga per cursore: chiave, etichetta, minimo, massimo, passo. I limiti sono gli stessi di Visuals.cs. */
type Field<T> = [keyof T & string, string, number, number, number];
const SIGHT_FIELDS: Field<Sight>[] = [
  ['back', tr('Dietro / avanti sulla canna'), -0.8, 0.3, 0.005], ['side', tr('Di lato'), -0.2, 0.2, 0.005],
  ['up', tr('Sopra la canna'), -0.1, 0.3, 0.005], ['fov', tr('Campo visivo in mira'), 20, 75, 1],
];
const CAR_FIELDS: Field<Car>[] = [
  ['distance', tr('Distanza dietro (m)'), 0.5, 10, 0.05], ['height', tr('Altezza (m)'), -1, 5, 0.05], ['fov', tr('Campo visivo'), 30, 100, 1],
  ['lengthFactor', tr('Quanto conta la lunghezza'), 0, 3, 0.05], ['pivotHeight', tr('Altezza del perno (m)'), 0, 3, 0.05],
  ['elevation', tr('Inclinazione (gradi)'), -20, 30, 0.5], ['lookAhead', tr('Guarda avanti (m)'), 0, 40, 0.5], ['lookUp', tr('Guarda in alto (m)'), -3, 3, 0.05],
];
const TOP_FIELDS: Field<Top>[] = [['height', tr('Altezza (m)'), 10, 120, 1], ['fov', tr('Campo visivo'), 20, 90, 1], ['tilt', tr('Inclinazione (gradi)'), -89.9, -25, 0.5]];

/** Hash di GTA (jenkins, minuscolo): serve a trovare nell'elenco l'arma che si ha in mano. */
function joaat(text: string): number {
  let h = 0;
  for (const c of text.toLowerCase()) {
    h = (h + c.charCodeAt(0)) | 0;
    h = (h + (h << 10)) | 0;
    h ^= h >>> 6;
  }
  h = (h + (h << 3)) | 0;
  h ^= h >>> 11;
  return ((h + (h << 15)) | 0) >>> 0;
}

/** Valori di fabbrica dei gruppi, letti da mirini.txt. */
function readSights(text: string): Record<string, Sight> {
  const out: Record<string, Sight> = {};
  for (const line of text.split(/\r?\n/)) {
    const [name, ...rest] = line.trim().split(/\s+/);
    const n = rest.slice(0, 4).map(Number);
    if (name && !name.startsWith('#') && n.length === 4 && n.every(Number.isFinite)) out[name.toUpperCase()] = { back: n[0], side: n[1], up: n[2], fov: n[3] };
  }
  return out;
}

/**
 * Scheda Visuali dell'F10: posizione dell'occhio per ogni arma, telecamera dell'auto, visuale dall'alto.
 * Mentre si spostano i cursori cambia solo per chi li muove; "Salva per tutti" manda i valori al server.
 */
export function VisualsTab({ refresh }: { refresh: number }) {
  const [data, setData] = useState<Loaded | null>(null);
  const [section, setSection] = useState<Section>('weapon');
  const [weapon, setWeapon] = useState('WEAPON_PISTOL');
  const [sight, setSight] = useState(SIGHT);
  const [car, setCar] = useState(CAR);
  const [top, setTop] = useState(TOP);
  const [toast, setToast] = useState<{ ok: boolean; text: string } | null>(null);

  useEffect(() => {
    const offData = onNuiMessage<Loaded>('visuals', (m) => {
      setData((old) => {
        const held = WEAPONS.find(([name]) => String(joaat(name)) === m.weapon);
        if (!old && held) setWeapon(held[0]); // all'apertura si parte dall'arma in mano
        return m;
      });
      setCar(m.config.vehicle);
      setTop(m.config.topdown);
    });
    const offSaved = onNuiMessage<{ ok: boolean; text: string }>('visualsSaved', (m) => setToast(m));
    return () => { offData(); offSaved(); void toMod('camera', 'end'); };
  }, []);
  useEffect(() => { void toMod('camera', 'open'); }, [refresh]);

  const sights = useMemo(() => readSights(data?.sights ?? ''), [data?.sights]);
  const own = data?.config.weapons[weapon];
  const group = WEAPONS.find(([name]) => name === weapon)?.[2] ?? '';
  const factory = sights[weapon] ?? sights[group.toUpperCase()] ?? SIGHT;
  useEffect(() => { setSight(own ?? factory); /* eslint-disable-next-line react-hooks/exhaustive-deps */ }, [data, weapon]);

  const pack = (s: Section, value: object) => `${s}|${s === 'weapon' ? weapon : ''}|${JSON.stringify(value)}`;
  const change = (value: object) => {
    if (section === 'weapon') setSight(value as Sight);
    else if (section === 'car') setCar(value as Car);
    else setTop(value as Top);
    void toMod('camera', 'try', pack(section, value));
  };
  const show = (next: Section) => { void toMod('camera', 'end'); setToast(null); setSection(next); };
  const value: object = section === 'weapon' ? sight : section === 'car' ? car : top;
  const reset = () => {
    if (section === 'weapon') void toMod('camera', 'save', `weapon|${weapon}|`);
    else change(section === 'car' ? { ...CAR, enabled: car.enabled } : TOP);
  };

  if (!data) return <p className="py-8 text-center text-xs text-dim">{tr('Caricamento...')}</p>;
  return (
    <div className="flex flex-col gap-3">
      <div className="flex flex-wrap gap-1.5">
        {SECTIONS.map((s) => (
          <button key={s.id} onClick={() => show(s.id)} className={`flex items-center gap-1.5 rounded-lg border px-3 py-1.5 text-xs ${section === s.id ? 'border-accent-400 bg-accent-500/15 font-semibold text-accent-100' : 'border-line bg-slot text-slate-300 hover:bg-slot-hover'}`}>
            <s.icon size={13} /> {s.label}
          </button>
        ))}
      </div>
      <section className="flex flex-col gap-3 rounded-xl border border-line bg-inset p-3">
        <p className="text-[11px] leading-relaxed text-dim">
          {section === 'weapon' && tr("Impugna l'arma, accendi la prima persona con I e sposta i cursori: la mira cambia subito, solo per te. Le armi con * hanno valori propri, le altre usano quelli del loro gruppo.")}
          {section === 'car' && tr("Sali in auto e sposta i cursori: la telecamera cambia subito, solo per te. Spenta, in auto resta la telecamera di GTA.")}
          {section === 'top' && tr("È la telecamera fissa di GTA alle origini. Muovendo i cursori la vedi subito, in qualsiasi modalità.")}
        </p>
        {section === 'weapon' && (
          <div className="flex items-center gap-2">
            <select value={weapon} onChange={(e) => { void toMod('camera', 'end'); setWeapon(e.target.value); }} aria-label={tr('Arma')} className="flex-1 rounded-lg border border-line bg-slot px-2.5 py-2 text-xs outline-none focus:border-accent-400">
              {WEAPONS.map(([name, label]) => <option key={name} value={name} className="bg-slate-900">{label}{data.config.weapons[name] ? ' *' : ''}</option>)}
            </select>
            {!data.first && <span className="text-[11px] text-amber-200">{tr('Prima persona spenta: premi I')}</span>}
          </div>
        )}
        {section === 'car' && (
          <label className="flex items-center gap-2 text-xs">
            <input type="checkbox" checked={car.enabled} onChange={(e) => change({ ...car, enabled: e.target.checked })} className="accent-accent-500" />
            {tr("Usa questa telecamera in auto per tutti")}
          </label>
        )}
        <div className="grid grid-cols-2 gap-x-5 gap-y-3">
          {((section === 'weapon' ? SIGHT_FIELDS : section === 'car' ? CAR_FIELDS : TOP_FIELDS) as Field<Record<string, number>>[]).map(([key, label, min, max, step]) => {
            const now = (value as Record<string, number>)[key];
            return (
              <label key={key} className="flex flex-col gap-1 text-[11px] text-dim">
                <span className="flex justify-between">{label}<b className="font-mono tabular-nums text-slate-200">{now.toFixed(step < 0.01 ? 3 : step < 1 ? 2 : 0)}</b></span>
                <input type="range" min={min} max={max} step={step} value={now} onChange={(e) => change({ ...value, [key]: Number(e.target.value) })} className="accent-accent-500" />
              </label>
            );
          })}
        </div>
        <div className="flex gap-2">
          <button onClick={() => void toMod('camera', 'save', pack(section, value))} className="flex items-center gap-1.5 rounded-lg bg-accent-600 px-3 py-2 text-xs font-semibold hover:bg-accent-500"><Save size={13} /> {tr('Salva per tutti')}</button>
          <button onClick={reset} disabled={section === 'weapon' && !own} className="flex items-center gap-1.5 rounded-lg border border-line bg-slot px-3 py-2 text-xs hover:bg-slot-hover disabled:opacity-40"><RotateCcw size={13} /> {tr('Valori di fabbrica')}</button>
        </div>
      </section>
      {toast && <div role="status" className={`rounded-lg px-3 py-2 text-xs ${toast.ok ? 'bg-emerald-500/15 text-emerald-200' : 'bg-rose-500/15 text-rose-200'}`}>{toast.text}</div>}
    </div>
  );
}
