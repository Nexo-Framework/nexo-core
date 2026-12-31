import { BookOpen, Check, Lightbulb, X } from 'lucide-react';
import { useEffect, useState } from 'react';
import { GUIDE, readResults, writeResults, type GuideItem, type Outcome, type Results } from '../../lib/guide';
import { tr } from '../../lib/i18n';
import { fetchNui, fetchRpc } from '../../lib/nui';
import { closeMenu, notify, openMenu, useUi } from '../../store/ui';
import { Shell } from '../Shell';
import { MODE_GUIDES } from '../../lib/modeGuides';
import { DamageTable } from './DamageTable';
import { ModeGuide } from './ModeGuide';

const ALL = GUIDE.flatMap((g) => g.items);
const BUTTON = 'rounded-lg border border-line bg-slot px-3 py-2 text-sm enabled:hover:bg-white/15 disabled:opacity-40';

/** F1: nelle modalita' con una guida propria (lib/modeGuides.ts) si vede solo quella, altrove l'elenco completo. */
export default function Guide() {
  const mode = useUi((s) => s.stats.mode);
  const own = MODE_GUIDES[mode];
  return own ? <ModeGuide key={mode} guide={own} /> : <FullGuide />;
}

/** Guida e prova delle funzionalita' (F1): cosa c'e', dove si trova, come si prova. L'esito va anche nel registro del server. */
function FullGuide() {
  const { id: me, mode } = useUi((s) => s.stats);
  const [results, setResults] = useState<Results>(readResults);
  const [openId, setOpenId] = useState(() => (ALL.find((i) => !readResults()[i.id]) ?? ALL[0]).id);
  const [admin, setAdmin] = useState(false);
  const [canGo, setCanGo] = useState(false);
  const [writing, setWriting] = useState(false);
  useEffect(() => {
    fetchRpc<{ admin: boolean; go?: boolean }>('guide:info').then((r) => { setAdmin(!!r.admin); setCanGo(!!r.go); }, () => undefined);
  }, []);

  const item = ALL.find((i) => i.id === openId) ?? ALL[0];
  const count = (s: Outcome) => ALL.filter((i) => results[i.id]?.s === s).length;
  const save = (r: Results) => { setResults(r); writeResults(r); };

  const open = (id: string) => { setOpenId(id); setWriting(false); };

  const mark = async (s: Outcome, note: string) => {
    save({ ...results, [item.id]: { s, note } });
    try {
      await fetchRpc('guide:mark', `${item.id}|${s}|${note}`);
    } catch (e) {
      notify('warn', (e as Error).message);
    }
    if (s === 'ok') {
      const next = ALL.slice(ALL.indexOf(item) + 1).find((i) => !results[i.id]);
      if (next) setOpenId(next.id);
    }
  };

  return (
    <Shell title={tr('Guida')} subtitle={tr('{0} cose da provare. Funziona: {1}. Non va: {2}.', ALL.length, count('ok'), count('no'))} icon={<BookOpen size={18} />} className="w-[920px]">
      <div className="grid h-[min(560px,calc(100vh-190px))] grid-cols-[300px_1fr] gap-5">
        <nav className="overflow-y-auto pr-2" aria-label={tr('Funzionalità')}>
          <button aria-current={writing} onClick={() => setWriting(true)} className={`mb-4 flex w-full items-center gap-2 rounded-lg border border-line px-2.5 py-2 text-left text-sm ${writing ? 'bg-white/15 font-semibold' : 'bg-slot hover:bg-slot-hover'}`}>
            <Lightbulb size={16} className="shrink-0 text-amber-200" /> {tr("Scrivi un'idea o un problema")}
          </button>
          {GUIDE.map((g) => (
            <div key={g.title} className="mb-4">
              <h2 className="mb-1 px-2.5 text-xs text-dim">{g.title}</h2>
              {g.items.map((i) => {
                const r = results[i.id]?.s;
                return (
                  <button key={i.id} aria-current={!writing && i.id === item.id} onClick={() => open(i.id)} className={`flex w-full items-center gap-2 rounded-lg px-2.5 py-1.5 text-left text-sm ${!writing && i.id === item.id ? 'bg-white/15 font-semibold' : 'hover:bg-slot-hover'}`}>
                    <span className="min-w-0 flex-1">{i.title}</span>
                    {r === 'ok' && <Check size={15} aria-label={tr('Funziona')} className="shrink-0 text-emerald-300" />}
                    {r === 'no' && <X size={15} aria-label={tr('Non va')} className="shrink-0 text-rose-300" />}
                  </button>
                );
              })}
            </div>
          ))}
        </nav>
        {writing ? <Idea /> : <Detail key={item.id} item={item} me={me} mode={mode} admin={admin} canGo={canGo} result={results[item.id]} onMark={mark} />}
      </div>
    </Shell>
  );
}

