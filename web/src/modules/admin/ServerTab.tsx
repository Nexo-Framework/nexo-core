import { Cloud, CloudFog, CloudLightning, CloudRain, CloudSnow, MapPin, Plus, Sun, Trash2, Undo2, Wind } from 'lucide-react';
import { useEffect, useState } from 'react';
import { fetchRpc } from '../../lib/nui';
import type { ServerState, SpawnGroup } from '../../lib/types';
import { tr } from '../../lib/i18n';

const WEATHER_LABELS: Record<string, string> = {
  EXTRASUNNY: 'Sole', CLEAR: 'Sereno', NEUTRAL: 'Neutro', SMOG: 'Foschia', FOGGY: 'Nebbia', OVERCAST: 'Coperto', CLOUDS: 'Nuvoloso', CLEARING: 'In schiarita',
  RAIN: 'Pioggia', THUNDER: 'Temporale', SNOW: 'Neve', BLIZZARD: 'Bufera', SNOWLIGHT: 'Nevischio', XMAS: 'Natale', HALLOWEEN: 'Halloween',
};

function WeatherIcon({ id }: { id: string }) {
  if (id === 'THUNDER') return <CloudLightning size={15} />;
  if (id === 'RAIN' || id === 'CLEARING') return <CloudRain size={15} />;
  if (id === 'SNOW' || id === 'BLIZZARD' || id === 'SNOWLIGHT' || id === 'XMAS') return <CloudSnow size={15} />;
  if (id === 'FOGGY' || id === 'SMOG') return <CloudFog size={15} />;
  if (id === 'CLOUDS' || id === 'OVERCAST') return <Cloud size={15} />;
  if (id === 'NEUTRAL' || id === 'HALLOWEEN') return <Wind size={15} />;
  return <Sun size={15} />;
}

const label = (id: string) => tr(WEATHER_LABELS[id] ?? id);
const minOf = (group: SpawnGroup) => group.kind === 'list' ? Math.max(1, group.min || 1) : 0;

