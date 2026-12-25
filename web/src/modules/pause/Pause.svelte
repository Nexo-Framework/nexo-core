<script lang="ts">
  // Menu pausa (ESC o P). Mappa e impostazioni grafiche restano quelle di GTA: da script non si possono ridisegnare.
  // Regole e Discord: ench_nui/data/pausa.json, senza ricompilare.
  import { onMount } from 'svelte';
  import { fly } from 'svelte/transition';
  import fallback from '../../../../server-data/resources/[nexo]/ench_nui/data/pausa.json';
  import { ui } from '../../svelte/ui';
  import { fmt, levelOf } from '../../lib/level';
  import { fetchNui, isEnvBrowser } from '../../lib/nui';
  import { pref, setPref } from '../../lib/prefs';
  import { closeMenu, openMenu } from '../../store/ui';
  import { tr } from '../../lib/i18n';

  type Page = 'me' | 'keys' | 'rules' | 'options';
  let page = $state<Page>('me');
  let quitting = $state(false);
  let config = $state(fallback as { discord: string; regole: { titolo: string; righe: string[] }[] });
  let icons = $state(pref('icons'));
  let moments = $state(pref('moments'));
  let screens = $state(pref('screens'));
  let nav: HTMLElement;

  const s = $derived($ui.stats);
  const lvl = $derived(levelOf(s.xp));
  const MODE: Record<string, string> = { lobby: 'Lobby', arena: 'Arena PvP', gungame: 'Gungame', duello: tr('Duello'), drift: 'Drift', gangwar: 'Gang War', rpfull: 'Full RP', rpsemi: 'Semi RP' };
  const KEYS = [['F1', tr("Guida: cosa c'è e come provarlo")], ['F5', tr('Modalità')], ['F4', tr('Full RP e Semi RP')], ['F3', tr('Telefono')], ['TAB', tr('Inventario')], ['1 - 5', tr('Oggetti rapidi')], ['T', 'Chat'], ['E', tr('Usa: negozi, lavori, sedi')], ['F7', tr('Mostra o nascondi HUD')], ['Backspace', tr("Rimetti in pista l'auto (Drift)")]];

  onMount(() => {
    nav.querySelector('button')?.focus();
    if (!isEnvBrowser()) fetch('../data/pausa.json').then((r) => r.json()).then((c) => { if (Array.isArray(c.regole)) config = c; }).catch(() => undefined);
  });

  const native = (what: string) => fetchNui('pause', { what }).catch(() => undefined);
  const link = (url: string) => (window as { invokeNative?: (n: string, a: string) => void }).invokeNative?.('openUrl', url);
  function go(p: Page) { page = p; quitting = false; }
  function flip(k: 'icons' | 'moments' | 'screens') {
    const on = !(k === 'icons' ? icons : k === 'moments' ? moments : screens);
    setPref(k, on);
    if (k === 'icons') icons = on; else if (k === 'moments') moments = on; else screens = on;
  }
  function onKey(e: KeyboardEvent) {
    if (e.key !== 'ArrowDown' && e.key !== 'ArrowUp') return;
    e.preventDefault();
    const all = [...nav.querySelectorAll('button')];
    const i = all.indexOf(document.activeElement as HTMLButtonElement);
    all[(i + (e.key === 'ArrowDown' ? 1 : -1) + all.length) % all.length]?.focus();
  }
</script>

