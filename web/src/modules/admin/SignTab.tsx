import { Film, Images, Palette, RotateCcw, Save } from 'lucide-react';
import { useEffect, useState } from 'react';
import { tr } from '../../lib/i18n';
import { isEnvBrowser, onNuiMessage, toMod } from '../../lib/nui';

interface Sign { text: string; color: string; mode: 'color' | 'images' | 'video'; images: string[]; video: string; speed: number }

const COLORS = ['#FFFFFF', '#FDE047', '#FB923C', '#F43F5E', '#E879F9', '#818CF8', '#38BDF8', '#34D399', '#A3E635'];
const IMAGES: [string, string][] = [
  ['lobby', 'Lobby'], ['rpfull', 'Full RP'], ['rpsemi', 'Semi RP'], ['arena', 'Arena'], ['gangwar', 'Gang War'], ['drift', 'Drift'], ['gungame', 'Gungame'], ['battleroyale', 'Battle Royale'],
  ['survival', 'Zombie'], ['duello', 'Duello'], ['sport', 'Calcio'], ['ipower', 'iPower'], ['extraction', 'Extraction'], ['aimlab', 'Aim Lab'], ['rush', 'Rush District'], ['gta1', 'GTA alle origini'],
];
const MODES = [
  { id: 'color', label: tr('Colore'), icon: Palette },
  { id: 'images', label: tr('Immagini'), icon: Images },
  { id: 'video', label: 'Video', icon: Film },
] as const;
const banner = (name: string) => (isEnvBrowser() ? `/banners/${name}.jpg` : `../data/banners/${name}.jpg`);

