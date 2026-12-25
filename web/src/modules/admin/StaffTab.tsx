import { RefreshCw, ShieldCheck, Trash2, UserCog, Users } from 'lucide-react';
import { useEffect, useState } from 'react';
import { fetchRpc } from '../../lib/nui';
import type { StaffMember, StaffOnline, StaffState } from '../../lib/types';
import { tr } from '../../lib/i18n';

const PERMS: { id: string; label: string; hint: string; group: number }[] = [
  { id: 'giocatori', label: tr('Giocatori'), hint: tr('Elenco online, cura, manda in lobby, espelli'), group: 0 },
  { id: 'economia', label: tr('Soldi, oggetti e lavori'), hint: tr('Dai soldi, oggetti, esperienza e assegna lavori'), group: 0 },
  { id: 'teletrasporto', label: tr('Teletrasporto'), hint: tr('Raggiungi, porta qui, vai al segnaposto, torna indietro'), group: 0 },
  { id: 'noclip', label: tr('Noclip'), hint: tr('Vola attraverso i muri'), group: 0 },
  { id: 'moderazione', label: tr('Ban e scarcerazione'), hint: tr('Banna, revoca ban, scarcera'), group: 1 },
  { id: 'segnalazioni', label: tr('Segnalazioni'), hint: tr('Leggi e chiudi le segnalazioni dei giocatori'), group: 1 },
  { id: 'accessi', label: tr('Accessi e approvati'), hint: tr('Approvati, storico accessi, sicurezza, personaggi'), group: 1 },
  { id: 'note', label: tr('Note dei giocatori'), hint: tr('Leggi e segna come fatte le note della guida'), group: 1 },
  { id: 'comandi', label: tr('Comandi e registri'), hint: tr('Scheda Comandi, registri, maxischermi e comandi chat'), group: 2 },
  { id: 'risorse', label: tr('Risorse'), hint: tr('Avvia, ferma e riavvia le risorse'), group: 2 },
  { id: 'server', label: tr('Server'), hint: tr('Meteo e punti di spawn'), group: 2 },
  { id: 'permessi', label: tr('Staff e permessi'), hint: tr('Dà o toglie i permessi allo staff'), group: 2 },
];
const ALL = PERMS.map((p) => p.id);
const GROUPS = [tr('Gioco'), tr('Moderazione'), tr('Gestione')];
const PRESETS: { id: string; label: string; perms: string[] }[] = [
  { id: 'all', label: tr('Tutto'), perms: ALL },
  { id: 'moderator', label: tr('Moderatore'), perms: ['giocatori', 'teletrasporto', 'noclip', 'segnalazioni', 'moderazione', 'accessi', 'note'] },
  { id: 'support', label: tr('Supporto'), perms: ['giocatori', 'teletrasporto', 'noclip', 'segnalazioni', 'note'] },
  { id: 'none', label: tr('Nessuno'), perms: [] },
];
const same = (a: string[], b: string[]) => a.length === b.length && b.every((x) => a.includes(x));

