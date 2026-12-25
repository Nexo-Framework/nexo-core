<script lang="ts">
  // Lavori dell'RP. L'elenco arriva dal server, che lo legge da ench_jobs/config/lavori.cfg.
  import { onMount } from 'svelte';
  import { BriefcaseBusiness, X } from '@lucide/svelte';
  import { fmt } from '../../lib/level';
  import { fetchRpc } from '../../lib/nui';
  import type { Job, JobsResult, SocietyInfo } from '../../lib/types';
  import { closeMenu } from '../../store/ui';
  import { tr } from '../../lib/i18n';

  let data = $state<JobsResult | null>(null);
  let soc = $state<SocietyInfo | null>(null);
  let picked = $state('');
  let error = $state('');
  let busy = $state(false);
  let leaving = $state(false);
  let target = $state('');
  let amount = $state('');
  let invoiceTarget = $state('');
  let invoiceAmount = $state('');
  let invoiceReason = $state('');
  let invoiceDays = $state('7');
  let notice = $state('');

  const mine = $derived(data?.jobs.find((j) => j.id === data!.job));
  const job = $derived(data?.jobs.find((j) => j.id === picked) ?? mine ?? data?.jobs[0]);
  const next = $derived(mine && mine.grades[data!.grade + 1]);

  onMount(() => { void ask('jobs:list').then(() => loadSoc()); });

  async function loadSoc() {
    try {
      soc = await fetchRpc<SocietyInfo>('society:info');
    } catch {
      // senza personaggio/lavoro la cassa non c'e': si tiene l'ultimo valore buono
    }
  }
  async function ask(name: string, s = '') {
    busy = true;
    error = '';
    notice = '';
    try {
      data = await fetchRpc<JobsResult>(name, s);
      leaving = false;
      if (name !== 'jobs:list') void loadSoc();
    } catch (e) {
      error = (e as Error).message;
    }
    busy = false;
  }
  async function cashMove(rpc: 'society:deposit' | 'society:withdraw') {
    const n = Math.round(Number(amount));
    if (!n || n < 1) { error = tr('Importo non valido'); return; }
    error = '';
    notice = '';
    try {
      soc = await fetchRpc<SocietyInfo>(rpc, '', n);
      amount = '';
      notice = rpc === 'society:deposit' ? tr('Versamento fatto') : tr('Prelievo fatto');
    } catch (e) {
      error = (e as Error).message;
    }
  }
  async function emitInvoice() {
    const t = Number(invoiceTarget), a = Math.round(Number(invoiceAmount));
    if (!t || !a || !invoiceReason.trim()) { error = tr('Servono giocatore, importo e motivo'); return; }
    error = '';
    notice = '';
    try {
      const r = await fetchRpc<{ id: number }>('invoice:create', `${t}|${a}|${invoiceReason.trim()}`, Number(invoiceDays) || 0);
      notice = tr('Fattura #{0} emessa', r.id);
      invoiceReason = '';
      invoiceAmount = '';
    } catch (e) {
      error = (e as Error).message;
    }
  }
  async function stash() {
    error = '';
    try {
      await fetchRpc('jobs:stash'); // il gioco passa da solo all'inventario
    } catch (e) {
      error = (e as Error).message;
    }
  }
  async function staff(action: string) {
    error = '';
    try {
      await fetchRpc('jobs:staff', action, Number(target) || 0);
      target = '';
    } catch (e) {
      error = (e as Error).message;
    }
  }
  const pay = (j: Job) => (j.kind === 'corse' ? tr('$ {0} a corsa, più $ {1} a chilometro', fmt(j.pay), fmt(j.km)) : j.kind === 'libero' ? tr('Solo stipendio') : tr('$ {0} a compito{1}', fmt(j.pay), j.end ? tr(', più $ {0} a fine giro', fmt(j.end)) : ''));
  const how = (needs: number) => (needs < 0 ? tr('per nomina') : needs === 0 ? tr('da subito') : tr('dopo {0} compiti', needs));