{#snippet item(label: string, run: () => void, on = false)}
  <button onclick={run} class:on>{label}</button>
{/snippet}

{#snippet toggle(label: string, on: boolean, k: 'icons' | 'moments' | 'screens')}
  <button role="switch" aria-checked={on} class="toggle" onclick={() => flip(k)}><span>{label}</span><b>{on ? tr('Acceso') : tr('Spento')}</b></button>
{/snippet}

<!-- svelte-ignore a11y_no_static_element_interactions -->
<div class="pause" onkeydown={onKey}>
  <nav bind:this={nav} in:fly={{ x: -80, duration: 260 }} aria-label={tr('Pausa')}>
    <strong>NEXO</strong>
    {@render item(tr('Riprendi'), closeMenu)}
    {@render item(tr('Personaggio'), () => go('me'), page === 'me')}
    {@render item(tr('Mappa'), () => native('map'))}
    {@render item(tr('Modalità'), () => openMenu('modes'))}
    {@render item(tr('Guida'), () => openMenu('guide'))}
    {@render item(tr('Tasti'), () => go('keys'), page === 'keys')}
    {@render item(tr('Regolamento'), () => go('rules'), page === 'rules')}
    {@render item(tr('Opzioni'), () => go('options'), page === 'options')}
    <span class="grow"></span>
    {#if quitting}
      <p>{tr('Vuoi davvero uscire?')}</p>
      <div class="sure"><button class="danger" onclick={() => native('quit')}>{tr('Esci')}</button><button onclick={() => (quitting = false)}>{tr('Resta')}</button></div>
    {:else}
      {@render item(tr('Esci dal server'), () => (quitting = true))}
    {/if}
  </nav>

  {#key page}
    <section in:fly={{ y: 24, duration: 220 }}>
      {#if page === 'me'}
        <h1>{s.name || tr('Personaggio')}</h1>
        <p class="lead">{MODE[s.mode] ?? s.mode}</p>
        <p class="level">{tr('Livello {0}', lvl.level)}</p>
        <div class="bar"><i style:transform={`scaleX(${lvl.into / lvl.need})`}></i></div>
        <p class="small">{tr('{0} di {1} punti per il prossimo', fmt(lvl.into), fmt(lvl.need))}</p>
        <dl>
          <div><dt>{tr('Contanti')}</dt><dd>$ {fmt(s.cash)}</dd></div>
          <div><dt>{tr('Banca')}</dt><dd>$ {fmt(s.bank)}</dd></div>
          <div><dt>{tr('Eliminazioni')}</dt><dd>{fmt(s.kills)}</dd></div>
          <div><dt>{tr('Vittorie')}</dt><dd>{fmt(s.wins)}</dd></div>
        </dl>
      {:else if page === 'keys'}
        <h1>{tr('Tasti')}</h1>
        <ul>{#each KEYS as [k, l] (k)}<li><kbd>{k}</kbd>{l}</li>{/each}</ul>
        <p class="small">{tr('Si cambiano dalle impostazioni di GTA, alla voce Associazioni tasti, FiveM.')}</p>
      {:else if page === 'rules'}
        <h1>{tr('Regolamento')}</h1>
        {#each config.regole as r (r.titolo)}
          <h2>{tr(r.titolo)}</h2>
          <ol>{#each r.righe as riga (riga)}<li>{tr(riga)}</li>{/each}</ol>
        {/each}
        {#if config.discord}<button class="wide" onclick={() => link(config.discord)}>{tr('Apri il nostro Discord')}</button>{/if}
      {:else}
        <h1>{tr('Opzioni')}</h1>
        <p class="lead">{tr('Se il gioco va a scatti, spegni qualcosa.')}</p>
        {@render toggle(tr('Icone animate'), icons, 'icons')}
        {@render toggle(tr('Animazioni grandi'), moments, 'moments')}
        {@render toggle(tr('Maxischermi'), screens, 'screens')}
        <button class="wide" onclick={() => native('settings')}>{tr('Grafica, audio e comandi di GTA')}</button>
      {/if}
    </section>
  {/key}
</div>

<style>
  .pause { position: fixed; inset: 0; display: grid; grid-template-columns: minmax(300px, 27vw) 1fr; font-family: var(--font-sans); color: #e7f5ef; background: rgb(4 17 13 / 0.86); }
  nav { display: flex; flex-direction: column; align-items: flex-start; padding: 6vh 0 5vh 3.4vw; background: #04110d; }
  nav strong { margin-bottom: 4vh; font-size: 52px; font-weight: 850; line-height: 1; letter-spacing: -0.055em; color: #34d399; }
  nav button { padding: 0.55vh 0; font-size: clamp(20px, 3.7vh, 32px); font-weight: 650; letter-spacing: -0.025em; color: #8fb5a7; transition: color 120ms, transform 160ms; }
  nav button:hover, nav button:focus-visible { color: #fff; transform: translateX(10px); outline: none; }
  nav button.on { color: #34d399; }
  .grow { flex: 1; }
  nav p { font-weight: 600; }
  .sure { display: flex; gap: 26px; }
  nav button.danger { color: #fb7185; }
  section { max-width: 760px; padding: 10vh 5vw; overflow-y: auto; }
  h1 { font-size: 56px; font-weight: 800; line-height: 1.05; letter-spacing: -0.045em; }
  h2 { margin-top: 26px; font-size: 20px; font-weight: 700; color: #34d399; }
  .lead { margin-top: 8px; font-size: 18px; color: #a9cbbf; }
  .level { margin-top: 6vh; font-size: 30px; font-weight: 750; letter-spacing: -0.02em; }
  .bar { height: 10px; margin: 12px 0 8px; border-radius: 5px; overflow: hidden; background: #0f3d31; }
  .bar i { display: block; height: 100%; background: #34d399; transform-origin: left; }
  .small { margin-top: 10px; font-size: 14px; color: #a9cbbf; }
  dl { display: grid; grid-template-columns: 1fr 1fr; gap: 26px 40px; margin-top: 6vh; }
  dt { font-size: 14px; color: #a9cbbf; }
  dd { font-size: 32px; font-weight: 750; letter-spacing: -0.02em; font-variant-numeric: tabular-nums; }
  ul { margin-top: 26px; }
  ul li { display: flex; align-items: center; gap: 20px; padding: 9px 0; font-size: 18px; border-top: 1px solid #14463a; }
  kbd { min-width: 104px; font: 700 17px var(--font-sans); color: #34d399; }
  ol { margin-top: 8px; padding-left: 20px; list-style: decimal; font-size: 16px; line-height: 1.65; }
  .toggle { display: flex; justify-content: space-between; width: 100%; padding: 16px 0; font-size: 20px; font-weight: 600; border-bottom: 1px solid #14463a; }
  .toggle:first-of-type { margin-top: 26px; }
  .toggle b { color: #8fb5a7; }
  .toggle[aria-checked='true'] b { color: #34d399; }
  .wide { margin-top: 32px; padding: 14px 22px; border-radius: 10px; font-weight: 700; color: #04110d; background: #34d399; }
  .wide:hover { background: #6ee7b7; }
  .toggle:focus-visible, .wide:focus-visible { outline: 2px solid #fff; outline-offset: 4px; }
</style>
