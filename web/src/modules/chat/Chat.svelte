<script lang="ts">
  // Chat (T): gli ultimi messaggi compaiono e poi svaniscono; aprendola si rilegge tutto.
  import { fly } from 'svelte/transition';
  import { ShieldCheck } from '@lucide/svelte';
  import { ui } from '../../svelte/ui';
  import { fetchNui, fetchRpc } from '../../lib/nui';
  import { closeMenu, notify } from '../../store/ui';
  import { tr } from '../../lib/i18n';

  const VISIBLE_MS = 9000;
  const TONE = { all: 'text-emerald-300', near: 'text-sky-300', me: 'text-violet-200', job: 'text-amber-200', system: 'text-slate-300' };

  const open = $derived($ui.menu === 'chat');
  const lines = $derived($ui.chat);
  const last = $derived(lines[lines.length - 1]?.key);
  const mode = $derived($ui.stats.mode);
  const rp = $derived(mode.startsWith('rp'));

  // Canali: scrivono il prefisso al posto tuo. Il server decide comunque chi riceve.
  const channels = $derived([
    ...(rp ? [{ id: 'near', label: tr('Vicino'), prefix: '' }, { id: 'all', label: tr('Tutti'), prefix: '//' }] : [{ id: 'all', label: tr('Tutti'), prefix: '' }]),
    ...($ui.stats.job ? [{ id: 'job', label: tr('Lavoro'), prefix: '/l ' }] : []),
  ]);
  let picked = $state('');
  const channel = $derived(channels.find((c) => c.id === picked) ?? channels[0]);

  const hints = $derived([
    ...(mode === 'drift' ? [{ name: tr('/auto elegy2'), help: tr('cambia auto') }] : []),
    ...(mode === 'lobby' ? [{ name: '/skin', help: tr('rifai il personaggio') }] : []),
    { name: '/report', help: tr('segnala un problema agli admin') },
    { name: '/soccorso', help: tr('chiama i medici in turno') },
    ...(rp ? [{ name: '/me', help: tr('descrive un gesto del personaggio') }] : []),
    ...$ui.chatHints,
  ]);

  let recent = $state(false);
  let text = $state('');
  let history: string[] = [];
  let at = 0;
  const shown = $derived(text.startsWith('/') && !text.startsWith('//') ? hints.filter((h) => h.name.startsWith(text.split(' ')[0]) || text.startsWith(h.name)).slice(0, 5) : []);

  $effect(() => {
    if (!last) return;
    recent = true;
    const t = setTimeout(() => (recent = false), VISIBLE_MS);
    return () => clearTimeout(t);
  });
  $effect(() => {
    if (!open) return;
    text = '';
    at = history.length;
  });

  async function send() {
    const t = text.trim();
    closeMenu();
    if (!t) return;
    if (history[history.length - 1] !== t) history = [...history.slice(-49), t];
    try {
      // /tp (o /tpm): teletrasporto al segnaposto sulla mappa, solo per lo staff col permesso teletrasporto.
      if (/^\/tp(m)?$/i.test(t)) {
        const wp = await fetchNui<{ ok: boolean; x?: number; y?: number; z?: number; error?: string }>('waypoint');
        if (!wp.ok || wp.x === undefined || wp.y === undefined || wp.z === undefined) { notify('warn', wp.error || tr('Metti un segnaposto sulla mappa')); return; }
        await fetchRpc('admin:tp', `${wp.x},${wp.y},${wp.z}`);
        notify('ok', tr('Teletrasportato al segnaposto'));
        return;
      }
      const own = t.startsWith('//') || /^\/(me|l|skin|soccorso|sos|report|auto|car|back|torna|noclip|nc)(\s|$)/i.test(t);
      if (t.startsWith('/') && !own) await fetchNui('command', { text: t.slice(1) });
      else await fetchRpc('chat:send', own ? t : channel.prefix + t);
    } catch (e) {
      notify('error', (e as Error).message);
    }
  }

  function onKey(e: KeyboardEvent) {
    if (e.key === 'Enter') void send();
    else if (e.key === 'Tab') {
      e.preventDefault();
      if (shown.length) text = shown[0].name + ' ';
      else picked = channels[(channels.indexOf(channel) + 1) % channels.length].id;
    } else if (e.key === 'ArrowUp' || e.key === 'ArrowDown') {
      e.preventDefault();
      at = Math.max(0, Math.min(history.length, at + (e.key === 'ArrowUp' ? -1 : 1)));
      text = history[at] ?? '';
    }
  }
  const focus = (el: HTMLElement) => el.focus();
</script>

{#if open || lines.length}
  <div class={['fixed bottom-52 left-7 w-[380px] font-sans text-sm text-slate-100 transition-opacity duration-300', !open && !recent && 'opacity-0', !open && 'pointer-events-none']}>
    <div class={['flex max-h-56 flex-col-reverse gap-1 rounded-xl', open ? 'glass-lite overflow-y-auto p-2.5' : 'overflow-hidden']}>
      {#each [...(open ? lines : lines.slice(-6))].reverse() as l (l.key)}
        <p in:fly={{ x: -18, duration: 180 }} class={['w-fit max-w-full shrink-0 break-words leading-snug', !open && 'rounded-lg bg-slate-950/70 px-2.5 py-1']}>
          {#if l.admin}<ShieldCheck size={13} class="mr-1 inline text-amber-300" aria-label="Admin" />{/if}
          {#if l.kind === 'me'}<i class={TONE.me}>{l.from} {l.text}</i>
          {:else}{#if l.from}<b class={l.admin ? 'text-amber-300' : TONE[l.kind]}>{l.from}</b>{/if} <span class={l.kind === 'system' ? TONE.system : ''}>{l.text}</span>{/if}
        </p>
      {/each}
      {#if !lines.length}<p class="text-slate-400">{tr('Ancora nessun messaggio.')}</p>{/if}
    </div>
    {#if open}
      <div class="glass mt-2 flex items-center gap-2.5 rounded-xl px-3 py-2.5 focus-within:border-emerald-400/50">
        <button onclick={() => (picked = channels[(channels.indexOf(channel) + 1) % channels.length].id)} class={['font-semibold', TONE[channel.id as keyof typeof TONE]]}>{channel.label}</button>
        <input use:focus bind:value={text} maxlength={200} onkeydown={onKey} placeholder={channels.length > 1 ? tr('Scrivi, TAB cambia canale') : tr('Scrivi un messaggio')} aria-label={tr('Messaggio')} class="min-w-0 flex-1 bg-transparent outline-none placeholder:text-slate-500" />
      </div>
      {#each shown as h (h.name)}
        <p class="mt-1 rounded-lg bg-slate-950/70 px-3 py-1.5 text-xs text-slate-300"><b class="text-slate-100">{h.name}</b>&nbsp; {h.help}</p>
      {/each}
    {/if}
  </div>
{/if}