/** Testo libero, non legato a una prova: finisce nello stesso elenco che legge lo staff. */
function Idea() {
  const [text, setText] = useState('');
  const [busy, setBusy] = useState(false);
  const send = async () => {
    setBusy(true);
    try {
      await fetchRpc('guide:idea', text);
      setText('');
      notify('ok', tr('Nota inviata. Grazie!'));
    } catch (e) {
      notify('error', (e as Error).message);
    }
    setBusy(false);
  };
  return (
    <article className="flex flex-col rounded-xl bg-inset p-5">
      <h2 className="text-2xl font-bold tracking-tight">{tr("Scrivi un'idea o un problema")}</h2>
      <p className="mt-1 text-sm text-slate-300">{tr("Cosa manca, cosa cambieresti, cosa si è rotto e dov'eri.")}</p>
      <textarea value={text} maxLength={500} onChange={(e) => setText(e.target.value)} aria-label={tr("Scrivi un'idea o un problema")} className="mt-4 min-h-0 flex-1 resize-none rounded-lg border border-line bg-inset p-3 text-[15px] leading-relaxed text-white outline-none focus:border-accent-400" />
      <p className="mt-1.5 flex justify-between text-xs text-dim"><span>{tr('Lo staff del server legge il testo e il nome del tuo personaggio.')}</span><span className="tabular-nums">{text.length}/500</span></p>
      <button disabled={busy || text.trim().length < 3} onClick={() => void send()} className="mt-3 rounded-xl bg-accent-500 py-2.5 font-semibold text-accent-950 enabled:hover:bg-accent-400 disabled:opacity-40">{tr('Invia')}</button>
    </article>
  );
}

function Detail({ item, me, mode, admin, canGo, result, onMark }: { item: GuideItem; me: number; mode: string; admin: boolean; canGo: boolean; result?: Results[string]; onMark: (s: Outcome, note: string) => void }) {
  const [note, setNote] = useState(result?.note ?? '');
  const rp = mode.startsWith('rp');
  const away = item.where === 'rp' && !rp;

  const run = async (name: string, s: string) => {
    try {
      await fetchRpc(name, s);
      closeMenu();
    } catch (e) {
      notify('error', (e as Error).message);
    }
  };
  const command = (text: string) => void fetchNui('command', { text: text.replace('{id}', String(me)) }).catch(() => undefined);

  return (
    <article className="flex flex-col overflow-y-auto rounded-xl bg-inset p-5">
      <h2 className="text-2xl font-bold tracking-tight">{item.title}</h2>
      <p className="mt-1 text-sm text-slate-300">
        {item.where === 'rp' ? tr('Solo in città, Full RP o Semi RP.') : tr('Funziona anche dalla lobby.')}{item.two && ` ${tr('Serve un altro giocatore.')}`}
      </p>

      {away && (
        <div className="mt-4 rounded-xl bg-amber-500/15 p-3 text-sm text-amber-100">
          {tr("Adesso non sei in città: qui questa funzione non c'è.")}
          <div className="mt-2 flex gap-2">
            <button onClick={() => void run('modes:set', 'rpsemi')} className={BUTTON}>{tr('Vai nel Semi RP')}</button>
            <button onClick={() => void run('modes:set', 'rpfull')} className={BUTTON}>{tr('Vai nel Full RP')}</button>
          </div>
        </div>
      )}

      <ol className="mt-4 list-decimal space-y-2 pl-5 text-[15px] leading-relaxed">
        {item.steps.map((s) => <li key={s}>{s}</li>)}
      </ol>
      {item.table === 'danno' && <DamageTable />}
      {item.limit && <p className="mt-4 text-sm text-slate-300">{item.limit}</p>}

      <div className="mt-5 flex flex-wrap gap-2">
        {item.menu && <button onClick={() => openMenu(item.menu!.name)} className={BUTTON}>{item.menu.label}</button>}
        {canGo && item.place && <button disabled={away} onClick={() => void run('guide:go', item.place!)} className={BUTTON}>{tr('Portami lì')}</button>}
        {admin && item.command && <button disabled={away} onClick={() => command(item.command!.text)} className={BUTTON}>{item.command.label}</button>}
      </div>
      {!canGo && !admin && (item.place || item.command) && <p className="mt-2 text-xs text-dim">{tr('Il posto è segnato sulla mappa: premi M.')}</p>}

      <div className="mt-auto pt-6">
        <label className="block text-sm text-slate-300">{tr('Cosa hai visto (facoltativo)')}
          <input value={note} maxLength={300} onChange={(e) => setNote(e.target.value)} className="mt-1.5 w-full rounded-lg border border-line bg-inset px-3 py-2 text-white outline-none focus:border-accent-400" />
        </label>
        <p className="mt-1 text-xs text-dim">{tr('Lo staff del server legge il testo e il nome del tuo personaggio.')}</p>
        <div className="mt-3 grid grid-cols-2 gap-2">
          <button aria-pressed={result?.s === 'ok'} onClick={() => onMark('ok', note)} className="flex items-center justify-center gap-2 rounded-xl bg-accent-500 py-2.5 font-semibold text-accent-950 hover:bg-accent-400"><Check size={17} /> {tr('Funziona')}</button>
          <button aria-pressed={result?.s === 'no'} onClick={() => onMark('no', note)} className="flex items-center justify-center gap-2 rounded-xl bg-rose-600 py-2.5 font-semibold hover:bg-rose-500"><X size={17} /> {tr('Non va')}</button>
        </div>
      </div>
    </article>
  );
}
