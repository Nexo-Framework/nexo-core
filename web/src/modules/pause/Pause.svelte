<script lang="ts">
  // Menu pausa (ESC), da ENCH 2. La mappa si apre solo con M (resources/nexo_mappa); le opzioni di GTA si aprono dalle sezioni di Settings.svelte.
  // Regole, Discord e telecamera: ench_nui/data/pausa.json, senza ricompilare.
  import { onMount } from 'svelte';
  import { BookOpen, ExternalLink, Gamepad2, LayoutDashboard, LogOut, Play, ScrollText, Settings, SlidersHorizontal } from '@lucide/svelte';
  import './pause.css';
  import SettingsPage, { returning } from './Settings.svelte';
  import fallback from '../../../../server-data/resources/[nexo]/ench_nui/data/pausa.json';
  import { ui } from '../../svelte/ui';
  import { fmt, levelOf } from '../../lib/level';
  import { fetchNui, fetchRpc, isEnvBrowser } from '../../lib/nui';
  import { uiSound } from '../../lib/uiSounds';
  import { closeMenu, openMenu } from '../../store/ui';
  import { tr } from '../../lib/i18n';

  const TABS = [['me', tr('Panoramica'), LayoutDashboard], ['options', tr('Impostazioni'), SlidersHorizontal], ['rules', tr('Regolamento'), ScrollText]] as const;
  type Page = 'me' | 'rules' | 'options';
  let page = $state<Page>(returning() ? 'options' : 'me');
  let quitting = $state(false);
  let config = $state(fallback as { discord: string; regole: { titolo: string; righe: string[] }[]; telecamera?: { vista: string; transizioneMs: number; sfocatura: boolean } });
  let online = $state<number | null>(null);
  let root: HTMLElement;

  const s = $derived($ui.stats);
  const lvl = $derived(levelOf(s.xp));
  const MODE: Record<string, string> = { lobby: 'Lobby', arena: 'Arena PvP', gungame: 'Gungame', duello: tr('Duello'), drift: 'Drift', gangwar: 'Gang War', rpfull: 'Full RP', rpsemi: 'Semi RP', moto: 'Moto Sprint', motocross: 'Moto Cross', battleroyale: 'Battle Royale', extraction: 'Extraction', survival: 'Zombie Survival', rush: 'Rush', sport: 'Sport', ipower: 'iPower', aimlab: 'Aimlab', pvp: 'PvP', pvpsquadre: tr('PvP a squadre') };

  onMount(() => {
    uiSound.open();
    root.querySelector<HTMLElement>('.is-main')?.focus();
    fetchRpc<{ online?: number }>('modes:list').then((r) => (online = r.online ?? null)).catch(() => undefined);
    const camera = () => {
      const t = config.telecamera;
      if (t && t.vista !== 'nessuna') fetchNui('pauseCamera', { view: t.vista, ms: t.transizioneMs, dof: t.sfocatura }).catch(() => undefined);
    };
    if (isEnvBrowser()) return;
    fetch('../data/pausa.json').then((r) => r.json()).then((c) => { if (Array.isArray(c.regole)) config = c; }).catch(() => undefined).finally(camera);
  });

  const native = (what: string) => fetchNui('pause', { what }).catch(() => undefined);
  const link = (url: string) => (window as { invokeNative?: (n: string, a: string) => void }).invokeNative?.('openUrl', url);
  function go(p: Page) { uiSound.click(); page = p; quitting = false; }
  function onKey(e: KeyboardEvent) {
    if ((e.key !== 'ArrowDown' && e.key !== 'ArrowUp') || (e.target as HTMLElement).tagName === 'INPUT') return; // cursori del volume e della distanza
    e.preventDefault();
    const all = [...root.querySelectorAll('button')];
    const i = all.indexOf(document.activeElement as HTMLButtonElement);
    all[(i + (e.key === 'ArrowDown' ? 1 : -1) + all.length) % all.length]?.focus();
  }