/** Scheda Permessi dell'F10: chi è online, chi è staff e quali permessi ha (o può ricevere). */
export function StaffTab({ refresh = 0 }: { refresh?: number }) {
  const [state, setState] = useState<StaffState | null>(null);
  const [selected, setSelected] = useState('');
  const [checked, setChecked] = useState<string[]>([]);
  const [busy, setBusy] = useState(false);
  const [toast, setToast] = useState<{ ok: boolean; text: string } | null>(null);

  const load = async () => {
    try {
      const r = await fetchRpc<StaffState>('admin:staff');
      setState(r);
      setSelected((cur) => cur && (r.staff.some((s) => s.license === cur) || r.online.some((o) => o.license === cur)) ? cur : '');
    } catch (e) {
      setToast({ ok: false, text: (e as Error).message });
    }
  };
  useEffect(() => { void load(); /* eslint-disable-next-line react-hooks/exhaustive-deps */ }, [refresh]);

  const online: StaffOnline | undefined = state?.online.find((o) => o.license === selected);
  const member: StaffMember | undefined = state?.staff.find((s) => s.license === selected);
  const name = online?.name || member?.name || '';
  const isOwner = online?.role === 'owner';
  const targetLicense = selected;

  const pick = (license: string) => {
    setSelected(license);
    setToast(null);
    const m = state?.staff.find((s) => s.license === license);
    const o = state?.online.find((x) => x.license === license);
    if (o?.role === 'owner') setChecked(ALL);
    else setChecked(m ? (m.all ? ALL : m.perms.filter((p) => ALL.includes(p))) : []);
  };
  const toggle = (id: string) => setChecked((cur) => cur.includes(id) ? cur.filter((x) => x !== id) : [...cur, id]);

  const save = async () => {
    if (busy || !targetLicense || isOwner) return;
    if (!checked.length) { setToast({ ok: false, text: tr('Scegli almeno un permesso') }); return; }
    setBusy(true);
    setToast(null);
    try {
      const packed = checked.length === ALL.length ? '*' : checked.join(',');
      const r = await fetchRpc<StaffState>('admin:staffSet', `${targetLicense}|${packed}`);
      setState(r);
      setToast({ ok: true, text: tr('Permessi salvati: {0}', name || targetLicense) });
    } catch (e) {
      setToast({ ok: false, text: (e as Error).message });
    } finally {
      setBusy(false);
    }
  };
  const remove = async (license: string, label?: string) => {
    if (busy) return;
    setBusy(true);
    setToast(null);
    try {
      const r = await fetchRpc<StaffState>('admin:staffRemove', license);
      setState(r);
      const m = r.staff.find((s) => s.license === license);
      if (license === selected) setChecked(m ? (m.all ? ALL : m.perms) : []);
      setToast({ ok: true, text: tr('Permessi tolti: {0}', label || name || license) });
    } catch (e) {
      setToast({ ok: false, text: (e as Error).message });
    } finally {
      setBusy(false);
    }
  };

  const summary = (m: StaffMember) => m.all ? tr('Tutti i permessi') : tr('{0} permessi', m.perms.length);

  return (
    <div className="grid max-h-[540px] grid-cols-[310px_1fr] gap-4 overflow-y-auto pr-1">
      <div className="flex flex-col gap-3">
        <section className="rounded-xl border border-white/10 bg-black/20 p-3">
          <h2 className="mb-2 flex items-center gap-1.5 text-[11px] font-semibold uppercase tracking-wide text-slate-400"><Users size={13} /> {tr('Giocatori online')}</h2>
          <div className="max-h-[200px] overflow-y-auto">
            {!state?.online.length && <p className="py-6 text-center text-xs text-slate-400">{tr('Nessun giocatore online.')}</p>}
            {state?.online.map((o) => (
              <button key={o.license || o.id} disabled={!o.license} onClick={() => pick(o.license)} className={`flex w-full items-center justify-between gap-2 rounded-lg px-2 py-1.5 text-left text-xs ${selected === o.license ? 'bg-emerald-500/15' : 'hover:bg-white/5'} disabled:opacity-40`}>
                <span className="min-w-0 truncate"><b className="font-mono text-[10px] text-slate-500">#{o.id}</b> {o.name}</span>
                {o.role === 'owner' ? <span className="shrink-0 rounded bg-amber-500/20 px-1.5 py-0.5 text-[10px] text-amber-200">{tr('Proprietario')}</span>
                  : o.role === 'staff' ? <span className="shrink-0 rounded bg-emerald-500/20 px-1.5 py-0.5 text-[10px] text-emerald-200">{tr('Staff')}</span>
                    : <span className="shrink-0 text-[10px] text-slate-500">{tr('Giocatore')}</span>}
              </button>
            ))}
          </div>
        </section>

        <section className="rounded-xl border border-white/10 bg-black/20 p-3">
          <h2 className="mb-2 flex items-center justify-between text-[11px] font-semibold uppercase tracking-wide text-slate-400"><span className="flex items-center gap-1.5"><UserCog size={13} /> {tr('Staff')}</span><button onClick={() => void load()} title={tr('Aggiorna elenchi')} className="rounded-md p-1 hover:bg-white/10"><RefreshCw size={12} /></button></h2>
          <div className="max-h-[220px] overflow-y-auto">
            {!state?.staff.length && <p className="py-6 text-center text-xs text-slate-400">{tr('Nessuno staff oltre al proprietario.')}</p>}
            {state?.staff.map((m) => (
              <div key={m.license} className={`flex items-center justify-between gap-2 rounded-lg px-2 py-1.5 text-xs ${selected === m.license ? 'bg-emerald-500/15' : 'hover:bg-white/5'}`}>
                <button onClick={() => pick(m.license)} className="min-w-0 flex-1 text-left">
                  <span className="flex items-center gap-1.5"><span className={`h-1.5 w-1.5 shrink-0 rounded-full ${m.online ? 'bg-emerald-400' : 'bg-slate-600'}`} /><span className="truncate text-slate-100">{m.name || tr('Senza nome')}</span></span>
                  <span className="mt-0.5 block truncate text-[10px] text-slate-500">{summary(m)} · {m.license.slice(8, 16)}</span>
                </button>
                <button disabled={busy} onClick={() => void remove(m.license, m.name || m.license)} title={tr('Togli permessi')} className="shrink-0 rounded-md p-1 text-rose-300 hover:bg-rose-500/15 disabled:opacity-40"><Trash2 size={12} /></button>
              </div>
            ))}
          </div>
        </section>
        <p className="rounded-lg border border-white/5 bg-white/[0.03] px-3 py-2 text-[11px] leading-snug text-slate-400">
          {tr('Il proprietario (ACE ench.admin in secrets.cfg) ha sempre tutti i permessi. Lo staff con permessi entra anche se la lista approvati è chiusa. Per approvare chi entra usa le schede Accessi e Approvati.')}
        </p>
      </div>

      <section className="rounded-xl border border-white/10 bg-black/20 p-3">
        {!selected ? (
          <div className="flex h-full min-h-[300px] flex-col items-center justify-center gap-2 px-6 text-center text-xs text-slate-400">
            <ShieldCheck size={26} className="text-slate-500" />
            <p>{tr('Scegli un giocatore online o un membro dello staff per dargli o togliergli i permessi.')}</p>
          </div>
        ) : (
          <div className="flex flex-col gap-3">
            <div className="flex flex-wrap items-center justify-between gap-2 border-b border-white/10 pb-2">
              <div className="min-w-0">
                <p className="truncate text-sm font-semibold text-slate-100">{name || tr('Senza nome')} {online && <span className="font-mono text-[11px] text-slate-500">#{online.id}</span>}</p>
                <p className="truncate font-mono text-[10px] text-slate-500">{targetLicense}</p>
              </div>
              {isOwner && <span className="rounded bg-amber-500/20 px-2 py-1 text-[10px] font-semibold text-amber-200">{tr('Proprietario')}</span>}
              {!isOwner && member && <span className={`rounded px-2 py-1 text-[10px] font-semibold ${member.online ? 'bg-emerald-500/15 text-emerald-200' : 'bg-white/5 text-slate-400'}`}>{member.online ? tr('Online') : tr('Offline')}</span>}
            </div>

            {isOwner ? (
              <p className="rounded-lg border border-amber-500/20 bg-amber-500/10 px-3 py-2 text-xs text-amber-100">{tr('Il proprietario ha sempre tutti i permessi: si toglie solo da secrets.cfg (ACE ench.admin).')}</p>
            ) : (
              <>
                <div className="flex flex-wrap items-center gap-1.5">
                  <span className="mr-1 text-[11px] text-slate-400">{tr('Scorciatoie:')}</span>
                  {PRESETS.map((preset) => (
                    <button key={preset.id} onClick={() => setChecked(preset.perms)} className={`rounded-lg border px-2.5 py-1 text-[11px] ${same(checked, preset.perms) ? 'border-emerald-400/40 bg-emerald-500/20 text-emerald-100' : 'border-white/10 bg-white/5 text-slate-300 hover:bg-white/10'}`}>{preset.label}</button>
                  ))}
                </div>
                {state?.online.some((o) => o.license === targetLicense && o.role !== 'owner') && member && (
                  <p className="text-[11px] text-slate-400">{tr('Pieni poteri come il proprietario: scegli Tutto.')}</p>
                )}
                <div className="grid grid-cols-2 gap-3">
                  {GROUPS.map((g, gi) => (
                    <div key={g} className={gi === 0 ? 'col-span-2 grid grid-cols-2 gap-1.5' : 'flex flex-col gap-1.5'}>
                      <h3 className={`${gi === 0 ? 'col-span-2' : ''} text-[10px] font-semibold uppercase tracking-wide text-slate-500`}>{g}</h3>
                      {PERMS.filter((p) => p.group === gi).map((p) => {
                        const on = checked.includes(p.id);
                        return (
                          <label key={p.id} className={`flex cursor-pointer items-start gap-2 rounded-lg border px-2.5 py-1.5 ${on ? 'border-emerald-500/30 bg-emerald-500/10' : 'border-white/10 bg-white/5 hover:bg-white/10'}`}>
                            <input type="checkbox" checked={on} onChange={() => toggle(p.id)} className="mt-0.5 h-3.5 w-3.5 shrink-0 accent-emerald-500" />
                            <span className="min-w-0">
                              <span className="block text-xs font-semibold text-slate-100">{p.label}</span>
                              <span className="block text-[10px] leading-snug text-slate-400">{p.hint}</span>
                            </span>
                          </label>
                        );
                      })}
                    </div>
                  ))}
                </div>
                <div className="flex flex-wrap items-center gap-2 border-t border-white/10 pt-2">
                  <button disabled={busy || !targetLicense || !checked.length} onClick={() => void save()} className="rounded-lg bg-emerald-500 px-3 py-1.5 text-xs font-semibold text-emerald-950 hover:bg-emerald-400 disabled:opacity-40">{tr('Salva permessi')}</button>
                  {member && <button disabled={busy} onClick={() => void remove(targetLicense, name)} className="rounded-lg border border-rose-500/30 bg-rose-500/10 px-3 py-1.5 text-xs text-rose-200 hover:bg-rose-500/20 disabled:opacity-40">{tr('Togli permessi')}</button>}
                  {member && <span className="ml-auto text-[10px] text-slate-500">{tr('dal {0} UTC · {1}', member.when, member.by)}</span>}
                </div>
              </>
            )}
            {toast && <div className={`rounded-lg px-3 py-2 text-xs ${toast.ok ? 'bg-emerald-500/15 text-emerald-200' : 'bg-rose-500/15 text-rose-200'}`}>{toast.text}</div>}
          </div>
        )}
      </section>
    </div>
  );
}
