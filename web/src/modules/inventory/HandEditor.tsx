import { Copy, RotateCcw, Save, Search, Undo2 } from 'lucide-react';
import { useEffect, useMemo, useRef, useState } from 'react';
import { tr } from '../../lib/i18n';
import { stackDef } from '../../lib/items';
import { fetchNui, fetchRpc } from '../../lib/nui';
import { closeMenu } from '../../store/ui';
import { ItemIcon } from './parts';
import './inventory.css';

interface Row { id: string; name: string; label: string; values: string; defaults: string; model: string; changed: boolean }
interface Pose { n: number[]; hand: 'L' | 'R'; model: string }
const AXES = [
  { key: 'X', label: tr('Destra e sinistra'), max: 0.5, step: 0.005 }, { key: 'Y', label: tr('Avanti e indietro'), max: 0.5, step: 0.005 }, { key: 'Z', label: tr('Su e giù'), max: 0.5, step: 0.005 },
  { key: 'X', label: tr('Rotazione'), max: 360, step: 1 }, { key: 'Y', label: tr('Rotazione'), max: 360, step: 1 }, { key: 'Z', label: tr('Rotazione'), max: 360, step: 1 },
];
const parse = (t: string): Pose => { const p = t.split(';'); return { n: p.slice(0, 6).map(Number), hand: p[6] === 'R' ? 'R' : 'L', model: p[7] ?? '' }; };
const pack = (p: Pose) => [...p.n.map((v, i) => Number(v.toFixed(i < 3 ? 3 : 1))), p.hand, p.model].join(';');

