import { Ban, Boxes, Check, Coins, Crosshair, DoorOpen, Eye, FileText, Flag, Ghost, HeartPulse, History, Lightbulb, LogOut, MapPin, Mountain, Package, RefreshCw, ScanSearch, Search, Server, ShieldAlert, ShieldCheck, Terminal, Undo2, UserCheck, UserCog, UserPlus, Users } from 'lucide-react';
import { useEffect, useState, type ReactNode } from 'react';
import { fetchNui, fetchRpc } from '../../lib/nui';
import { notify } from '../../store/ui';
import { ITEM_NAMES, itemDef } from '../../lib/items';
import type { AccessInfo, ActionInfo, AdminJob, AdminMe, AdminPlayer, AllowedList, BanList, RecentCharInfo, ReportList } from '../../lib/types';
import { Shell } from '../Shell';
import { FeedbackTab } from './FeedbackTab';
import { locale, tr } from '../../lib/i18n';
import { EntityTab } from './EntityTab';
import { RegolePvpTab } from './RegolePvpTab';
import { ResourcesTab } from './ResourcesTab';
import { CommandsTab } from './CommandsTab';
import { JobRow } from './JobRow';
import { DamageTab } from './DamageTab';
import { ServerTab } from './ServerTab';
import { SignTab } from './SignTab';
import { StaffTab } from './StaffTab';
import { VisualsTab } from './VisualsTab';

type Tab = 'players' | 'bans' | 'reports' | 'notes' | 'history' | 'allowed' | 'guard' | 'chars' | 'staff' | 'resources' | 'commands' | 'server' | 'visuals' | 'damage' | 'rules' | 'sign' | 'entity';
const TABS: { id: Tab; label: string; icon: ReactNode; needs?: string[] }[] = [
  { id: 'players', label: tr('Giocatori'), icon: <Users size={14} /> },
  { id: 'bans', label: tr('Ban'), icon: <Ban size={14} />, needs: ['moderazione'] },
  { id: 'reports', label: tr('Segnalazioni'), icon: <Flag size={14} />, needs: ['segnalazioni'] },
  { id: 'notes', label: tr('Note'), icon: <Lightbulb size={14} />, needs: ['note'] },
  { id: 'history', label: tr('Accessi'), icon: <History size={14} />, needs: ['accessi'] },
  { id: 'allowed', label: tr('Approvati'), icon: <UserCheck size={14} />, needs: ['accessi'] },
  { id: 'guard', label: tr('Sicurezza'), icon: <ShieldAlert size={14} />, needs: ['accessi'] },
  { id: 'chars', label: tr('Personaggi'), icon: <FileText size={14} />, needs: ['accessi'] },
  { id: 'staff', label: tr('Permessi'), icon: <UserCog size={14} />, needs: ['permessi'] },
  { id: 'resources', label: tr('Risorse'), icon: <Boxes size={14} />, needs: ['risorse'] },
  { id: 'commands', label: tr('Comandi'), icon: <Terminal size={14} />, needs: ['comandi'] },
  { id: 'server', label: tr('Server'), icon: <Server size={14} />, needs: ['server'] },
  { id: 'visuals', label: tr('Visuali'), icon: <Eye size={14} />, needs: ['server'] },
  { id: 'damage', label: tr('Danno armi'), icon: <Crosshair size={14} />, needs: ['server'] },
  { id: 'rules', label: tr('Regole PvP'), icon: <ShieldCheck size={14} />, needs: ['server'] },
  { id: 'sign', label: tr('Insegna'), icon: <Mountain size={14} />, needs: ['server'] },
  { id: 'entity', label: tr('Selettore entità'), icon: <ScanSearch size={14} />, needs: ['server'] },
];