/** Scheda Server dell'F10: meteo del server e punti di spawn di ogni modalità (modifiche salvate e applicate). */
export function ServerTab({ refresh }: { refresh: number }) {
  const [data, setData] = useState<ServerState | null>(null);
  const [busy, setBusy] = useState(false);
  const [ask, setAsk] = useState(''); // punto che aspetta la conferma
  const [toast, setToast] = useState<{ ok: boolean; text: string } | null>(null);

  const load = async () => {
    try {
      setData(await fetchRpc<ServerState>('admin:server'));
    } catch (e) {
      setToast({ ok: false, text: (e as Error).message });
    }
  };
  useEffect(() => { void load(); /* eslint-disable-next-line react-hooks/exhaustive-deps */ }, [refresh]);

  const setWeather = async (id: string) => {
    if (busy) return;
    setBusy(true);
    setToast(null);
    try {
      setData(await fetchRpc<ServerState>('admin:weather', id));
      setToast({ ok: true, text: tr('Meteo: {0}', label(id)) });
    } catch (e) {
      setToast({ ok: false, text: (e as Error).message });
    } finally {
      setBusy(false);
    }
  };

  const change = async (op: 'set' | 'add' | 'remove' | 'undo', mode: string, group: string, index: number) => {
    if (busy) return;
    const key = `${op}|${mode}|${group}|${index}`;
    if (ask !== key) { setAsk(key); return; }
    setAsk('');
    setBusy(true);
    setToast(null);
    try {
      setData(await fetchRpc<ServerState>('admin:spawn', `${op}|${mode}|${group}`, index));
      setToast({ ok: true, text: tr(op === 'set' ? 'Punto aggiornato' : op === 'add' ? 'Punto aggiunto' : op === 'remove' ? 'Punto rimosso' : 'Modifica annullata') });
    } catch (e) {
      setToast({ ok: false, text: (e as Error).message });
    } finally {
      setBusy(false);
    }
  };

  const waiting = (op: string, mode: string, group: string, index: number) => ask === `${op}|${mode}|${group}|${index}`;

  if (!data) return <p className="py-8 text-center text-xs text-slate-400">{tr('Caricamento...')}</p>;

  return (
    <div className="flex max-h-[520px] flex-col gap-3 overflow-y-auto pr-1">
      <section className="rounded-xl border border-white/10 bg-black/20 p-3">
        <div className="flex items-center justify-between gap-2">
          <h2 className="text-sm font-semibold">{tr('Meteo')}</h2>
          <span className="text-[11px] text-slate-400">{tr('Attuale: {0}', label(data.weather))}</span>
        </div>
        <p className="mt-0.5 text-[11px] leading-relaxed text-slate-400">{tr('Scegli il meteo: vale subito per tutti e resta anche dopo il riavvio.')}</p>
        <div className="mt-2 grid grid-cols-5 gap-1.5">
          {data.weathers.map((w) => (
            <button key={w} disabled={busy} title={w} onClick={() => void setWeather(w)} className={`flex items-center justify-center gap-1.5 rounded-lg border px-2 py-1.5 text-[11px] disabled:opacity-50 ${data.weather === w ? 'border-emerald-400 bg-emerald-500/15 font-semibold text-emerald-100' : 'border-white/10 bg-white/5 text-slate-300 hover:bg-white/10'}`}>
              <WeatherIcon id={w} /> {label(w)}
            </button>
          ))}
        </div>
      </section>

      <section className="rounded-xl border border-white/10 bg-black/20 p-3">
        <h2 className="flex items-center gap-1.5 text-sm font-semibold"><MapPin size={14} className="text-emerald-300" /> {tr('Punti di spawn')}
          {data.undo && <button disabled={busy} onClick={() => void change('undo', '', '', 0)} className="ml-auto flex items-center gap-1 rounded-lg border border-white/10 bg-white/5 px-2 py-1 text-[11px] font-medium hover:bg-white/10 disabled:opacity-40"><Undo2 size={12} /> {waiting('undo', '', '', 0) ? tr('Conferma') : tr('Annulla ultima modifica: {0}', tr(data.modes.find((m) => m.id === data.undo)?.label ?? data.undo))}</button>}
        </h2>
        <p className="mt-0.5 text-[11px] leading-relaxed text-slate-400">{tr('I pulsanti usano la posizione e la direzione attuali del tuo personaggio: portati dove vuoi il punto, apri F10 e premi. Le modalità da file riavviano la risorsa e chi è dentro torna in lobby.')}</p>
        <div className="mt-2 flex flex-col gap-2">
          {data.modes.map((mode) => (
            <div key={mode.id} className="rounded-lg border border-white/10 bg-white/5 p-2.5">
              <div className="flex items-center gap-2">
                <h3 className="flex-1 text-sm font-semibold">{tr(mode.label)}</h3>
                <span className="rounded bg-black/30 px-2 py-0.5 text-[10px] text-slate-400">{mode.live ? tr('Si applica subito') : mode.resource}</span>
              </div>
              <div className="mt-1.5 flex flex-col gap-1.5">
                {mode.groups.map((group) => (
                  <div key={group.id} className="rounded-md border border-white/5 bg-black/20 px-2.5 py-1.5">
                    <div className="flex items-center gap-2">
                      <span className="flex-1 text-xs font-medium text-slate-200">{tr(group.name)}</span>
                      {group.kind === 'list' && (
                        <button disabled={busy} onClick={() => void change('add', mode.id, group.id, 0)} className="flex items-center gap-1 rounded-lg bg-emerald-500/15 px-2 py-1 text-[11px] font-medium text-emerald-200 hover:bg-emerald-500/25 disabled:opacity-40"><Plus size={12} /> {waiting('add', mode.id, group.id, 0) ? tr('Conferma') : tr('Aggiungi qui')}</button>
                      )}
                    </div>
                    {group.points.length === 0 && <p className="py-1 text-[11px] text-slate-500">{tr('Nessun punto.')}</p>}
                    {group.points.map((p, i) => (
                      <div key={`${group.id}-${i}`} className="flex items-center gap-2 border-t border-white/5 py-1 first:border-0">
                        <span className="w-14 shrink-0 text-[11px] text-slate-400">{tr('Punto {0}', i + 1)}</span>
                        <span className="min-w-0 flex-1 truncate font-mono text-[11px] tabular-nums text-slate-300">{p.x.toFixed(1)}, {p.y.toFixed(1)}, {p.z.toFixed(1)} · {Math.round(p.h)}°</span>
                        <button disabled={busy} onClick={() => void change('set', mode.id, group.id, i)} className="shrink-0 rounded-lg border border-white/10 bg-white/5 px-2 py-1 text-[11px] hover:bg-white/10 disabled:opacity-40">{waiting('set', mode.id, group.id, i) ? tr('Conferma') : tr('Imposta qui')}</button>
                        {group.kind === 'list' && group.points.length > minOf(group) && (
                          <button disabled={busy} onClick={() => void change('remove', mode.id, group.id, i)} aria-label={tr('Rimuovi')} title={tr('Rimuovi')} className="shrink-0 rounded-lg border border-rose-500/30 bg-rose-500/10 p-1.5 text-rose-200 hover:bg-rose-500/25 disabled:opacity-40">{waiting('remove', mode.id, group.id, i) ? <span className="text-[11px]">{tr('Conferma')}</span> : <Trash2 size={12} />}</button>
                        )}
                      </div>
                    ))}
                  </div>
                ))}
              </div>
            </div>
          ))}
        </div>
      </section>
      {toast && <div className={`rounded-lg px-3 py-2 text-xs ${toast.ok ? 'bg-emerald-500/15 text-emerald-200' : 'bg-rose-500/15 text-rose-200'}`}>{toast.text}</div>}
    </div>
  );
}
