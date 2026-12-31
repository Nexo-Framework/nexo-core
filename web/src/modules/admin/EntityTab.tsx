import { ScanSearch } from 'lucide-react';
import { useEffect, useState } from 'react';
import { tr } from '../../lib/i18n';
import { onNuiMessage, toMod } from '../../lib/nui';
import { closeMenu } from '../../store/ui';

/** Scheda Selettore entità dell'F10: chiude il pannello e accende la risorsa facoltativa nexo_selettore, che ha la sua scheda sullo schermo. */
export function EntityTab({ refresh }: { refresh: number }) {
  const [state, setState] = useState<'wait' | 'on' | 'off'>('wait');
  useEffect(() => onNuiMessage('selettore', () => setState('on')), []);
  useEffect(() => {
    setState('wait');
    void toMod('selettore', 'stato');
    const timer = setTimeout(() => setState((s) => (s === 'wait' ? 'off' : s)), 1500);
    return () => clearTimeout(timer);
  }, [refresh]);

  if (state !== 'on') return <p className="py-8 text-center text-xs text-dim">{state === 'off' ? tr('Il selettore è una risorsa a parte (nexo_selettore) e ora è spenta: accendila da Risorse.') : tr('Caricamento...')}</p>;
  const start = () => { closeMenu(); void toMod('selettore', 'apri'); };
  return (
    <section className="flex flex-col items-start gap-3 rounded-xl border border-line bg-inset p-4">
      <h3 className="text-sm font-semibold">{tr('Mira un oggetto e leggi tutto quello che lo riguarda')}</h3>
      <p className="max-w-[640px] text-xs leading-relaxed text-dim">{tr('Vedi modello, coordinate, rotazione, misure e punto esatto che stai mirando. Clic per scegliere, rotella per passare agli oggetti dietro o dentro, Esc per chiudere. Con Salva la scheda finisce nel file salvati.txt di nexo_selettore.')}</p>
      <button onClick={start} className="flex items-center gap-1.5 rounded-lg border border-accent-500/30 bg-accent-500/10 px-3 py-2 text-xs font-semibold text-accent-200 hover:bg-accent-500/20">
        <ScanSearch size={14} /> {tr('Inizia a mirare')}
      </button>
      <p className="text-[11px] text-dim">{tr('Si apre anche con il comando /selettore.')}</p>
    </section>
  );
}
