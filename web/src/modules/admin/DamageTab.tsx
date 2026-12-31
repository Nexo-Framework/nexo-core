import { RotateCcw, Save } from 'lucide-react';
import { useState } from 'react';
import { tr } from '../../lib/i18n';
import { fetchRpc } from '../../lib/nui';
import { isChanged, KINDS, usePvpDamage, type PvpWeapon } from '../../lib/pvpDamage';

const MIN = 1, MAX = 500;

/** Scheda Danno armi dell'F10: danno e colpo in testa di ogni arma del PvP. Vale subito per tutti e resta salvato. */
export function DamageTab({ refresh }: { refresh: number }) {
  const { weapons, setWeapons, error } = usePvpDamage(refresh);
  const [drafts, setDrafts] = useState<Record<string, string>>({});
  const [confirmAll, setConfirmAll] = useState(false);
  const [busy, setBusy] = useState(false);
  const [toast, setToast] = useState<{ ok: boolean; text: string } | null>(null);

  const send = async (name: string, s: string, done: string, id?: string) => {
    setBusy(true);
    try {
      setWeapons((await fetchRpc<{ weapons: PvpWeapon[] }>(name, s)).weapons);
      setDrafts((d) => (id ? Object.fromEntries(Object.entries(d).filter(([k]) => k !== id)) : {}));
      setToast({ ok: true, text: done });
    } catch (e) {
      setToast({ ok: false, text: (e as Error).message });
    }
    setBusy(false);
  };
  const save = (w: PvpWeapon, damage: number, head: boolean) => void send('danno:set', `${w.id}|${damage}|${head ? 1 : 0}`, tr('{0}: salvato per tutti', w.label), w.id);

  if (!weapons) return <p className="py-8 text-center text-xs text-dim">{error || tr('Caricamento...')}</p>;
  return (
    <div className="flex flex-col gap-3">
      <div className="flex items-start gap-4">
        <p className="flex-1 text-[11px] leading-relaxed text-dim">{tr("Punti vita tolti da un colpo al corpo, da vicino: la vita è 100 e il giubbotto dell'Arena ne aggiunge 50. Vale subito per tutti, solo nel PvP, e resta dopo il riavvio.")}</p>
        {confirmAll ? (
          <div className="flex gap-1.5">
            <button disabled={busy} onClick={() => { setConfirmAll(false); void send('danno:reset', '*', tr('Valori originali rimessi a tutte le armi')); }} className="rounded-lg bg-rose-600 px-3 py-1.5 text-xs font-semibold hover:bg-rose-500">{tr('Conferma')}</button>
            <button onClick={() => setConfirmAll(false)} className="rounded-lg border border-line bg-slot px-3 py-1.5 text-xs hover:bg-slot-hover">{tr('Annulla')}</button>
          </div>
        ) : (
          <button disabled={!weapons.some(isChanged)} onClick={() => setConfirmAll(true)} className="flex shrink-0 items-center gap-1.5 rounded-lg border border-line bg-slot px-3 py-1.5 text-xs hover:bg-slot-hover disabled:opacity-40"><RotateCcw size={13} /> {tr('Tutte ai valori originali')}</button>
        )}
      </div>
      {toast && <div role="status" className={`rounded-lg px-3 py-2 text-xs ${toast.ok ? 'bg-emerald-500/15 text-emerald-200' : 'bg-rose-500/15 text-rose-200'}`}>{toast.text}</div>}
      {KINDS.map(([kind, title]) => {
        const rows = weapons.filter((w) => w.kind === kind);
        if (rows.length === 0) return null;
        return (
          <section key={kind} className="rounded-xl border border-line bg-inset px-3 py-2">
            <h3 className="mb-1 text-xs font-semibold text-slate-300">{title}</h3>
            {rows.map((w) => {
              const text = drafts[w.id] ?? String(w.damage);
              const value = Number(text.replace(',', '.'));
              const valid = text.trim() !== '' && Number.isFinite(value) && value >= MIN && value <= MAX;
              const dirty = drafts[w.id] !== undefined && value !== w.damage;
              return (
                <form key={w.id} onSubmit={(e) => { e.preventDefault(); if (valid && dirty && !busy) save(w, value, w.head); }} className="flex items-center gap-3 border-t border-line/50 py-1.5 text-xs">
                  <span className="min-w-0 flex-1 truncate">{w.label}</span>
                  <label className="flex items-center gap-1.5 text-dim">
                    <input type="checkbox" checked={w.head} disabled={busy} onChange={(e) => save(w, w.damage, e.target.checked)} className="accent-accent-500" />
                    {tr('Colpo in testa mortale')}
                  </label>
                  <input value={text} inputMode="decimal" maxLength={5} aria-label={tr('Danno di {0}', w.label)} aria-invalid={!valid} onChange={(e) => setDrafts({ ...drafts, [w.id]: e.target.value })} className={`w-16 rounded-lg border bg-slot px-2 py-1 text-right font-mono tabular-nums outline-none focus:border-accent-400 ${valid ? 'border-line' : 'border-rose-400'}`} />
                  <span className="w-24 text-dim">{tr('originale {0}', w.base)}</span>
                  <button type="submit" disabled={!valid || !dirty || busy} title={valid ? undefined : tr('Il danno va da {0} a {1}', MIN, MAX)} className="flex items-center gap-1 rounded-lg bg-accent-600 px-2.5 py-1 font-semibold enabled:hover:bg-accent-500 disabled:opacity-30"><Save size={12} /> {tr('Salva')}</button>
                  <button type="button" disabled={!isChanged(w) || busy} aria-label={tr('Rimetti {0} al valore originale', w.label)} title={tr('Valore originale')} onClick={() => void send('danno:reset', w.id, tr('{0}: valore originale', w.label), w.id)} className="rounded-lg border border-line bg-slot p-1.5 enabled:hover:bg-slot-hover disabled:opacity-30"><RotateCcw size={12} /></button>
                </form>
              );
            })}
          </section>
        );
      })}
    </div>
  );
}