/** Posizione e modello degli oggetti in mano, con anteprima sul personaggio. Salvare vale per tutti: lo può fare solo lo staff. */
export default function HandEditor() {
  const [rows, setRows] = useState<Row[]>([]);
  const [id, setId] = useState('');
  const [pose, setPose] = useState<Pose | null>(null);
  const [kind, setKind] = useState<'u' | 'h'>('u');
  const [query, setQuery] = useState('');
  const [view, setView] = useState({ angle: 20, distance: 130 });
  const [offer, setOffer] = useState(true);
  const [badModel, setBadModel] = useState(false);
  const [message, setMessage] = useState<{ ok: boolean; text: string } | null>(null);
  const [saving, setSaving] = useState(false);
  const row = rows.find((r) => r.id === id);
  const shown = useMemo(() => rows.filter((r) => r.id.startsWith(kind) && r.label.toLowerCase().includes(query.trim().toLowerCase())), [rows, kind, query]);

  const choose = (r: Row) => { setId(r.id); setPose(parse(r.values)); setMessage(null); };
  useEffect(() => {
    fetchRpc<{ items: Row[] }>('admin:handList').then((r) => { setRows(r.items); const first = r.items[0]; if (first) choose(first); }).catch((e: Error) => setMessage({ ok: false, text: e.message }));
  }, []);

  // Anteprima: al massimo una richiesta ogni 40 ms mentre si trascina un cursore.
  const values = pose ? pack(pose) : '';
  const turn = useRef(0);
  useEffect(() => {
    if (!values) return;
    const mine = ++turn.current;
    const t = setTimeout(() => void fetchNui<{ ok: boolean; model?: boolean }>('handPreview', { code: id, values, offer, ...view }).then((r) => { if (mine === turn.current) setBadModel(r.model === false); }).catch(() => undefined), 40);
    return () => clearTimeout(t);
  }, [id, values, offer, view]);

  const changed = !!row && values !== row.values;
  const save = async () => {
    if (!pose || !row || saving) return;
    setSaving(true);
    try {
      const r = await fetchRpc<{ items: Row[] }>('admin:handSave', `${row.id}|${values}`);
      setRows(r.items);
      const now = r.items.find((x) => x.id === row.id);
      if (now) setPose(parse(now.values));
      setMessage({ ok: true, text: tr('Salvato per tutti.') });
    } catch (e) { setMessage({ ok: false, text: (e as Error).message }); }
    setSaving(false);
  };
  const copy = () => {
    const area = document.createElement('textarea');
    area.value = `${id}|${values}`;
    document.body.appendChild(area); area.select();
    const ok = document.execCommand('copy');
    area.remove();
    setMessage({ ok, text: ok ? tr('Valori copiati.') : tr('Copia non riuscita.') });
  };
  const axis = (i: number, v: number) => { if (pose && Number.isFinite(v)) { setMessage(null); setPose({ ...pose, n: pose.n.map((x, k) => (k === i ? Math.max(-AXES[i]!.max, Math.min(AXES[i]!.max, v)) : x)) }); } };

  return (
    <aside className="inv hand-edit">
      <header><div><h2>{tr('Oggetti in mano')}</h2><p>{tr("L'anteprima la vedi solo tu. Salvando vale per tutti.")}</p></div><button className="close-btn" onClick={closeMenu}><kbd>ESC</kbd>{tr('Chiudi')}</button></header>
      <div className="he-tabs">{([['u', tr('Mentre lo usi')], ['h', tr('Quando lo dai')]] as const).map(([k, label]) => (
        <button key={k} className={kind === k ? 'active' : ''} aria-pressed={kind === k} onClick={() => { setKind(k); setQuery(''); const first = rows.find((r) => r.id.startsWith(k)); if (first) choose(first); }}>{label}</button>
      ))}</div>
      <label className="search-box"><Search /><input value={query} onChange={(e) => setQuery(e.target.value)} placeholder={tr('Cerca un oggetto…')} /></label>
      <div className="he-items">{shown.map((r) => (
        <button key={r.id} className={r.id === id ? 'active' : ''} onClick={() => choose(r)}><ItemIcon item={{ name: r.name, count: 1 }} def={stackDef({ name: r.name, count: 1, label: r.label })} /><span>{r.label}</span>{r.changed && <i title={tr('Cambiato')} />}</button>
      ))}{rows.length > 0 && shown.length === 0 && <p>{tr('Nessun oggetto')}</p>}</div>
      {pose && row && (
        <div className="he-body">
          <div className="he-tabs">{([['L', tr('Mano sinistra')], ['R', tr('Mano destra')]] as const).map(([h, label]) => <button key={h} className={pose.hand === h ? 'active' : ''} aria-pressed={pose.hand === h} onClick={() => setPose({ ...pose, hand: h })}>{label}</button>)}</div>
          <label className="he-model"><span>{tr('Modello di GTA')}</span><input value={pose.model} placeholder={row.model} spellCheck={false} maxLength={60} onChange={(e) => setPose({ ...pose, model: e.target.value.toLowerCase().replace(/[^a-z0-9_-]/g, '') })} />
            {badModel && <em>{tr('Il gioco non conosce questo modello.')}</em>}</label>
          {AXES.map((a, i) => (
            <div key={i}>
              {i % 3 === 0 && <h3>{i ? tr('Rotazione (gradi)') : tr('Posizione (metri)')}</h3>}
              <div className="he-row"><span title={a.label}>{a.key}</span>
                <input type="range" min={-a.max} max={a.max} step={a.step} value={pose.n[i]} aria-label={`${a.label} ${a.key}`} onChange={(e) => axis(i, Number(e.target.value))} />
                <input type="number" min={-a.max} max={a.max} step={a.step} value={pose.n[i]} aria-label={`${a.label} ${a.key}`} onChange={(e) => axis(i, e.target.valueAsNumber)} /></div>
            </div>
          ))}
          <h3>{tr('Visuale')}</h3>
          <div className="he-row wide"><span>{tr('Giro')}</span><input type="range" min={-180} max={180} value={view.angle} aria-label={tr('Giro')} onChange={(e) => setView({ ...view, angle: Number(e.target.value) })} /></div>
          <div className="he-row wide"><span>{tr('Distanza')}</span><input type="range" min={60} max={300} value={view.distance} aria-label={tr('Distanza')} onChange={(e) => setView({ ...view, distance: Number(e.target.value) })} /></div>
          {kind === 'h' && <button role="switch" aria-checked={offer} className={`lab-switch ${offer ? 'on' : ''}`} onClick={() => setOffer(!offer)}><i />{tr('Braccio disteso, come quando lo porgi')}</button>}
        </div>
      )}
      <p className={`he-message ${message?.ok ? 'ok' : ''}`} role="status">{message?.text}</p>
      <footer>
        <button className="action-btn primary" disabled={!changed || saving || badModel} onClick={() => void save()}><Save size={15} />{tr('Salva per tutti')}</button>
        <button className="action-btn" disabled={!changed} onClick={() => row && setPose(parse(row.values))}><Undo2 size={15} />{tr('Annulla modifiche')}</button>
        <button className="action-btn" disabled={!row || values === row.defaults} onClick={() => row && setPose(parse(row.defaults))}><RotateCcw size={15} />{tr('Di fabbrica')}</button>
        <button className="action-btn" disabled={!row} onClick={copy}><Copy size={15} />{tr('Copia valori')}</button>
      </footer>
    </aside>
  );
}