</script>

<div class="fixed inset-0 flex items-center justify-center bg-black/40">
  <div class="glass menu-enter w-[860px] rounded-2xl p-5 font-sans text-slate-100">
    <header class="mb-4 flex items-center gap-3">
      <div class="flex h-10 w-10 items-center justify-center rounded-xl border border-white/10 bg-white/5 text-emerald-300"><BriefcaseBusiness size={18} /></div>
      <div class="flex-1">
        <h1 class="text-[15px] font-semibold tracking-tight">{tr('Lavori')}</h1>
        <p class="text-xs text-slate-400">{data?.near ? tr('Centro impiego: scegli e inizia subito') : tr('Per farti assumere vai al centro impiego')}</p>
      </div>
      <button onclick={closeMenu} aria-label={tr('Chiudi')} class="flex h-8 items-center gap-1.5 rounded-lg border border-white/10 bg-white/5 px-2 text-[11px] text-slate-400 hover:bg-white/10 hover:text-white"><kbd class="font-mono">ESC</kbd><X size={14} /></button>
    </header>

    {#if mine && data}
      <div class="mb-4 flex items-center gap-5 rounded-xl bg-emerald-500/12 px-5 py-3.5">
        <div class="min-w-0 flex-1">
          <p class="text-lg font-bold tracking-tight">{mine.grades[data.grade]?.name}<span class="ml-2 text-sm font-medium text-emerald-200">{mine.label}</span></p>
          {#if next && next.needs > 0}
            <div class="mt-2 h-1.5 overflow-hidden rounded-full bg-black/40"><div class="h-full origin-left bg-emerald-400" style:transform={`scaleX(${Math.min(1, data.done / next.needs)})`}></div></div>
            <p class="mt-1.5 text-xs text-slate-300">{tr('{0} compiti su {1} per diventare {2}', data.done, next.needs, next.name)}</p>
          {:else}
            <p class="mt-1 text-xs text-slate-300">{tr('{0} compiti fatti{1}', data.done, next ? tr('. {0} si diventa per nomina', next.name) : tr('. Sei al grado più alto'))}</p>
          {/if}
        </div>
        {#if data.stash}<button onclick={stash} class="rounded-lg bg-white/10 px-4 py-2.5 text-sm font-semibold hover:bg-white/20">{tr('Deposito')}</button>{/if}
        <button disabled={busy} onclick={() => ask('jobs:duty')} class={['rounded-lg px-4 py-2.5 text-sm font-semibold', data.duty ? 'bg-white/10 hover:bg-white/20' : 'bg-emerald-500 text-emerald-950 hover:bg-emerald-400']}>{data.duty ? tr('Finisci il turno') : tr('Inizia il turno')}</button>
        <button disabled={busy} onclick={() => (leaving ? ask('jobs:quit') : (leaving = true))} class="text-sm text-slate-300 hover:text-rose-300">{leaving ? tr('Confermi?') : tr('Licenziati')}</button>
      </div>
      {#if data.boss}
        <div class="mb-3 flex items-center gap-2 text-sm">
          <label class="flex items-center gap-2">{tr('Giocatore vicino, ID')} <input bind:value={target} inputmode="numeric" maxlength="5" class="w-20 rounded-lg border border-white/15 bg-black/30 px-2.5 py-1.5 outline-none focus:border-emerald-400" /></label>
          {#each [['hire', tr('Assumi')], ['up', tr('Promuovi')], ['fire', tr('Licenzia')]] as [a, l] (a)}
            <button disabled={!Number(target)} onclick={() => staff(a)} class="rounded-lg bg-white/10 px-3 py-1.5 enabled:hover:bg-white/20 disabled:opacity-40">{l}</button>
          {/each}
        </div>
      {/if}
      {#if soc?.members?.length && (soc.canManage || data.boss)}
        <div class="mb-4 flex flex-wrap items-center gap-1.5 text-xs">
          <span class="text-slate-400">{tr('Colleghi online:')}</span>
          {#each soc.members as m (m.id)}
            <button onclick={() => (target = String(m.id))} class={['rounded-lg px-2 py-1', m.near ? 'bg-white/10 hover:bg-white/20' : 'bg-white/5 text-slate-500', Number(target) === m.id && 'ring-1 ring-emerald-400']}>{m.name} · {m.gradeName}{m.duty ? tr(' · in turno') : ''}{m.near ? '' : tr(' · lontano')}</button>
          {/each}
        </div>
      {/if}
      {#if soc?.cassa && soc.open}
        <div class="mb-4 rounded-xl border border-white/10 bg-black/20 p-4">
          <div class="flex items-center justify-between gap-3">
            <div>
              <p class="text-sm font-semibold">{tr('Cassa {0}', soc.jobLabel)}</p>
              {#if soc.canManage}
                <p class="text-xs text-slate-400">{tr('Saldo:')} <span class="font-mono text-emerald-300">$ {fmt(soc.balance ?? 0)}</span> {tr('· la gestisce dal grado {0}', soc.cashGradeName)}</p>
              {:else}
                <p class="text-xs text-slate-400">{tr('Il saldo e i movimenti li vede solo chi gestisce la cassa ({0}).', soc.cashGradeName)}</p>
              {/if}
            </div>
            <span class={['rounded-lg px-2.5 py-1 text-[11px]', soc.duty ? 'bg-emerald-500/15 text-emerald-200' : 'bg-white/10 text-slate-400']}>{soc.duty ? tr('In turno') : tr('Fuori turno')}</span>
          </div>
          {#if soc.canDeposit || soc.canManage}
            <div class="mt-3 flex flex-wrap items-center gap-2">
              <input bind:value={amount} inputmode="numeric" placeholder={tr('Importo')} class="w-28 rounded-lg border border-white/15 bg-black/30 px-2.5 py-1.5 font-mono text-sm outline-none focus:border-emerald-400" />
              {#if soc.canDeposit}<button onclick={() => cashMove('society:deposit')} class="rounded-lg bg-emerald-500 px-3 py-1.5 text-xs font-semibold text-emerald-950 hover:bg-emerald-400">{tr('Versa nella cassa')}</button>{/if}
              {#if soc.canManage}<button onclick={() => cashMove('society:withdraw')} class="rounded-lg bg-white/10 px-3 py-1.5 text-xs font-semibold hover:bg-white/20">{tr('Preleva in banca')}</button>{/if}
              {#if !soc.canDeposit}<span class="text-[11px] text-slate-400">{tr('Entra in turno per versare nella cassa.')}</span>{/if}
            </div>
          {/if}
          {#if soc.canManage}
            {#if soc.ledger?.length}
              <div class="mt-3 max-h-28 overflow-auto rounded-lg bg-black/20 p-2 text-[11px]">
                <p class="mb-1 text-slate-400">{tr('Ultimi movimenti della cassa')}</p>
                {#each soc.ledger as e (e.seq)}
                  <div class="flex justify-between gap-2 py-0.5"><span class="truncate text-slate-300">{e.why || tr('Movimento')} <span class="text-slate-500">· {e.who}</span></span><span class={e.amount >= 0 ? 'font-mono text-emerald-300' : 'font-mono text-rose-300'}>{e.amount >= 0 ? '+' : ''}$ {fmt(e.amount)}</span></div>
                {/each}
              </div>
            {:else}
              <p class="mt-3 text-[11px] text-slate-400">{tr('Nessun movimento della cassa.')}</p>
            {/if}
            <div class="mt-3 border-t border-white/10 pt-3">
              <p class="mb-2 text-xs font-semibold">{tr('Emetti fattura a un giocatore vicino')}</p>
              <div class="flex flex-wrap gap-2">
                <input bind:value={invoiceTarget} inputmode="numeric" placeholder="ID" class="w-16 rounded-lg border border-white/15 bg-black/30 px-2 py-1.5 text-xs outline-none focus:border-emerald-400" />
                <input bind:value={invoiceAmount} inputmode="numeric" placeholder={tr('Importo')} class="w-24 rounded-lg border border-white/15 bg-black/30 px-2 py-1.5 font-mono text-xs outline-none focus:border-emerald-400" />
                <input bind:value={invoiceReason} maxlength="80" placeholder={tr('Motivo')} class="min-w-32 flex-1 rounded-lg border border-white/15 bg-black/30 px-2 py-1.5 text-xs outline-none focus:border-emerald-400" />
                <input bind:value={invoiceDays} inputmode="numeric" placeholder={tr('Giorni')} class="w-16 rounded-lg border border-white/15 bg-black/30 px-2 py-1.5 text-xs outline-none focus:border-emerald-400" />
                <button onclick={emitInvoice} class="rounded-lg bg-sky-500 px-3 py-1.5 text-xs font-semibold text-sky-950 hover:bg-sky-400">{tr('Emetti')}</button>
              </div>
            </div>
          {/if}
          {#if notice}<p class="mt-2 text-xs text-emerald-300">{notice}</p>{/if}
        </div>
      {/if}
    {/if}

    <div class="grid min-h-[300px] grid-cols-[230px_1fr] gap-6">
      <ul class="flex flex-col gap-1">
        {#each data?.jobs ?? [] as j (j.id)}
          <li>
            <button onclick={() => (picked = j.id)} class={['flex w-full items-baseline justify-between rounded-lg px-3.5 py-2.5 text-left font-semibold', j === job ? 'bg-white/12' : 'text-slate-300 hover:bg-white/6']}>
              {j.label}<span class="text-xs font-normal text-slate-400">{j.id === data!.job ? tr('il tuo') : j.open ? '' : tr('su invito')}</span>
            </button>
          </li>
        {/each}
      </ul>
      {#if job && data}
        <div class="flex flex-col">
          <h2 class="text-3xl font-bold tracking-tight">{job.label}</h2>
          <p class="mt-1 text-sm text-slate-300">{job.desc}</p>
          <p class="mt-4 text-sm font-semibold text-emerald-300">{pay(job)}</p>
          <table class="mt-3 w-full text-left text-sm">
            <thead class="text-xs text-slate-400"><tr><th class="py-1.5 font-normal">{tr('Grado')}</th><th class="font-normal">{job.salary ? tr('Stipendio ogni {0} minuti', Math.round(job.every / 60)) : tr('Nessuno stipendio')}</th><th class="font-normal">{tr('Sui compiti')}</th><th class="font-normal">{tr('Ci arrivi')}</th></tr></thead>
            <tbody>
              {#each job.grades as g, i (i)}
                <tr class={['border-t border-white/10', job.id === data.job && i === data.grade && 'text-emerald-300']}><td class="py-2 font-semibold">{g.name}</td><td>$ {fmt(g.wage)}</td><td>{g.bonus ? `+${g.bonus}%` : tr('base')}</td><td>{how(g.needs)}</td></tr>
              {/each}
            </tbody>
          </table>
          <div class="mt-auto flex items-center justify-between pt-5">
            <span class="text-xs text-slate-400">{tr('In turno adesso: {0}', job.workers)}</span>
            {#if job.id !== data.job}
              <button disabled={busy || !job.open || !data.near} onclick={() => ask('jobs:take', job.id)} class="rounded-lg bg-emerald-500 px-5 py-2.5 text-sm font-semibold text-emerald-950 enabled:hover:bg-emerald-400 disabled:bg-white/10 disabled:text-slate-400">{!job.open ? tr('Assume solo il capo') : data.near ? tr('Fatti assumere') : tr('Vai al centro impiego')}</button>
            {/if}
          </div>
        </div>
      {/if}
    </div>
    <p class="mt-3 min-h-5 text-sm text-rose-300" role="status">{error}</p>
  </div>
</div>
