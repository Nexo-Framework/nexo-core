import { Ban, Briefcase, Coins, HeartPulse, Monitor, Package, Play, RefreshCw, ShieldCheck, UserCheck, UserMinus, Users, Zap } from 'lucide-react';
import { useEffect, useState, type ReactNode } from 'react';
import { fetchRpc } from '../../lib/nui';
import { ITEM_NAMES, itemDef } from '../../lib/items';
import type { AdminPlayer, AllowedList, BanList, ResourceInfo } from '../../lib/types';
import { tr } from '../../lib/i18n';

const JOBS = [
  { id: 'nessuno', label: tr('Nessuno') },
  { id: 'corriere', label: tr('Corriere') },
  { id: 'netturbino', label: tr('Netturbino') },
  { id: 'taxi', label: tr('Tassista') },
  { id: 'meccanico', label: tr('Meccanico') },
  { id: 'medico', label: tr('Medico') },
  { id: 'police', label: tr('Polizia') },
];
const CARS = ['futo', 'sultan', 'elegy2', 'dominator', 'banshee', 'feltzer2', 'ruiner', 'penumbra', 'fusilade', 'sabregt'];
const SCREEN_WIDTHS = [4, 6, 8, 10, 12, 16];
const BAN_DAYS = [
  { value: '0', label: tr('Per sempre') },
  { value: '1', label: tr('1 giorno') },
  { value: '7', label: tr('7 giorni') },
  { value: '30', label: tr('30 giorni') },
];
const REASONS = [tr('Insulti'), tr('Cheat'), tr('RDM'), tr('Bug abuse')];
const CONSOLE_CMDS: { cmd: string; label: string; perm?: string }[] = [
  { cmd: 'stato', label: tr('Stato del server') },
  { cmd: 'salva', label: tr('Salva e backup') },
  { cmd: 'movimenti', label: tr('Movimenti') },
  { cmd: 'azioni', label: tr('Azioni') },
  { cmd: 'kvp', label: tr('Misura KVP') },
  { cmd: 'bans', label: tr('Ban attivi'), perm: 'moderazione' },
  { cmd: 'approvati', label: tr('Approvati'), perm: 'accessi' },
  { cmd: 'accessi', label: tr('Regole accessi'), perm: 'accessi' },
  { cmd: 'refresh', label: tr('Rileggi risorse') },
];
const RES_ACTIONS: { value: 'start' | 'stop' | 'restart' | 'ensure'; label: string }[] = [
  { value: 'start', label: tr('Avvia') },
  { value: 'stop', label: tr('Ferma') },
  { value: 'restart', label: tr('Riavvia') },
  { value: 'ensure', label: tr('Avvia o riavvia') },
];

/** Scheda Comandi dell'F10: moduli pronti per ogni comando (liste, pulsanti, quantità) senza dover scrivere la sintassi.
 *  `can(perm)` dice quali moduli mostrare in base ai permessi dello staff (il server li ricontrolla comunque). */