/** Scheda Insegna dell'F10: parla con la risorsa facoltativa ench_vinewood. Le modifiche si vedono subito, solo per chi le fa. */
export function SignTab({ refresh }: { refresh: number }) {
  const [saved, setSaved] = useState<Sign | null>(null);
  const [sign, setSign] = useState<Sign | null>(null);
  const [missing, setMissing] = useState(false);
  const [toast, setToast] = useState<{ ok: boolean; text: string } | null>(null);

  useEffect(() => {
    const offSign = onNuiMessage<{ sign: Sign }>('sign', (m) => {
      const clean = { ...m.sign, images: Array.isArray(m.sign.images) ? m.sign.images : [] };
      setSaved(clean);
      setSign(clean);
      setMissing(false);
    });
    const offSaved = onNuiMessage<{ ok: boolean; text: string }>('signSaved', (m) => setToast({ ok: m.ok, text: tr(m.text) }));
    return () => { offSign(); offSaved(); void toMod('vinewood', 'end'); };
  }, []);
  useEffect(() => {
    void toMod('vinewood', 'open');
    const timer = setTimeout(() => setMissing(true), 1500);
    return () => clearTimeout(timer);
  }, [refresh]);

  if (!sign) return <p className="py-8 text-center text-xs text-dim">{missing ? tr("L'insegna è una risorsa a parte (ench_vinewood) e ora è spenta: accendila da Risorse.") : tr('Caricamento...')}</p>;
  const change = (part: Partial<Sign>) => {
    const next = { ...sign, ...part };
    setSign(next);
    setToast(null);
    void toMod('vinewood', 'try', JSON.stringify(next));
  };
  const cancel = () => { setSign(saved); setToast(null); void toMod('vinewood', 'end'); };
  const toggle = (id: string) => change({ images: sign.images.includes(id) ? sign.images.filter((x) => x !== id) : [...sign.images, id] });
  const fill = sign.mode === 'images' && sign.images[0] ? { backgroundImage: `url(${banner(sign.images[0])})` } : { backgroundColor: sign.mode === 'color' ? sign.color : '#38BDF8' };

  return (
    <div className="flex flex-col gap-3">
      <div className="grid h-28 place-items-center overflow-hidden rounded-xl border border-line bg-gradient-to-b from-slate-800 to-stone-900">
        <span style={fill} className="bg-cover bg-center bg-clip-text font-mono text-5xl font-black tracking-[0.2em] text-transparent">{sign.text || ' '}</span>
      </div>
      <section className="grid grid-cols-[1fr_1.4fr] gap-4 rounded-xl border border-line bg-inset p-3">
        <div className="flex flex-col gap-2">
          <label className="flex flex-col gap-1 text-[11px] text-dim">{tr('Testo (8 lettere al massimo)')}
            <input value={sign.text} maxLength={8} onChange={(e) => change({ text: e.target.value.toUpperCase().replace(/[^A-Z ]/g, '') })} className="rounded-lg border border-line bg-slot px-3 py-2 font-mono text-base uppercase tracking-widest text-slate-100 outline-none focus:border-accent-400" />
          </label>
          <p className="text-[11px] leading-relaxed text-dim">{tr('Lo spazio occupa un posto e resta vuoto. Guarda verso la collina: la scritta cambia subito, solo per te.')}</p>
        </div>
        <div className="flex flex-col gap-2.5">
          <div className="flex gap-1.5">
            {MODES.map((m) => (
              <button key={m.id} onClick={() => change({ mode: m.id })} className={`flex flex-1 items-center justify-center gap-1.5 rounded-lg border px-3 py-1.5 text-xs ${sign.mode === m.id ? 'border-accent-400 bg-accent-500/15 font-semibold text-accent-100' : 'border-line bg-slot text-slate-300 hover:bg-slot-hover'}`}><m.icon size={13} /> {m.label}</button>
            ))}
          </div>
          {sign.mode === 'color' && (
            <div className="flex flex-wrap items-center gap-2">
              {COLORS.map((c) => <button key={c} aria-label={c} onClick={() => change({ color: c })} style={{ background: c }} className={`h-8 w-8 rounded-lg ${sign.color === c ? 'ring-2 ring-white ring-offset-2 ring-offset-slate-900' : ''}`} />)}
              <input type="color" value={sign.color} onChange={(e) => change({ color: e.target.value.toUpperCase() })} aria-label={tr('Un altro colore')} className="h-8 w-12 cursor-pointer rounded-lg border border-line bg-slot" />
            </div>
          )}
          {sign.mode === 'images' && (
            <>
              <div className="grid max-h-44 grid-cols-4 gap-1.5 overflow-y-auto pr-1">
                {IMAGES.map(([id, label]) => (
                  <button key={id} aria-pressed={sign.images.includes(id)} onClick={() => toggle(id)} className={`relative h-14 overflow-hidden rounded-lg border-2 ${sign.images.includes(id) ? 'border-accent-400' : 'border-transparent opacity-45 hover:opacity-80'}`}>
                    <img src={banner(id)} alt="" className="h-full w-full object-cover" />
                    <span className="absolute inset-x-0 bottom-0 truncate bg-black/75 px-1 py-0.5 text-[10px]">{tr(label)}</span>
                  </button>
                ))}
              </div>
              <label className="flex items-center gap-3 text-[11px] text-dim">{tr('Velocità')}
                <input type="range" min={10} max={200} step={5} value={sign.speed} onChange={(e) => change({ speed: Number(e.target.value) })} className="flex-1 accent-accent-500" />
              </label>
            </>
          )}
          {sign.mode === 'video' && (
            <label className="flex flex-col gap-1 text-[11px] text-dim">{tr('Link https oppure un file messo in ench_vinewood/media')}
              <input value={sign.video} maxLength={400} onChange={(e) => change({ video: e.target.value.trim() })} placeholder="promo.mp4" className="rounded-lg border border-line bg-slot px-3 py-2 font-mono text-xs text-slate-100 outline-none focus:border-accent-400" />
            </label>
          )}
        </div>
      </section>
      <div className="flex gap-2">
        <button onClick={() => void toMod('vinewood', 'save', JSON.stringify(sign))} className="flex items-center gap-1.5 rounded-lg bg-accent-600 px-3 py-2 text-xs font-semibold hover:bg-accent-500"><Save size={13} /> {tr('Salva per tutti')}</button>
        <button onClick={cancel} className="flex items-center gap-1.5 rounded-lg border border-line bg-slot px-3 py-2 text-xs hover:bg-slot-hover"><RotateCcw size={13} /> {tr("Annulla")}</button>
      </div>
      {toast && <div role="status" className={`rounded-lg px-3 py-2 text-xs ${toast.ok ? 'bg-emerald-500/15 text-emerald-200' : 'bg-rose-500/15 text-rose-200'}`}>{toast.text}</div>}
    </div>
  );
}
