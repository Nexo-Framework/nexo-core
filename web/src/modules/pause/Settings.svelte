<script lang="ts" module>
  // Chiusa una pagina di GTA il menu riapre sulla sezione da cui si era partiti (Pause.svelte).
  let back: { section: string; at: number } | null = null;
  export const returning = (): boolean => back !== null && Date.now() - back.at < 15 * 60_000;
</script>

<script lang="ts">
  // Impostazioni del menu pausa di ENCH 2. Le applica e le salva il client (NuiClient.Settings.cs); icone, suoni e notifiche restano nella pagina.
  import { Bell, Camera, Crown, ExternalLink, Gamepad2, Gauge, Keyboard, Mic, Monitor, MousePointer2, RotateCcw, Volume2 } from '@lucide/svelte';
  import { onDestroy } from 'svelte';
  import { readable } from 'svelte/store';
  import GtaOptions from './GtaOptions.svelte';
  import Keys from './Keys.svelte';
  import { tr } from '../../lib/i18n';
  import { setMusic, useMusic } from '../../lib/music';
  import { pref, setPref } from '../../lib/prefs';
  import { setUiVolume, uiSound, useUiVolume } from '../../lib/uiSounds';
  import { DEFAULT_NOTIFY, setNotifyPrefs, useNotifyPrefs } from '../../store/notifyPrefs';
  import { choosePadOnly, usePad } from '../../store/pad';
  import { openGta, resetVoice, setSetting, useSettings } from '../../store/settings';
  import { ICON_LOOKS, ICON_SETS, setIconLook, setIconSet, useIconLook } from '../../store/modeIcon';
  import { openMenu } from '../../store/ui';

  let { mode, label, gta }: { mode: string; label: string; gta: () => void } = $props();

  const SECTIONS = [
    ['graphics', tr('Grafica'), Gauge, tr('Prestazioni e distanza di rendering.')],
    ['display', tr('Schermo'), Monitor, tr('HUD, contatore FPS e indicatori.')],
    ['visual', tr('Visuale'), Camera, tr('Vista a piedi e in veicolo.')],
    ['audio', 'Audio', Volume2, tr('Musica e suoni dei menu, volumi del gioco.')],
    ['voice', tr('Chat vocale'), Mic, tr('Raggio della voce e riavvio del microfono.')],
    ['gamepad', 'Gamepad', Gamepad2, tr('Menu per il controller, vibrazione e sensibilità.')],
    ['mouse', tr('Mouse e tastiera'), MousePointer2, tr('Sensibilità, inversione e metodo di input.')],
    ['keys', tr('Tasti'), Keyboard, tr('Tasti della modalità in cui sei e di sempre.')],
    ['notify', tr('Notifiche'), Bell, tr('Posizione, entrata e grandezza.')],
  ] as const;
  type Section = (typeof SECTIONS)[number][0];
  const DIRECTIONS: Record<string, string> = { left: tr('Sinistra'), right: tr('Destra'), top: tr('Alto'), bottom: tr('Basso'), zoom: 'Zoom' };

  // Le stesse pagine stanno in NuiClient.Gta.cs. 'keymap' è l'unica che si apre nel menu di GTA.
  const GTA: Partial<Record<Section, [page: string, name: string][]>> = {
    graphics: [['video', tr('Risoluzione e grafica')], ['advanced', tr('Grafica avanzata')]],
    display: [['display', tr('Opzioni dello schermo')]],
    visual: [['camera', tr('Opzioni della visuale')]],
    audio: [['audio', tr('Volumi del gioco')]],
    voice: [['voice', tr('Microfono e voce')]],
    gamepad: [['controls', tr('Opzioni del gamepad')]],
    mouse: [['mouse', tr('Opzioni del mouse')], ['keymap', tr('Tasti del gioco')]],
  };

  let section = $state<Section>(returning() ? (back!.section as Section) : 'graphics');
  back = null;
  let icons = $state(pref('icons')), moments = $state(pref('moments')), screens = $state(pref('screens'));
  let volume = $state(useUiVolume.getState().volume);
  let reset = $state<'idle' | 'busy' | 'done'>('idle');
  let timers: number[] = [];
  onDestroy(() => timers.forEach(clearTimeout));

  const st = readable(useSettings.getState(), (set) => { set(useSettings.getState()); return useSettings.subscribe(set); });
  const look = readable(useIconLook.getState(), (set) => { set(useIconLook.getState()); return useIconLook.subscribe(set); });
  const pad = readable(usePad.getState(), (set) => { set(usePad.getState()); return usePad.subscribe(set); });
  const music = readable(useMusic.getState(), (set) => { set(useMusic.getState()); return useMusic.subscribe(set); });
  const note = readable(useNotifyPrefs.getState(), (set) => { set(useNotifyPrefs.getState()); return useNotifyPrefs.subscribe(set); });
  const current = $derived(SECTIONS.find((s) => s[0] === section)!);

  function flip(k: 'icons' | 'moments' | 'screens', on: boolean) {
    setPref(k, on);
    if (k === 'icons') icons = on; else if (k === 'moments') moments = on; else screens = on;
  }
  // Il menu di GTA resta aperto (invisibile) solo mentre si guarda una sezione che ne mostra le opzioni.
  onDestroy(() => { if (useSettings.getState().gta) openGta(''); });
  $effect(() => { if ($st.gta && !GTA[section]) openGta(''); });
  const keep = () => (back = { section, at: Date.now() });
  function restartVoice() {
    if (reset !== 'idle') return;
    uiSound.click();
    reset = 'busy';
    void resetVoice();
    timers.push(window.setTimeout(() => (reset = 'done'), 700), window.setTimeout(() => (reset = 'idle'), 2500));
  }