/** Le schede divise per argomento: sopra si sceglie la sezione, sotto la scheda. */
const SECTIONS: { id: string; label: string; icon: ReactNode; tabs: Tab[] }[] = [
  { id: 'people', label: tr('Giocatori'), icon: <Users size={15} />, tabs: ['players', 'chars', 'staff'] },
  { id: 'moderation', label: tr('Moderazione'), icon: <ShieldAlert size={15} />, tabs: ['reports', 'bans', 'history', 'allowed', 'guard'] },
  { id: 'pvp', label: tr('PvP'), icon: <Crosshair size={15} />, tabs: ['rules', 'damage'] },
  { id: 'world', label: tr('Mondo'), icon: <Mountain size={15} />, tabs: ['visuals', 'sign', 'entity'] },
  { id: 'settings', label: tr('Impostazioni'), icon: <Server size={15} />, tabs: ['server', 'resources', 'commands', 'notes'] },
];

/** Pannello admin (F10). Il proprietario (ACE ench.admin) ha tutto; lo staff vede solo le schede dei suoi permessi. */
export default function Admin() {
  const [tab, setTab] = useState<Tab>('players');
  const [me, setMe] = useState<AdminMe | null>(null);
  const [players, setPlayers] = useState<AdminPlayer[]>([]);
  const [jobs, setJobs] = useState<AdminJob[]>([]);
  const [bans, setBans] = useState<BanList>({ now: 0, bans: [] });
  const [reports, setReports] = useState<ReportList>({ open: 0, reports: [] });
  const [history, setHistory] = useState<AccessInfo[]>([]);
  const [chars, setChars] = useState<RecentCharInfo[]>([]);
  const [allowed, setAllowed] = useState<AllowedList>({ enabled: false, rules: '', allowed: [] });
  const [guard, setGuard] = useState<ActionInfo[]>([]);
  const [newId, setNewId] = useState('');
  const [selected, setSelected] = useState<number | null>(null);
  const [filter, setFilter] = useState('');
  const [amount, setAmount] = useState('1000');
  const [item, setItem] = useState(ITEM_NAMES[0]);
  const [confirmKick, setConfirmKick] = useState(false);
  const [banDays, setBanDays] = useState('7');
  const [banReason, setBanReason] = useState('');
  const [confirmBan, setConfirmBan] = useState(false);
  const [search, setSearch] = useState('');
  const [refresh, setRefresh] = useState(0);
  const [toast, setToast] = useState<{ ok: boolean; text: string } | null>(null);
  const can = (perm: string) => !!me && (me.owner || me.perms.includes(perm));
  const visibleTabs = TABS.filter((t) => !t.needs || t.needs.some((p) => can(p)));
  const sections = SECTIONS.map((s) => ({ ...s, tabs: visibleTabs.filter((t) => s.tabs.includes(t.id)) })).filter((s) => s.tabs.length > 0);
  const section = sections.find((s) => s.tabs.some((t) => t.id === tab));
  const show = (id: Tab) => { setTab(id); setSearch(''); setToast(null); };
  const adminOnly = tab === 'visuals' || tab === 'damage' || tab === 'rules' || tab === 'sign' || tab === 'entity' || tab === 'resources' || tab === 'commands' || tab === 'server' || tab === 'notes' || tab === 'staff';

  const load = async (what: Tab = tab) => {
    try {
      if (what === 'players') {
        const r = await fetchRpc<{ players: AdminPlayer[]; jobs?: AdminJob[] }>('admin:players');
        setPlayers(r.players);
        setJobs(r.jobs ?? []);
      }
      else if (what === 'bans') setBans(await fetchRpc<BanList>('admin:bans'));
      else if (what === 'reports') setReports(await fetchRpc<ReportList>('admin:reports', '', 70));
      else if (what === 'history') {
        setHistory(await fetchRpc<AccessInfo[]>('admin:history', '', 70));
        setAllowed(await fetchRpc<AllowedList>('admin:allowed'));
      } else if (what === 'allowed') setAllowed(await fetchRpc<AllowedList>('admin:allowed'));
      else if (what === 'guard') setGuard(await fetchRpc<ActionInfo[]>('admin:log', 'guardia:', 70));
      else if (what === 'chars') setChars(await fetchRpc<RecentCharInfo[]>('admin:characters', '', 70));
    } catch (e) {
      setToast({ ok: false, text: (e as Error).message });
    }
  };
  useEffect(() => {
    let alive = true;
    fetchRpc<AdminMe>('admin:me').then((r) => { if (alive) setMe(r); }, (e) => { if (alive) setToast({ ok: false, text: (e as Error).message }); });
    return () => { alive = false; };
  }, [refresh]);
  useEffect(() => {
    if (!me) return;
    if (!visibleTabs.some((t) => t.id === tab)) {
      if (tab !== 'players') { setTab('players'); return; }
    }
    if (!adminOnly) void load(tab);
    /* eslint-disable-next-line react-hooks/exhaustive-deps */
  }, [tab, me, refresh]);

  const goWaypoint = async () => {
    try {
      const wp = await fetchNui<{ ok: boolean; x?: number; y?: number; z?: number; error?: string }>('waypoint');
      if (!wp.ok || wp.x === undefined || wp.y === undefined || wp.z === undefined) { notify('warn', wp.error || tr('Metti un segnaposto sulla mappa')); return; }
      await fetchRpc('admin:tp', `${wp.x},${wp.y},${wp.z}`);
      notify('ok', tr('Teletrasportato al segnaposto'));
    } catch (e) { notify('error', (e as Error).message); }
  };
  const goBack = async () => {
    try { await fetchRpc('admin:back'); notify('ok', tr('Tornato al punto precedente')); }
    catch (e) { notify('error', (e as Error).message); }
  };
  const toggleNoclip = async () => {
    try {
      const r = await fetchRpc<{ on: boolean }>('admin:noclip');
      setMe((cur) => cur ? { ...cur, noclip: r.on } : cur);
      notify('info', r.on ? tr('Noclip acceso') : tr('Noclip spento'));
    } catch (e) { notify('error', (e as Error).message); }
  };

  const p = players.find((x) => x.id === selected);
  const act = async (action: string, done: string, s = '') => {
    if (!p) return;
    setConfirmKick(false);
    setConfirmBan(false);
    try {
      if (action === 'ban') {
        await fetchRpc('admin:ban', `${Number(banDays) || 0}|${banReason.trim()}`, p.id);
        setToast({ ok: true, text: tr('{0}: bannato', p.name) });
        setBanReason('');
        await load('players');
      } else {
        await fetchRpc(`admin:${action}`, s, p.id);
        setToast({ ok: true, text: `${p.name}: ${done}` });
        setTimeout(() => void load('players'), 600);
      }
    } catch (e) {
      setToast({ ok: false, text: (e as Error).message });
    }
  };
  const unban = async (license: string) => {
    try {
      setBans(await fetchRpc<BanList>('admin:unban', license));
      setToast({ ok: true, text: tr('Ban revocato: {0}', license) });
    } catch (e) {
      setToast({ ok: false, text: (e as Error).message });
    }
  };
  const allow = async (id: string, name = '') => {
    try {
      setAllowed(await fetchRpc<AllowedList>('admin:allow', `${id.trim()}|${name}`));
      setToast({ ok: true, text: tr('Approvato: {0}', name || id.trim()) });
      setNewId('');
    } catch (e) {
      setToast({ ok: false, text: (e as Error).message });
    }
  };
  const disallow = async (id: string) => {
    try {
      setAllowed(await fetchRpc<AllowedList>('admin:disallow', id));
      setToast({ ok: true, text: tr('Tolto dalla lista: {0}', id) });
    } catch (e) {
      setToast({ ok: false, text: (e as Error).message });
    }
  };
  const closeReport = async (id: number) => {
    try {
      setReports(await fetchRpc<ReportList>('admin:reportClose', '', id));
      setToast({ ok: true, text: tr('Segnalazione #{0} chiusa', id) });
    } catch (e) {
      setToast({ ok: false, text: (e as Error).message });
    }
  };

  const f = filter.trim().toLowerCase();
  const list = players.filter((x) => !f || x.name.toLowerCase().includes(f) || String(x.id) === f);
  const sf = search.trim().toLowerCase();
  const reportRows = reports.reports.filter((r) => !sf || `${r.id} ${r.reporterName} ${r.text} ${r.note}`.toLowerCase().includes(sf));
  const historyRows = history.filter((h) => !sf || `${h.name} ${h.license} ${h.result} ${h.detail}`.toLowerCase().includes(sf));
  const charRows = chars.filter((c) => !sf || `${c.name} ${c.cid} ${c.license}`.toLowerCase().includes(sf));
  const allowedRows = allowed.allowed.filter((a) => !sf || `${a.name} ${a.id}`.toLowerCase().includes(sf));
  const guardRows = guard.filter((g) => !sf || g.detail.toLowerCase().includes(sf));
  const isAllowed = (license: string) => allowed.allowed.some((a) => a.id === license);
  const banRows = bans.bans.filter((b) => !sf || `${b.license} ${b.reason} ${b.by}`.toLowerCase().includes(sf));

  return (
    <Shell
      title={tr('Pannello Admin')}
      subtitle={tab === 'players' ? tr('{0} giocatori online', players.length) : tab === 'bans' ? tr('{0} ban attivi', bans.bans.length) : tab === 'reports' ? tr('{0} segnalazioni aperte', reports.open) : tab === 'history' ? tr('{0} accessi recenti', history.length) : tab === 'allowed' ? tr('Per entrare serve: {0}', allowed.rules || '...') : tab === 'guard' ? tr('{0} avvisi recenti', guard.length) : tab === 'chars' ? tr('{0} personaggi recenti', chars.length) : tab === 'staff' ? tr('Chi ha i permessi e chi può riceverli') : tab === 'resources' ? tr('Avvia, ferma o riavvia le risorse') : tab === 'commands' ? tr('Tutti i comandi del server') : tab === 'notes' ? tr('Quello che i giocatori scrivono nella guida') : tab === 'visuals' ? tr('Telecamere e mira: si provano da qui') : tab === 'damage' ? tr('Quanto fanno male le armi nel PvP') : tab === 'rules' ? tr('Mirino e mod: chi può averli nel PvP') : tab === 'sign' ? tr('La scritta sulla collina di Vinewood') : tr('Meteo, orario e punti di spawn')}
      icon={<ShieldCheck size={18} />}
      className="w-[960px]"
      actions={<button onClick={() => setRefresh((v) => v + 1)} className="flex h-8 items-center gap-1.5 rounded-lg border border-line bg-slot px-3 text-xs hover:bg-slot-hover"><RefreshCw size={13} /> {tr('Aggiorna')}</button>}
    >
      <div data-pad-tabs className="mb-2 flex gap-1.5">
        {sections.map((s) => (
          <button key={s.id} aria-current={section?.id === s.id} onClick={() => { if (section?.id !== s.id) show(s.tabs[0].id); }} className={`flex flex-1 items-center justify-center gap-2 rounded-lg border px-3 py-2 text-sm font-semibold ${section?.id === s.id ? 'border-accent-500/40 bg-accent-500/20 text-accent-200' : 'border-line bg-slot text-slate-300 hover:bg-slot-hover'}`}>
            {s.icon} {s.label}{s.id === 'moderation' && reports.open > 0 && <span className="rounded bg-rose-500/30 px-1.5 text-[10px] text-rose-200">{reports.open}</span>}
          </button>
        ))}
      </div>
      <div data-pad-subtabs className="mb-3 flex flex-wrap items-center gap-1 border-b border-line pb-2">
        {(section?.tabs ?? []).map((t) => (
          <button key={t.id} aria-current={tab === t.id} onClick={() => show(t.id)} className={`flex items-center gap-1.5 rounded-lg px-3 py-1.5 text-xs ${tab === t.id ? 'bg-accent-500/20 text-accent-200' : 'bg-slot text-slate-300 hover:bg-slot-hover'}`}>
            {t.icon} {t.label}{t.id === 'reports' && reports.open > 0 ? <span className="rounded bg-rose-500/30 px-1.5 text-[10px] text-rose-200">{reports.open}</span> : null}
          </button>
        ))}
      </div>
      {(can('teletrasporto') || can('noclip')) && (
        <div className="mb-3 flex flex-wrap items-center gap-1.5 rounded-xl border border-line bg-inset px-2.5 py-2">
          <span className="mr-1 text-[10px] font-semibold uppercase tracking-wide text-faint">{tr('Strumenti')}</span>
          {can('teletrasporto') && (
            <button onClick={() => void goWaypoint()} className="flex items-center gap-1.5 rounded-lg border border-accent-500/30 bg-accent-500/10 px-2.5 py-1.5 text-[11px] font-semibold text-accent-200 hover:bg-accent-500/20">
              <MapPin size={13} /> {tr('Vai al segnaposto')}
            </button>
          )}
          {can('teletrasporto') && (
            <button onClick={() => void goBack()} className="flex items-center gap-1.5 rounded-lg border border-line bg-slot px-2.5 py-1.5 text-[11px] text-slate-200 hover:bg-slot-hover">
              <Undo2 size={13} /> {tr('Torna indietro')}
            </button>
          )}
          {can('noclip') && (
            <button onClick={() => void toggleNoclip()} className={`flex items-center gap-1.5 rounded-lg border px-2.5 py-1.5 text-[11px] font-semibold ${me?.noclip ? 'border-amber-400/40 bg-amber-500/20 text-amber-100' : 'border-line bg-slot text-slate-200 hover:bg-slot-hover'}`}>
              <Ghost size={13} /> {me?.noclip ? tr('Noclip acceso') : tr('Noclip')}
            </button>
          )}
          <span className="ml-auto text-[10px] text-faint">{tr('Mappa: tasto M, clic destro per il segnaposto')}</span>
        </div>
      )}

      {tab === 'players' && (
        <div className="grid grid-cols-[1fr_260px] gap-4">
          <div className="overflow-hidden rounded-xl border border-line bg-inset">
            <label className="flex items-center gap-2 border-b border-line px-3 py-2">
              <Search size={14} className="text-faint" />
              <input value={filter} onChange={(e) => setFilter(e.target.value)} placeholder={tr('Cerca per nome o ID')} className="flex-1 bg-transparent text-sm outline-none placeholder:text-faint" />
            </label>
            <div className="h-[360px] overflow-auto">
              {list.map((x) => (
                <button key={x.id} onClick={() => { setSelected(x.id); setConfirmKick(false); setConfirmBan(false); }} className={`grid w-full grid-cols-[44px_1fr_90px_100px_60px] items-center px-3 py-2 text-left text-sm ${x.id === selected ? 'bg-accent-500/15' : 'hover:bg-white/5'}`}>
                  <span className="font-mono text-xs text-faint">{x.id}</span>
                  <span className="truncate">{x.name}</span>
                  <span className="text-xs text-dim">{x.mode}</span>
                  <span className="font-mono text-xs tabular-nums text-slate-300">$ {x.money.toLocaleString(locale())}</span>
                  <span className="text-right font-mono text-xs tabular-nums text-dim">{tr('{0} ms', x.ping)}</span>
                </button>
              ))}
            </div>
          </div>

          <div className="flex flex-col gap-2">
            {p ? (
              <>
                <div className="truncate px-1 text-sm font-semibold">{p.name}</div>
                {can('teletrasporto') && (
                  <div className="grid grid-cols-2 gap-2">
                    <Act icon={<MapPin size={15} />} onClick={() => act('goto', tr('raggiunto'))}>{tr('Raggiungi')}</Act>
                    <Act icon={<UserPlus size={15} />} onClick={() => act('bring', tr('portato qui'))}>{tr('Porta qui')}</Act>
                  </div>
                )}
                {can('giocatori') && (
                  <div className="grid grid-cols-2 gap-2">
                    <Act icon={<HeartPulse size={15} />} onClick={() => act('heal', tr('curato'))}>{tr('Cura')}</Act>
                    <Act icon={<DoorOpen size={15} />} onClick={() => act('lobby', tr('rimandato alla lobby'))}>{tr('Manda in lobby')}</Act>
                  </div>
                )}
                {can('economia') && (
                  <div className="flex gap-2">
                    <input value={amount} onChange={(e) => setAmount(e.target.value.replace(/[^\d-]/g, '').slice(0, 8))} aria-label={tr('Importo')} className="w-24 rounded-lg border border-line bg-inset px-2.5 font-mono text-sm outline-none focus:border-accent-400" />
                    <div className="flex-1"><Act icon={<Coins size={15} />} onClick={() => act('cash', tr('soldi dati'), amount)}>{tr('Dai soldi')}</Act></div>
                  </div>
                )}
                {can('economia') && (
                  <div className="flex gap-2">
                    <select value={item} onChange={(e) => setItem(e.target.value)} aria-label={tr('Oggetto')} className="w-24 rounded-lg border border-line bg-slate-900 px-2 text-sm outline-none focus:border-accent-400">
                      {ITEM_NAMES.map((n) => <option key={n} value={n}>{itemDef(n).label}</option>)}
                    </select>
                    <div className="flex-1"><Act icon={<Package size={15} />} onClick={() => act('item', tr('richiesto {0}', itemDef(item).label), item)}>{tr('Dai oggetto')}</Act></div>
                  </div>
                )}
                {can('economia') && jobs.length > 0 && <JobRow key={p.id} player={p} jobs={jobs} onDone={(ok, text) => { setToast({ ok, text }); if (ok) setTimeout(() => void load('players'), 600); }} />}
                {can('moderazione') && (
                  <>
                    <div className="mt-1 flex gap-2 border-t border-line pt-2">
                      <input value={banDays} onChange={(e) => setBanDays(e.target.value.replace(/\D/g, '').slice(0, 4))} placeholder={tr('Giorni')} aria-label={tr('Giorni ban')} className="w-16 rounded-lg border border-line bg-inset px-2 py-1.5 text-xs outline-none focus:border-rose-400" />
                      <input value={banReason} onChange={(e) => setBanReason(e.target.value.slice(0, 160))} placeholder={tr('Motivo del ban')} aria-label={tr('Motivo ban')} className="min-w-0 flex-1 rounded-lg border border-line bg-inset px-2 py-1.5 text-xs outline-none focus:border-rose-400" />
                    </div>
                    <Act danger icon={<Ban size={15} />} onClick={() => (confirmBan ? act('ban', tr('bannato')) : setConfirmBan(true))}>{confirmBan ? tr('Confermi il ban?') : tr('Banna')}</Act>
                  </>
                )}
                {can('giocatori') && <Act danger icon={<LogOut size={15} />} onClick={() => (confirmKick ? act('kick', tr('espulso')) : setConfirmKick(true))}>{confirmKick ? tr('Confermi?') : tr('Espelli')}</Act>}
              </>
            ) : (
              <p className="px-1 text-sm text-dim">{tr('Scegli un giocatore dalla lista.')}</p>
            )}
            {toast && <div className={`mt-auto rounded-lg px-3 py-2 text-xs ${toast.ok ? 'bg-emerald-500/15 text-emerald-200' : 'bg-rose-500/15 text-rose-200'}`}>{toast.text}</div>}
          </div>
        </div>
      )}

      {!adminOnly && tab !== 'players' && (
        <div className="flex flex-col gap-3">
          <label className="flex items-center gap-2 rounded-xl border border-line bg-inset px-3 py-2">
            <Search size={14} className="text-faint" />
            <input value={search} onChange={(e) => setSearch(e.target.value)} placeholder={tr('Cerca...')} className="flex-1 bg-transparent text-sm outline-none placeholder:text-faint" />
          </label>
          <div className="h-[340px] overflow-auto rounded-xl border border-line bg-inset p-2 text-xs">
            {tab === 'bans' && banRows.length === 0 && <p className="py-8 text-center text-dim">{tr('Nessun ban attivo.')}</p>}
            {tab === 'bans' && banRows.map((b) => (
              <div key={b.license} className="flex items-start justify-between gap-3 border-b border-white/5 px-2 py-2 last:border-0">
                <div className="min-w-0">
                  <p className="truncate font-mono text-xs text-rose-200">{b.license}</p>
                  <p className="mt-0.5 text-slate-200">{b.reason}</p>
                  <p className="mt-0.5 text-[11px] text-faint">{tr('dal {0} UTC · {1} · {2}', b.when, b.permanent ? tr('permanente') : tr('fino al {0} UTC', b.expiresWhen), b.by)}</p>
                </div>
                <button onClick={() => void unban(b.license)} className="shrink-0 rounded-lg border border-line bg-slot px-3 py-1.5 text-[11px] hover:bg-slot-hover">{tr('Revoca')}</button>
              </div>
            ))}
            {tab === 'reports' && reportRows.length === 0 && <p className="py-8 text-center text-dim">{tr('Nessuna segnalazione.')}</p>}
            {tab === 'reports' && reportRows.map((r) => (
              <div key={r.id} className={`mb-2 rounded-lg border p-2.5 ${r.state === 'open' ? 'border-amber-500/20 bg-amber-500/5' : 'border-white/5 bg-slot'}`}>
                <div className="flex items-start justify-between gap-3">
                  <div className="min-w-0">
                    <p className="text-slate-200"><span className="font-mono text-faint">#{r.id}</span> {r.reporterName} <span className="text-[11px] text-faint">{tr('· {0} UTC · {1}', r.when, r.reporterCid)}</span></p>
                    <p className="mt-1 whitespace-pre-wrap break-words text-sm text-main">{r.text}</p>
                    {r.state === 'closed' && <p className="mt-1 text-[11px] text-accent-300/80">{tr('Chiusa da {0} il {1}{2}', r.closedBy, r.closedWhen, r.note ? ` · ${r.note}` : '')}</p>}
                  </div>
                  {r.state === 'open' && <button onClick={() => void closeReport(r.id)} className="shrink-0 rounded-lg bg-accent-500 px-3 py-1.5 text-[11px] font-semibold text-accent-950 hover:bg-accent-400">{tr('Chiudi')}</button>}
                </div>
              </div>
            ))}
            {tab === 'history' && historyRows.length === 0 && <p className="py-8 text-center text-dim">{tr('Nessun accesso registrato.')}</p>}
            {tab === 'history' && historyRows.map((h) => (
              <div key={h.seq} className="grid grid-cols-[130px_1fr_70px_150px_80px] items-center gap-2 border-b border-white/5 px-2 py-1.5 last:border-0">
                <span className="text-faint">{h.when}</span>
                <span className="truncate text-slate-200">{h.name} <span className="font-mono text-[11px] text-faint">{h.license}</span></span>
                <span className={h.result === 'ok' ? 'text-emerald-300' : 'text-rose-300'}>{h.result === 'ok' ? 'ok' : h.result === 'banned' ? tr('bannato') : h.result === 'denied' ? tr('rifiutato') : h.result}</span>
                <span className="truncate text-dim">{h.detail}</span>
                {(h.detail === 'non approvato' || h.detail === 'not approved') && h.license.startsWith('license:') ? (
                  isAllowed(h.license)
                    ? <span className="flex items-center gap-1 text-accent-300"><Check size={12} /> {tr('in lista')}</span>
                    : <button onClick={() => void allow(h.license, h.name)} className="rounded-lg bg-accent-500 px-2 py-1 text-[11px] font-semibold text-accent-950 hover:bg-accent-400">{tr('Approva')}</button>
                ) : <span />}
              </div>
            ))}
            {tab === 'allowed' && (
              <form onSubmit={(e) => { e.preventDefault(); if (newId.trim()) void allow(newId); }} className="mb-2 border-b border-line px-2 pb-3 pt-1">
                {!allowed.enabled && <p className="mb-2 text-amber-200">{tr('La lista è spenta: per entrare non serve essere approvati. Si accende con ench_access_list 1 in sicurezza.cfg.')}</p>}
                <div className="flex gap-2">
                  <input value={newId} onChange={(e) => setNewId(e.target.value.slice(0, 90))} placeholder={tr('Licenza, steam:... o ID Discord')} aria-label={tr('Persona da approvare')} className="min-w-0 flex-1 rounded-lg border border-line bg-inset px-2 py-1.5 outline-none focus:border-accent-400" />
                  <button type="submit" className="rounded-lg bg-accent-500 px-3 py-1.5 text-[11px] font-semibold text-accent-950 hover:bg-accent-400">{tr('Approva')}</button>
                </div>
              </form>
            )}
            {tab === 'allowed' && allowedRows.length === 0 && <p className="py-8 text-center text-dim">{tr('Nessuno in lista. Chi viene rifiutato compare in Accessi, con il pulsante Approva.')}</p>}
            {tab === 'allowed' && allowedRows.map((a) => (
              <div key={a.id} className="flex items-center justify-between gap-3 border-b border-white/5 px-2 py-2 last:border-0">
                <div className="min-w-0">
                  <p className="truncate text-slate-200">{a.name || tr('Senza nome')} <span className="font-mono text-[11px] text-faint">{a.id}</span></p>
                  <p className="mt-0.5 text-[11px] text-faint">{tr('dal {0} UTC · {1}', a.when, a.by)}</p>
                </div>
                <button onClick={() => void disallow(a.id)} className="shrink-0 rounded-lg border border-line bg-slot px-3 py-1.5 text-[11px] hover:bg-slot-hover">{tr('Togli')}</button>
              </div>
            ))}
            {tab === 'guard' && guardRows.length === 0 && <p className="py-8 text-center text-dim">{tr('Nessun avviso.')}</p>}
            {tab === 'guard' && guardRows.map((g) => (
              <div key={g.seq} className="grid grid-cols-[130px_1fr] gap-2 border-b border-white/5 px-2 py-1.5 last:border-0">
                <span className="text-faint">{g.when}</span>
                <span className="break-words text-slate-200">{g.detail}</span>
              </div>
            ))}
            {tab === 'chars' && charRows.length === 0 && <p className="py-8 text-center text-dim">{tr('Nessun personaggio recente.')}</p>}
            {tab === 'chars' && charRows.map((c) => (
              <div key={c.seq} className="grid grid-cols-[130px_1fr_100px_80px_50px] gap-2 border-b border-white/5 px-2 py-1.5 last:border-0">
                <span className="text-faint">{c.when}</span>
                <span className="truncate text-slate-200">{c.name}</span>
                <span className="font-mono text-[11px] text-dim">{c.cid}</span>
                <span className="truncate font-mono text-[11px] text-faint">{c.license}</span>
                <span className="text-dim">{tr('posto {0}', c.slot + 1)}</span>
              </div>
            ))}
          </div>
          {toast && <div className={`rounded-lg px-3 py-2 text-xs ${toast.ok ? 'bg-emerald-500/15 text-emerald-200' : 'bg-rose-500/15 text-rose-200'}`}>{toast.text}</div>}
        </div>
      )}
      {tab === 'notes' && <FeedbackTab refresh={refresh} />}
      {tab === 'staff' && <StaffTab refresh={refresh} />}
      {tab === 'resources' && <ResourcesTab refresh={refresh} />}
      {tab === 'commands' && <CommandsTab can={can} />}
      {tab === 'server' && <ServerTab refresh={refresh} />}
      {tab === 'visuals' && <VisualsTab refresh={refresh} />}
      {tab === 'damage' && <DamageTab refresh={refresh} />}
      {tab === 'rules' && <RegolePvpTab refresh={refresh} />}
      {tab === 'sign' && <SignTab refresh={refresh} />}
      {tab === 'entity' && <EntityTab refresh={refresh} />}
    </Shell>
  );
}

function Act({ icon, onClick, danger = false, children }: { icon: ReactNode; onClick: () => void; danger?: boolean; children: ReactNode }) {
  return (
    <button onClick={onClick} className={`flex w-full items-center gap-2 rounded-lg border px-3 py-2 text-sm ${danger ? 'border-rose-500/30 bg-rose-500/10 text-rose-300 hover:bg-rose-500/25' : 'border-line bg-slot hover:bg-slot-hover'}`}>
      {icon} {children}
    </button>
  );
}
