import { FlaskConical, Hand, RefreshCw } from 'lucide-react';
import { tr } from '../../lib/i18n';
import { fetchNui } from '../../lib/nui';
import type { Bag } from '../../lib/types';
import { notify } from '../../store/ui';

/** Laboratorio della lobby: le funzioni dell'inventario pronte per le modalità che le vorranno, provate con oggetti finti. */
export function LabBar({ lab, call }: { lab: NonNullable<Bag['lab']>; call: (name: string, s?: string, n?: number) => Promise<Bag | null> }) {
  const openEditor = () => void fetchNui<{ ok: boolean; error?: string }>('openMenu', { menu: 'handedit' }).then((r) => { if (!r.ok) notify('warn', r.error ?? tr('Errore')); });
  return (
    <div className="lab-bar">
      <FlaskConical className="lab-icon" /><p>{tr('Oggetti finti: qui non perdi e non guadagni niente.')}</p>
      <Switch on={lab.discover} label={tr('Scoperta graduale')} onClick={() => void call('inv:set', 'scoperta', lab.discover ? 0 : 1)} />
      <Switch on={lab.pockets} label={tr('Limite delle Tasche')} onClick={() => void call('inv:set', 'tasche', lab.pockets ? 0 : 1)} />
      <button className="mini-btn" onClick={() => void call('inv:new')}><RefreshCw size={14} />{tr('Nuova cassa')}</button>
      {lab.editor && <button className="mini-btn primary" onClick={openEditor}><Hand size={14} />{tr('Oggetti in mano')}</button>}
    </div>
  );
}

function Switch({ on, label, onClick }: { on: boolean; label: string; onClick: () => void }) {
  return <button role="switch" aria-checked={on} className={`lab-switch ${on ? 'on' : ''}`} onClick={onClick}><i />{label}</button>;
}