</script>

{#snippet toggle(title: string, text: string, on: boolean, run: (on: boolean) => void, extra = '')}
  <button role="switch" aria-checked={on} aria-label={title} class={['set-card', 'set-switch', extra]} onmouseenter={uiSound.hover} onclick={() => { uiSound.select(); run(!on); }}>
    <span class="set-info"><strong>{title}</strong>{#if text}<small>{text}</small>{/if}</span><i></i>
  </button>
{/snippet}

{#snippet native(text: string)}
  <GtaOptions {text} pages={GTA[section] ?? []} started={$st.gta} failed={$st.gtaFailed} menu={gta} {keep} />
{/snippet}

{#snippet chip(title: string, sub: string, on: boolean, run: () => void)}
  <button class={['set-chip', on && 'is-on']} aria-pressed={on} onmouseenter={uiSound.hover} onclick={() => { uiSound.click(); run(); }}>{title}<small>{sub}</small></button>
{/snippet}

<div class="set-shell">
  <nav class="set-nav" aria-label={tr('Categorie delle impostazioni')}>
    <!-- Prima nel codice, ultima a schermo: col controller il riquadro parte dalle opzioni, non da qui. -->
    {#if !$st.gta || $st.gtaFailed}
      <button class="set-nav-item set-nav-gta" onmouseenter={uiSound.hover} onclick={() => { uiSound.click(); gta(); }}><ExternalLink size={14} /><span>{tr('Menu di GTA')}<small>{tr('Risoluzione, texture e il resto')}</small></span></button>
    {/if}
    <div class="contents" data-pad-subtabs>
      {#each SECTIONS as [id, name, Icon] (id)}
        <button class={['set-nav-item', section === id && 'is-on']} aria-current={section === id ? 'true' : undefined} onmouseenter={uiSound.hover} onclick={() => { uiSound.click(); section = id; }}>
          <Icon size={14} /><span>{name}</span>{#if id === 'gamepad'}<Crown class="set-crown" size={14} aria-label={tr('Novità')} />{/if}
        </button>
      {/each}
    </div>
  </nav>

  {#key section}
    <div class="set-pane">
      <header><h2>{current[1]}</h2><p>{current[3]}</p></header>

      {#if section === 'graphics'}
        {@render toggle('FPS Boost', tr('Meno ombre e meno luci lontane, per guadagnare fluidità.'), $st.boost, (on) => setSetting('boost', on))}
        <section class="set-card is-column">
          <div class="set-head"><span class="set-info"><strong>{tr('Distanza di rendering (distance scaling)')}</strong><small>{tr('Quanto lontano si vedono oggetti e palazzi. Più bassa, più fluido.')}</small></span><b class="set-value">{$st.lod}%</b></div>
          <input class="set-range" type="range" min="50" max="150" step="5" value={$st.lod} aria-label={tr('Distanza di rendering (distance scaling)')} oninput={(e) => setSetting('lod', Number(e.currentTarget.value))} onchange={uiSound.click} />
          <div class="set-scale"><span>{tr('Fluido')} · 50%</span><span>{tr('Normale')} · 100%</span><span>Ultra · 150%</span></div>
          {#if $st.boost && $st.lod > 65}<p class="pause-note">{tr('Con FPS Boost acceso si ferma al 65%.')}</p>{/if}
        </section>
        <h3 class="pause-label">{tr('Se il gioco va a scatti, spegni qualcosa.')}</h3>
        <div class="set-grid">
          {@render toggle(tr('Icone animate'), '', icons, (on) => flip('icons', on))}
          {@render toggle(tr('Animazioni grandi'), '', moments, (on) => flip('moments', on))}
          {@render toggle(tr('Maxischermi'), '', screens, (on) => flip('screens', on))}
        </div>
        {@render native(tr('Risoluzione, texture, ombre, sincronia verticale e grafica avanzata.'))}
      {:else if section === 'display'}
        {@render toggle(tr('Mostra gli FPS'), tr('Numero piccolo in alto a sinistra.'), $st.showFps, (on) => setSetting('fps', on))}
        {@render toggle(tr('Mostra HUD e indicatori'), tr('Spento, lo schermo resta pulito per foto e video. Vale anche per la minimappa.'), $st.hud, (on) => setSetting('hud', on))}
        <section class="set-card">
          <span class="set-info"><strong>{tr('Il tuo HUD')}</strong><small>{tr('Sposta, ingrandisci, ruota o nascondi ogni pezzo. Si apre anche con F7.')}</small></span>
          <button class="set-open" onmouseenter={uiSound.hover} onclick={() => { uiSound.click(); openMenu('hud'); }}>{tr('Personalizza')}</button>
        </section>
        <section class="set-card is-column">
          <span class="set-info"><strong>{tr('Icone delle modalità')}</strong><small>{tr('In F5, durante il gioco e quando entri.')}</small></span>
          <div class="set-chips is-two" role="group" aria-label={tr('Icone delle modalità')}>
            {#each ICON_SETS as s (s.id)}{@render chip(tr('Disegni') + ' ' + s.name, '', $look.set === s.id, () => setIconSet(s.id))}{/each}
            {#each ICON_LOOKS as l (l.id)}{@render chip(l.name, '', $look.look === l.id, () => setIconLook(l.id))}{/each}
          </div>
        </section>
        {@render native(tr('Luminosità, sottotitoli e schermo.'))}
      {:else if section === 'visual'}
        <section class="set-card is-column">
          <span class="set-info"><strong>{tr('Vista predefinita')}</strong><small>{tr('A piedi e in veicolo. Con V la cambi al volo; I apre la prima persona con mirino.')}</small></span>
          <div class="set-chips is-two" role="group" aria-label={tr('Vista predefinita')}>
            {@render chip(tr('Terza persona'), tr('Classica'), $st.view === 1, () => setSetting('view', 1))}
            {@render chip(tr('Prima persona'), tr('Immersiva'), $st.view === 2, () => setSetting('view', 2))}
          </div>
        </section>
        {@render native(tr('Campo visivo e movimento della visuale.'))}
      {:else if section === 'audio'}
        <section class="set-card is-column">
          <div class="set-head"><span class="set-info"><strong>{tr('Volume suoni dei menu')}</strong></span><b class="set-value">{volume}%</b></div>
          <input class="set-range" type="range" min="0" max="100" step="5" bind:value={volume} aria-label={tr('Volume suoni dei menu')} oninput={() => setUiVolume(volume)} onchange={uiSound.click} />
        </section>
        {@render toggle(tr('Musica dei menu'), tr("Un brano diverso a ogni menu. Con la radio dell'auto accesa tace."), $music.on, (on) => setMusic({ on }))}
        {#if $music.on}
          <section class="set-card is-column">
            <div class="set-head"><span class="set-info"><strong>{tr('Volume della musica')}</strong></span><b class="set-value">{$music.volume}%</b></div>
            <input class="set-range" type="range" min="0" max="100" step="5" value={$music.volume} aria-label={tr('Volume della musica')} oninput={(e) => setMusic({ volume: Number(e.currentTarget.value) })} />
          </section>
        {/if}
        {@render native(tr('Volume di effetti, musica e dialoghi del gioco.'))}
      {:else if section === 'voice'}
        <section class="set-card is-column">
          <span class="set-info"><strong>{tr('Distanza della voce')}</strong><small>{tr('Fin dove ti sentono gli altri.')}</small></span>
          <div class="set-chips" role="group" aria-label={tr('Distanza della voce')}>
            {@render chip(tr('Sussurra'), '3 m', $st.voice === 1, () => setSetting('voice', 1))}
            {@render chip(tr('Normale'), '10 m', $st.voice === 2, () => setSetting('voice', 2))}
            {@render chip(tr('Urla'), '25 m', $st.voice === 3, () => setSetting('voice', 3))}
          </div>
        </section>
        <section class="set-card">
          <span class="set-info"><strong>{tr('Riavvia la voce')}</strong><small>{tr('Se non ti sentono o non senti.')}</small></span>
          <button class="set-open" disabled={reset === 'busy'} onmouseenter={uiSound.hover} onclick={restartVoice}><RotateCcw size={14} />{reset === 'busy' ? tr('Riavvio…') : reset === 'done' ? tr('Riavviata') : tr('Riavvia')}</button>
        </section>
        {@render native(tr('Microfono e volume della chat vocale.'))}
      {:else if section === 'gamepad'}
        {@render toggle('Pad friendly', tr('Menu e scritte sempre per il controller, anche se tocchi il mouse. Mouse e tastiera restano attivi.'), $pad.only, choosePadOnly, 'is-gold')}
        <p class="pause-note">{tr('Anche senza, i menu passano da soli al controller appena lo usi.')}</p>
        {@render native(tr('Vibrazione, sensibilità e tipo di controllo.'))}
      {:else if section === 'mouse'}
        {@render native(tr('Sensibilità del mouse, inversione e associazione dei tasti.'))}
      {:else if section === 'keys'}
        <Keys {mode} {label} />
      {:else}
        <section class="set-card is-column">
          <dl class="pause-cards">
            <div><dt class="pause-label">{tr('Entrata')}</dt><dd>{DIRECTIONS[$note.direction]}</dd></div>
            <div><dt class="pause-label">{tr('Grandezza')}</dt><dd>{Math.round($note.scale * 100)}%</dd></div>
          </dl>
          <div class="set-row">
            <button class="set-open" onmouseenter={uiSound.hover} onclick={() => { uiSound.click(); openMenu('notify'); }}>{tr('Personalizza')}</button>
            <button class="set-open is-ghost" onmouseenter={uiSound.hover} onclick={() => { uiSound.select(); setNotifyPrefs(DEFAULT_NOTIFY); }}>{tr('Ripristina')}</button>
          </div>
        </section>
      {/if}
    </div>
  {/key}
</div>
