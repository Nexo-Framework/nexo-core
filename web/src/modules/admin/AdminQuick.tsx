import { DoorOpen, Ghost, HeartPulse, MapPin, PanelsTopLeft, ShieldCheck, Undo2, UserPlus, X } from 'lucide-react';
import { useEffect, useState, type ReactNode } from 'react';
import { tr } from '../../lib/i18n';
import { fetchNui, fetchRpc } from '../../lib/nui';
import type { AdminMe, AdminPlayer } from '../../lib/types';
import { closeMenu, notify, useUi } from '../../store/ui';

/** Effetti del noclip: 0 nuvola del gioco, 1 olografico (Catalyst). */
interface NoclipFx { in: number; out: number }
interface Quick { label: string; icon: ReactNode; perm: string; run: () => Promise<void>; on?: boolean }

/** Menu admin rapido (F11): un pannello piccolo a destra con i comandi più usati, anche con i tasti 1-5. */
export default function AdminQuick() {
  const [me, setMe] = useState<AdminMe | null>(null);
  const [players, setPlayers] = useState<AdminPlayer[]>([]);
  const [target, setTarget] = useState(0);
  const [busy, setBusy] = useState(false);
  const [fx, setFx] = useState<NoclipFx | null>(null);
  const myId = useUi((s) => s.stats.id);

  useEffect(() => {
    let alive = true;
    fetchRpc<AdminMe>('admin:me').then((r) => { if (alive) setMe(r); }, (e) => notify('error', (e as Error).message));
    fetchRpc<{ players: AdminPlayer[] }>('admin:players').then((r) => { if (alive) setPlayers(r.players); }, () => undefined);
    fetchNui<NoclipFx>('noclipFx').then((r) => { if (alive) setFx(r); }, () => undefined);
    return () => { alive = false; };
  }, []);

  const can = (perm: string) => !!me && (me.owner || me.perms.includes(perm));
  /** Esegue e, se serve tornare a guardare il gioco, chiude il menu. */
  const go = async (work: () => Promise<unknown>, done = '', close = true) => {
    if (busy) return;
    setBusy(true);
    try {
      await work();
      if (done) notify('ok', done);
      if (close) closeMenu();
    } catch (e) { notify('error', (e as Error).message); }
    setBusy(false);
  };
  const waypoint = async () => {
    const wp = await fetchNui<{ ok: boolean; x?: number; y?: number; z?: number; error?: string }>('waypoint');
    if (!wp.ok || wp.x === undefined || wp.y === undefined || wp.z === undefined) throw new Error(wp.error || tr('Metti un segnaposto sulla mappa'));
    await fetchRpc('admin:tp', `${wp.x},${wp.y},${wp.z}`);
  };
  // Noclip e segnaposto li annuncia già il server.
  const quick: Quick[] = [
    { label: me?.noclip ? tr('Spegni noclip') : tr('Accendi noclip'), icon: <Ghost size={15} />, perm: 'noclip', on: me?.noclip, run: () => go(() => fetchRpc('admin:noclip')) },
    { label: tr('Vai al segnaposto'), icon: <MapPin size={15} />, perm: 'teletrasporto', run: () => go(waypoint) },
    { label: tr('Torna indietro'), icon: <Undo2 size={15} />, perm: 'teletrasporto', run: () => go(() => fetchRpc('admin:back'), tr('Tornato al punto precedente')) },
    { label: tr('Curami'), icon: <HeartPulse size={15} />, perm: 'giocatori', run: () => go(() => fetchRpc('admin:heal', '', myId), tr('Vita piena')) },
    { label: tr('Torna in lobby'), icon: <DoorOpen size={15} />, perm: 'giocatori', run: () => go(() => fetchRpc('admin:lobby', '', myId)) },
  ].filter((q) => can(q.perm));

  useEffect(() => {
    const onKey = (e: KeyboardEvent) => {
      if (e.key === 'F11') { e.preventDefault(); closeMenu(); return; }
      if (e.target instanceof HTMLSelectElement || e.repeat) return;
      const q = quick[Number(e.key) - 1];
      if (q) { e.preventDefault(); void q.run(); }
    };
    window.addEventListener('keydown', onKey);
    return () => window.removeEventListener('keydown', onKey);
  });

  const chooseFx = (side: keyof NoclipFx, value: number) => void fetchNui<NoclipFx>('noclipFx', { [side]: value }).then(setFx, (e) => notify('error', (e as Error).message));
  const others = players.filter((p) => p.id !== myId);
  const who = others.find((p) => p.id === target);
  const onPlayer = (action: string, done: string) => who && void go(() => fetchRpc(`admin:${action}`, '', who.id), `${who.name}: ${done}`, action === 'goto');
  const small = 'flex items-center justify-center gap-1.5 rounded-lg border border-line bg-slot px-2 py-1.5 text-[11px] enabled:hover:bg-slot-hover disabled:opacity-35';

  return (
    <div className="ui-panel ui-panel--solid menu-enter fixed right-6 top-1/2 w-[260px] -translate-y-1/2 p-3" style={{ position: 'fixed' }}>
      <header className="mb-2 flex items-center gap-2 text-xs font-semibold">
        <ShieldCheck size={15} className="text-accent-300" />
        <span className="flex-1">{tr('Admin rapido')}</span>
        <button onClick={closeMenu} aria-label={tr('Chiudi')} className="flex items-center gap-1 text-[10px] font-normal text-dim hover:text-main"><kbd className="font-mono">F11</kbd><X size={13} /></button>
      </header>
      {!me && <p className="py-4 text-center text-xs text-dim">{tr('Caricamento...')}</p>}
      <div className="flex flex-col gap-1">
        {quick.map((q, i) => (
          <button key={q.label} disabled={busy} onClick={() => void q.run()} className={`flex items-center gap-2 rounded-lg border px-2.5 py-1.5 text-left text-xs disabled:opacity-60 ${q.on ? 'border-amber-400/40 bg-amber-500/20 text-amber-100' : 'border-line bg-slot enabled:hover:bg-slot-hover'}`}>
            {q.icon}<span className="flex-1">{q.label}</span><kbd className="font-mono text-[10px] text-faint">{i + 1}</kbd>
          </button>
        ))}
      </div>
      {fx && can('noclip') && (
        <div className="mt-2 border-t border-line pt-2">
          <p className="mb-1.5 text-[11px] text-dim">{tr('Effetto del noclip')}</p>
          {([['in', tr('Entrata')], ['out', tr('Uscita')]] as const).map(([side, label]) => (
            <div key={side} role="group" aria-label={label} className="mb-1 flex items-center gap-1 text-[11px]">
              <span className="w-12">{label}</span>
              {[tr('Nuvola'), tr('Olografico')].map((name, value) => (
                <button key={name} aria-pressed={fx[side] === value} onClick={() => chooseFx(side, value)} className={`flex-1 rounded-lg border px-2 py-1 ${fx[side] === value ? 'border-accent-400 bg-accent-500/20 text-accent-200' : 'border-line bg-slot text-dim hover:bg-slot-hover hover:text-main'}`}>{name}</button>
              ))}
            </div>
          ))}
        </div>
      )}
      {(can('teletrasporto') || can('giocatori')) && (
        <div className="mt-2 border-t border-line pt-2">
          <select value={target} onChange={(e) => setTarget(Number(e.target.value))} aria-label={tr('Scegli un giocatore')} className="mb-1.5 w-full rounded-lg border border-line bg-slate-900 px-2 py-1.5 text-xs outline-none focus:border-accent-400">
            <option value={0}>{others.length ? tr('Scegli un giocatore') : tr('Nessun altro giocatore')}</option>
            {others.map((p) => <option key={p.id} value={p.id}>{p.name} ({p.id})</option>)}
          </select>
          <div className="grid grid-cols-2 gap-1">
            {can('teletrasporto') && <button disabled={!who || busy} onClick={() => onPlayer('goto', tr('raggiunto'))} className={small}><MapPin size={13} />{tr('Raggiungi')}</button>}
            {can('teletrasporto') && <button disabled={!who || busy} onClick={() => onPlayer('bring', tr('portato qui'))} className={small}><UserPlus size={13} />{tr('Porta qui')}</button>}
            {can('giocatori') && <button disabled={!who || busy} onClick={() => onPlayer('heal', tr('curato'))} className={small}><HeartPulse size={13} />{tr('Cura')}</button>}
            {can('giocatori') && <button disabled={!who || busy} onClick={() => onPlayer('lobby', tr('rimandato alla lobby'))} className={small}><DoorOpen size={13} />{tr('Manda in lobby')}</button>}
          </div>
        </div>
      )}
      <button onClick={() => void fetchRpc('admin:open').catch((e: Error) => notify('error', e.message))} className="mt-2 flex w-full items-center justify-center gap-1.5 rounded-lg py-1.5 text-[11px] text-dim hover:bg-slot hover:text-main"><PanelsTopLeft size={13} />{tr('Pannello completo (F10)')}</button>
    </div>
  );
}