export function CommandsTab({ can }: { can: (perm: string) => boolean }) {
  const [players, setPlayers] = useState<AdminPlayer[]>([]);
  const [bans, setBans] = useState<BanList['bans']>([]);
  const [allowed, setAllowed] = useState<AllowedList['allowed']>([]);
  const [resources, setResources] = useState<ResourceInfo[]>([]);
  const [target, setTarget] = useState(0);
  const [item, setItem] = useState(ITEM_NAMES[0]);
  const [qty, setQty] = useState(1);
  const [job, setJob] = useState('corriere');
  const [grade, setGrade] = useState(0);
  const [screen, setScreen] = useState('8');
  const [banDays, setBanDays] = useState('7');
  const [banReason, setBanReason] = useState('');
  const [unban, setUnban] = useState('');
  const [allowId, setAllowId] = useState('');
  const [disallow, setDisallow] = useState('');
  const [resource, setResource] = useState('');
  const [resAction, setResAction] = useState<'start' | 'stop' | 'restart' | 'ensure'>('restart');
  const [car, setCar] = useState('elegy2');
  const [report, setReport] = useState('');
  const [free, setFree] = useState('');
  const [busy, setBusy] = useState(false);
  const [output, setOutput] = useState('');
  const [toast, setToast] = useState<{ ok: boolean; text: string } | null>(null);

  const load = async () => {
    try {
      const [p, b, a, r] = await Promise.all([
        fetchRpc<{ players: AdminPlayer[] }>('admin:players'),
        can('moderazione') ? fetchRpc<BanList>('admin:bans') : Promise.resolve(null),
        can('accessi') ? fetchRpc<AllowedList>('admin:allowed') : Promise.resolve(null),
        can('risorse') ? fetchRpc<{ resources: ResourceInfo[] }>('admin:resources') : Promise.resolve(null),
      ]);
      setPlayers(p.players);
      if (b) setBans(b.bans);
      if (a) setAllowed(a.allowed);
      if (r) setResources(r.resources.filter((x) => !x.protected));
      setTarget((cur) => p.players.some((x) => x.id === cur) ? cur : 0); // si sceglie sempre a mano: niente soldi o ban al primo della lista
      if (b) setUnban((cur) => b.bans.some((x) => x.license === cur) ? cur : (b.bans[0]?.license ?? ''));
      if (a) setDisallow((cur) => a.allowed.some((x) => x.id === cur) ? cur : (a.allowed[0]?.id ?? ''));
      if (r) setResource((cur) => r.resources.some((x) => x.name === cur) ? cur : (r.resources.find((x) => x.name === 'ench_arena')?.name ?? ''));
    } catch (e) {
      setToast({ ok: false, text: (e as Error).message });
    }
  };
  useEffect(() => { void load(); /* eslint-disable-next-line react-hooks/exhaustive-deps */ }, []);

  const run = async (line: string, done?: string): Promise<boolean> => {
    if (busy) return false;
    setBusy(true);
    setToast(null);
    setOutput('');
    try {
      const r = await fetchRpc<{ output?: string }>('admin:command', line);
      if (r.output?.includes('\n')) setOutput(r.output);
      setToast({ ok: true, text: done ?? (r.output && !r.output.includes('\n') ? r.output : tr('Comando eseguito: {0}', line)) });
      return true;
    } catch (e) {
      setToast({ ok: false, text: (e as Error).message });
      return false;
    } finally {
      setBusy(false);
    }
  };

  const p = players.find((x) => x.id === target);
  const pName = p?.name ?? tr('Nessun giocatore');
  const noPlayer = target <= 0;
  const money = (delta: number) => void run(`soldi ${target} ${delta}`, tr('{0}: {1} $', pName, (delta > 0 ? '+' : '') + delta));
  const resourceGo = async () => {
    const cmd = `${resAction} ${resource}`;
    if (await run(cmd, tr('Risorsa {0}: {1}', resource, RES_ACTIONS.find((a) => a.value === resAction)?.label ?? resAction))) setTimeout(() => void load(), 900);
  };

  return (
    <div className="flex max-h-[540px] flex-col gap-3 overflow-y-auto pr-1">
      <div className="flex items-center gap-2 rounded-xl border border-white/10 bg-black/20 p-3">
        <Users size={15} className="shrink-0 text-emerald-300" />
        <span className="text-xs font-semibold">{tr('Giocatore')}</span>
        <select value={target} onChange={(e) => setTarget(Number(e.target.value))} className="min-w-0 flex-1 rounded-lg border border-white/10 bg-slate-900 px-2.5 py-1.5 text-xs outline-none focus:border-emerald-400">
          <option value={0}>{players.length === 0 ? tr('Nessun giocatore online') : tr('Scegli un giocatore')}</option>
          {players.map((x) => <option key={x.id} value={x.id}>#{x.id} · {x.name} · {x.mode}</option>)}
        </select>
        <button onClick={() => void load()} title={tr('Aggiorna elenchi')} className="rounded-lg border border-white/10 bg-white/5 p-1.5 hover:bg-white/10"><RefreshCw size={13} /></button>
      </div>

      <div className="grid grid-cols-2 gap-3">
        {can('economia') && <Card icon={<Coins size={14} />} title={tr('Soldi')}>
          <div className="grid grid-cols-4 gap-1.5">
            {[-500, -100, -10, 10, 100, 500, 1000].map((v) => (
              <button key={v} disabled={busy || noPlayer} onClick={() => money(v)} className={`rounded-lg border px-2 py-1.5 text-[11px] font-semibold disabled:opacity-40 ${v > 0 ? 'border-emerald-500/30 bg-emerald-500/10 text-emerald-200 hover:bg-emerald-500/20' : 'border-rose-500/30 bg-rose-500/10 text-rose-200 hover:bg-rose-500/20'}`}>{v > 0 ? `+${v}` : v}</button>
            ))}
          </div>
        </Card>}

        {can('economia') && <Card icon={<Package size={14} />} title={tr('Oggetto')}>
          <div className="flex items-center gap-2">
            <select value={item} onChange={(e) => setItem(e.target.value)} className="min-w-0 flex-1 rounded-lg border border-white/10 bg-slate-900 px-2 py-1.5 text-xs outline-none focus:border-emerald-400">
              {ITEM_NAMES.map((n) => <option key={n} value={n}>{itemDef(n).label}</option>)}
            </select>
            <Num value={qty} onChange={setQty} min={1} max={100} />
            <Action disabled={busy || noPlayer} onClick={() => void run(`dai ${target} ${item} ${qty}`, tr('{0}: {1} x{2}', pName, itemDef(item).label, qty))}>{tr('Dai')}</Action>
          </div>
        </Card>}

        {can('economia') && <Card icon={<Zap size={14} />} title={tr('Esperienza')}>
          <div className="flex gap-1.5">
            {[100, 500, 1000].map((v) => (
              <button key={v} disabled={busy || noPlayer} onClick={() => void run(`xp ${target} ${v}`, tr('{0}: +{1} XP', pName, v))} className="flex-1 rounded-lg border border-emerald-500/30 bg-emerald-500/10 px-2 py-1.5 text-[11px] font-semibold text-emerald-200 hover:bg-emerald-500/20 disabled:opacity-40">+{v} XP</button>
            ))}
          </div>
        </Card>}

        {can('economia') && <Card icon={<Briefcase size={14} />} title={tr('Lavoro')}>
          <div className="flex items-center gap-2">
            <select value={job} onChange={(e) => setJob(e.target.value)} className="min-w-0 flex-1 rounded-lg border border-white/10 bg-slate-900 px-2 py-1.5 text-xs outline-none focus:border-emerald-400">
              {JOBS.map((j) => <option key={j.id} value={j.id}>{j.label}</option>)}
            </select>
            <span className="text-[11px] text-slate-400">{tr('Grado')}</span>
            <Num value={grade} onChange={setGrade} min={0} max={3} />
            <Action disabled={busy || noPlayer} onClick={() => void run(`lavoro ${target} ${job} ${grade}`, tr('{0}: lavoro {1}', pName, JOBS.find((j) => j.id === job)?.label ?? job))}>{tr('Assegna')}</Action>
          </div>
        </Card>}

        <Card icon={<Monitor size={14} />} title={tr('Maxischermo')}>
          <div className="flex items-center gap-2">
            <select value={screen} onChange={(e) => setScreen(e.target.value)} className="rounded-lg border border-white/10 bg-slate-900 px-2 py-1.5 text-xs outline-none focus:border-emerald-400">
              {SCREEN_WIDTHS.map((w) => <option key={w} value={String(w)}>{w} m</option>)}
            </select>
            <Action disabled={busy} onClick={() => void run(`schermo ${screen}`, tr('Maxischermo piazzato'))}>{tr('Piazza')}</Action>
            <button disabled={busy} onClick={() => void run('schermo via', tr('Maxischermo tolto'))} className="rounded-lg border border-rose-500/30 bg-rose-500/10 px-3 py-1.5 text-xs text-rose-200 hover:bg-rose-500/20 disabled:opacity-40">{tr('Togli')}</button>
          </div>
        </Card>

        <Card icon={<HeartPulse size={14} />} title={tr('Personaggio e soccorso')}>
          <div className="flex flex-wrap gap-1.5">
            <Action disabled={busy} onClick={() => void run('/skin', tr('Comando eseguito: {0}', '/skin'))}>{tr('Rifai personaggio (/skin)')}</Action>
            <Action disabled={busy} onClick={() => void run('/soccorso', tr('Soccorso chiamato'))}>{tr('Chiama soccorso (/soccorso)')}</Action>
            <select value={car} onChange={(e) => setCar(e.target.value)} className="rounded-lg border border-white/10 bg-slate-900 px-2 py-1 text-[11px] outline-none focus:border-emerald-400">
              {CARS.map((c) => <option key={c} value={c}>{c}</option>)}
            </select>
            <Action disabled={busy} onClick={() => void run(`/auto ${car}`, tr('Auto Drift: {0}', car))}>{tr('Cambia auto')}</Action>
          </div>
        </Card>
      </div>

      <section className="rounded-xl border border-white/10 bg-black/20 p-3">
        <h2 className="mb-2 text-[11px] font-semibold uppercase tracking-wide text-slate-400">{tr('Segnalazione e moderazione')}</h2>
        <div className="grid grid-cols-2 gap-3">
          <Card icon={<HeartPulse size={14} />} title={tr('Invia segnalazione (/report)')}>
            <div className="flex gap-2">
              <input value={report} onChange={(e) => setReport(e.target.value.slice(0, 200))} placeholder={tr('Motivo della segnalazione')} className="min-w-0 flex-1 rounded-lg border border-white/10 bg-black/30 px-2 py-1.5 text-xs outline-none focus:border-emerald-400" />
              <Action disabled={busy || !report.trim()} onClick={async () => { if (await run(`/report ${report.trim()}`, tr('Segnalazione inviata'))) setReport(''); }}>{tr('Invia')}</Action>
            </div>
          </Card>

          {can('moderazione') && <Card icon={<Ban size={14} />} title={tr('Banna giocatore')}>
            <div className="flex flex-col gap-1.5">
              <div className="flex gap-2">
                <select value={banDays} onChange={(e) => setBanDays(e.target.value)} className="rounded-lg border border-white/10 bg-slate-900 px-2 py-1.5 text-xs outline-none focus:border-rose-400">
                  {BAN_DAYS.map((d) => <option key={d.value} value={d.value}>{d.label}</option>)}
                </select>
                <input value={banReason} onChange={(e) => setBanReason(e.target.value.slice(0, 160))} placeholder={tr('Motivo del ban')} className="min-w-0 flex-1 rounded-lg border border-white/10 bg-black/30 px-2 py-1.5 text-xs outline-none focus:border-rose-400" />
              </div>
              <div className="flex flex-wrap items-center gap-1.5">
                {REASONS.map((r) => <button key={r} onClick={() => setBanReason(r)} className="rounded-md border border-white/10 bg-white/5 px-2 py-0.5 text-[10px] text-slate-300 hover:bg-white/10">{r}</button>)}
                <button disabled={busy || noPlayer || !banReason.trim()} onClick={async () => { if (await run(`ban ${target} ${banDays} ${banReason.trim()}`, tr('{0}: bannato', pName))) { setBanReason(''); void load(); } }} className="ml-auto rounded-lg border border-rose-500/30 bg-rose-500/10 px-3 py-1 text-[11px] font-semibold text-rose-200 hover:bg-rose-500/20 disabled:opacity-40">{tr('Banna')}</button>
              </div>
            </div>
          </Card>}

          {can('moderazione') && <Card icon={<UserMinus size={14} />} title={tr('Revoca ban e scarcerazione')}>
            <div className="flex flex-col gap-1.5">
              <div className="flex gap-2">
                <select value={unban} onChange={(e) => setUnban(e.target.value)} disabled={!bans.length} className="min-w-0 flex-1 rounded-lg border border-white/10 bg-slate-900 px-2 py-1.5 text-xs outline-none focus:border-emerald-400 disabled:opacity-40">
                  {!bans.length && <option value="">{tr('Nessun ban attivo')}</option>}
                  {bans.map((b) => <option key={b.license} value={b.license}>{b.license} · {b.reason}</option>)}
                </select>
                <button disabled={busy || !unban} onClick={async () => { if (await run(`unban ${unban}`, tr('Ban revocato: {0}', unban))) void load(); }} className="rounded-lg border border-white/10 bg-white/5 px-3 py-1.5 text-xs hover:bg-white/10 disabled:opacity-40">{tr('Revoca')}</button>
              </div>
              <div className="flex gap-2">
                <button disabled={busy || noPlayer} onClick={() => void run(`scarcera ${target}`, tr('{0}: scarcerato', pName))} className="flex-1 rounded-lg border border-white/10 bg-white/5 px-3 py-1.5 text-xs hover:bg-white/10 disabled:opacity-40">{tr('Scarcera il giocatore scelto')}</button>
              </div>
            </div>
          </Card>}

          {can('accessi') && <Card icon={<UserCheck size={14} />} title={tr('Lista approvati')}>
            <div className="flex flex-col gap-1.5">
              <div className="flex gap-2">
                <input value={allowId} onChange={(e) => setAllowId(e.target.value.slice(0, 90))} placeholder={tr('Licenza, steam:... o ID Discord')} className="min-w-0 flex-1 rounded-lg border border-white/10 bg-black/30 px-2 py-1.5 text-xs outline-none focus:border-emerald-400" />
                <button disabled={busy || !allowId.trim()} onClick={async () => { if (await run(`approva ${allowId.trim()}`, tr('Approvato: {0}', allowId.trim()))) { setAllowId(''); void load(); } }} className="rounded-lg bg-emerald-500 px-3 py-1.5 text-xs font-semibold text-emerald-950 hover:bg-emerald-400 disabled:opacity-40">{tr('Approva')}</button>
              </div>
              <div className="flex gap-2">
                <select value={disallow} onChange={(e) => setDisallow(e.target.value)} disabled={!allowed.length} className="min-w-0 flex-1 rounded-lg border border-white/10 bg-slate-900 px-2 py-1.5 text-xs outline-none focus:border-emerald-400 disabled:opacity-40">
                  {!allowed.length && <option value="">{tr('Nessuno in lista')}</option>}
                  {allowed.map((a) => <option key={a.id} value={a.id}>{a.name || a.id} · {a.id}</option>)}
                </select>
                <button disabled={busy || !disallow} onClick={async () => { if (await run(`disapprova ${disallow}`, tr('Tolto dalla lista: {0}', disallow))) void load(); }} className="rounded-lg border border-white/10 bg-white/5 px-3 py-1.5 text-xs hover:bg-white/10 disabled:opacity-40">{tr('Togli')}</button>
              </div>
            </div>
          </Card>}
        </div>
      </section>

      <section className="rounded-xl border border-white/10 bg-black/20 p-3">
        <h2 className="mb-2 text-[11px] font-semibold uppercase tracking-wide text-slate-400">{tr('Console, registri e risorse')}</h2>
        <div className="grid grid-cols-2 gap-3">
          <Card icon={<ShieldCheck size={14} />} title={tr('Registri e stato')}>
            <div className="flex flex-wrap gap-1.5">
              {CONSOLE_CMDS.filter((c) => !c.perm || can(c.perm)).map((c) => (
                <button key={c.cmd} disabled={busy} onClick={() => void run(c.cmd, tr('Comando eseguito: {0}', c.cmd))} className="rounded-lg border border-white/10 bg-white/5 px-2.5 py-1.5 text-[11px] hover:bg-white/10 disabled:opacity-40">{c.label}</button>
              ))}
              <button disabled={busy || noPlayer} onClick={() => void run(`esempio ${target}`, tr('Comando eseguito: {0}', `esempio ${target}`))} className="rounded-lg border border-white/10 bg-white/5 px-2.5 py-1.5 text-[11px] hover:bg-white/10 disabled:opacity-40">{tr('Esempio')}</button>
            </div>
          </Card>

          {can('risorse') && <Card icon={<Play size={14} />} title={tr('Risorse')}>
            <div className="flex flex-col gap-1.5">
              <div className="flex gap-2">
                <select value={resource} onChange={(e) => setResource(e.target.value)} className="min-w-0 flex-1 rounded-lg border border-white/10 bg-slate-900 px-2 py-1.5 text-xs outline-none focus:border-emerald-400">
                  {resources.map((r) => <option key={r.name} value={r.name}>{r.name} · {r.state}</option>)}
                </select>
                <select value={resAction} onChange={(e) => setResAction(e.target.value as typeof resAction)} className="rounded-lg border border-white/10 bg-slate-900 px-2 py-1.5 text-xs outline-none focus:border-emerald-400">
                  {RES_ACTIONS.map((a) => <option key={a.value} value={a.value}>{a.label}</option>)}
                </select>
                <button disabled={busy || !resource} onClick={() => void resourceGo()} className="rounded-lg bg-emerald-500 px-3 py-1.5 text-xs font-semibold text-emerald-950 hover:bg-emerald-400 disabled:opacity-40">{tr('Esegui')}</button>
              </div>
            </div>
          </Card>}
        </div>
      </section>

      <details className="rounded-xl border border-white/10 bg-black/20 p-3 text-xs">
        <summary className="cursor-pointer font-semibold text-slate-300">{tr('Comando libero (avanzato)')}</summary>
        <form onSubmit={(e) => { e.preventDefault(); if (free.trim()) void run(free.trim()); }} className="mt-2 flex gap-2">
          <input value={free} onChange={(e) => setFree(e.target.value.slice(0, 300))} placeholder={tr('Per esempio: soldi 1 500, /skin, restart ench_arena')} className="min-w-0 flex-1 rounded-lg border border-white/10 bg-black/30 px-2.5 py-1.5 font-mono text-xs outline-none focus:border-emerald-400" />
          <button type="submit" disabled={busy || !free.trim()} className="rounded-lg border border-white/10 bg-white/5 px-3 py-1.5 hover:bg-white/10 disabled:opacity-40">{tr('Esegui')}</button>
        </form>
      </details>

      {(output || toast) && <div className="sticky bottom-0 flex shrink-0 flex-col gap-2 rounded-xl bg-slate-950 shadow-[0_-12px_24px_rgba(2,6,23,0.9)]">
      {output && (
        <div className="rounded-xl border border-white/10 p-3">
          <div className="mb-1.5 flex items-center justify-between text-xs font-semibold text-slate-200">{tr('Risposta del server')}<button type="button" onClick={() => setOutput('')} className="rounded-md border border-white/10 bg-white/5 px-2 py-0.5 text-[11px] font-normal hover:bg-white/10">{tr('Chiudi')}</button></div>
          <pre className="max-h-48 overflow-auto whitespace-pre-wrap break-words font-mono text-[11px] leading-relaxed text-slate-300">{output}</pre>
        </div>
      )}
      {toast && <div className={`whitespace-pre-wrap rounded-lg px-3 py-2 text-xs ${toast.ok ? 'bg-emerald-500/15 text-emerald-200' : 'bg-rose-500/15 text-rose-200'}`}>{toast.text}</div>}
      </div>}
    </div>
  );
}

function Card({ icon, title, children }: { icon: ReactNode; title: string; children: ReactNode }) {
  return (
    <div className="rounded-lg border border-white/10 bg-white/5 p-2.5">
      <h3 className="mb-1.5 flex items-center gap-1.5 text-xs font-semibold text-slate-200">{icon} {title}</h3>
      {children}
    </div>
  );
}

function Action({ disabled, onClick, children }: { disabled?: boolean; onClick: () => void; children: ReactNode }) {
  return <button type="button" disabled={disabled} onClick={onClick} className="rounded-lg border border-emerald-500/30 bg-emerald-500/15 px-2.5 py-1.5 text-[11px] font-semibold text-emerald-200 hover:bg-emerald-500/25 disabled:opacity-40">{children}</button>;
}

function Num({ value, onChange, min, max }: { value: number; onChange: (v: number) => void; min: number; max: number }) {
  return (
    <div className="flex shrink-0 items-center gap-1 rounded-lg border border-white/10 bg-black/30 px-1 py-0.5">
      <button type="button" disabled={value <= min} onClick={() => onChange(Math.max(min, value - 1))} className="rounded p-1 hover:bg-white/10 disabled:opacity-30"><span className="sr-only">{tr('Diminuisci')}</span>-</button>
      <span className="w-5 text-center text-xs tabular-nums">{value}</span>
      <button type="button" disabled={value >= max} onClick={() => onChange(Math.min(max, value + 1))} className="rounded p-1 hover:bg-white/10 disabled:opacity-30"><span className="sr-only">{tr('Aumenta')}</span>+</button>
    </div>
  );
}