</script>

{#snippet action(Icon: typeof Play, label: string, run: () => void, extra = '', key = '')}
  <button class={['pause-action', extra]} onmouseenter={uiSound.hover} onclick={() => { uiSound.click(); run(); }}><Icon size={18} /><span>{label}</span>{#if key}<kbd>{key}</kbd>{/if}</button>
{/snippet}

<!-- svelte-ignore a11y_no_static_element_interactions -->
<div class="pause-root" bind:this={root} onkeydown={onKey}>
  <div class={['pause-panel', page === 'options' && 'is-wide']}>
    <header class="pause-head">
      <div class="min-w-0">
        <h1 class="pause-logo">NEXO</h1>
        <p class="pause-sub">Legacy</p>
      </div>
      <div class="pause-player"><strong>{s.name || tr('Personaggio')}</strong><span>ID {s.id}</span></div>
    </header>

    <div class="pause-tabs" role="tablist" aria-label={tr('Pausa')}>
      {#each TABS as [id, label, Icon] (id)}
        <button role="tab" aria-selected={page === id} class={['pause-tab', page === id && 'is-on']} onmouseenter={uiSound.hover} onclick={() => go(id)}><Icon size={15} />{label}</button>
      {/each}
    </div>

    {#key page}
      <div class={['pause-body', page === 'options' && 'is-settings']}>
        {#if page === 'me'}
          {@render action(Play, tr('Riprendi'), closeMenu, 'is-main', 'ESC')}
          <div class="pause-pair">
            {@render action(Settings, tr('Impostazioni'), () => go('options'))}
            {@render action(Gamepad2, tr('Modalità'), () => openMenu('modes'), '', 'F5')}
            {@render action(BookOpen, tr('Guida'), () => openMenu('guide'), '', 'F1')}
          </div>
          <div class="pause-level">{tr('Livello {0}', lvl.level)}<div class="ui-bar"><div class="ui-bar-fill" style:transform={`scaleX(${lvl.into / lvl.need})`}></div></div><small>{fmt(lvl.into)} / {fmt(lvl.need)}</small></div>
          <dl class="pause-cards">
            <div><dt class="pause-label">{tr('Modalità')}</dt><dd>{MODE[s.mode] ?? s.mode}</dd></div>
            {#if online !== null}<div><dt class="pause-label">{tr('Giocatori online')}</dt><dd>{fmt(online)}</dd></div>{/if}
            <div><dt class="pause-label">{tr('Eliminazioni')}</dt><dd>{fmt(s.kills)}</dd></div>
            <div><dt class="pause-label">{tr('Contanti')}</dt><dd>$ {fmt(s.cash)}</dd></div>
            <div><dt class="pause-label">{tr('Banca')}</dt><dd>$ {fmt(s.bank)}</dd></div>
          </dl>
          {#if quitting}
            <div class="pause-confirm">
              <span>{tr('Vuoi davvero uscire?')}</span>
              <button onclick={() => (quitting = false)}>{tr('Resta')}</button>
              <button class="is-danger" onclick={() => native('quit')}>{tr('Esci')}</button>
            </div>
          {:else}
            {@render action(LogOut, tr('Esci dal server'), () => (quitting = true), 'is-danger')}
          {/if}
        {:else if page === 'rules'}
          {#each config.regole as r (r.titolo)}
            <h2 class="pause-label">{tr(r.titolo)}</h2>
            <ol class="pause-rules">{#each r.righe as riga (riga)}<li><p>{tr(riga)}</p></li>{/each}</ol>
          {/each}
          {#if config.discord}{@render action(ExternalLink, tr('Apri il nostro Discord'), () => link(config.discord))}{/if}
        {:else}
          <SettingsPage mode={s.mode} label={MODE[s.mode] ?? s.mode} gta={() => native('settings')} />
        {/if}
      </div>
    {/key}
  </div>
</div>
