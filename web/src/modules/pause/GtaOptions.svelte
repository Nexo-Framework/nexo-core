<script lang="ts">
  // Opzioni vere di GTA dentro le nostre impostazioni: righe lette e cambiate dal menu di GTA, che resta aperto e invisibile (NuiClient.Gta.cs).
  import { ChevronLeft, ChevronRight, ExternalLink, Keyboard, LoaderCircle, RotateCcw } from '@lucide/svelte';
  import { onDestroy } from 'svelte';
  import { readable } from 'svelte/store';
  import { tr } from '../../lib/i18n';
  import { fetchNui } from '../../lib/nui';
  import { uiSound } from '../../lib/uiSounds';
  import { openGta, setGta, useGta, type GtaRow } from '../../store/settings';

  let { text, pages, started, failed, menu, keep }: { text: string; pages: [page: string, name: string][]; started: boolean; failed: boolean; menu: () => void; keep: () => void } = $props();

  const gta = readable(useGta.getState(), (set) => { set(useGta.getState()); return useGta.subscribe(set); });
  const inside = $derived(pages.filter(([id]) => id !== 'keymap'));
  // Tipo di schermo e risoluzione: in partita GTA puo' tenerli bloccati.
  const locked = $derived(page === 'video' && $gta.rows.some((r) => r.kind === 'list' && !r.on));
  let page = $state('');
  $effect(() => { if (failed) page = ''; });
  $effect(() => { if (started && !failed && !page && inside.length > 0) show(inside[0][0]); });

  function show(id: string) { page = id; openGta(id); }
  // Un cursore trascinato manda al massimo un valore ogni 60 ms, e l'ultimo sempre.
  let timer = 0, last: (() => void) | null = null;
  function slide(row: GtaRow, value: number) {
    last = () => setGta(row, value);
    if (timer) return;
    last(); last = null;
    timer = window.setTimeout(() => { timer = 0; last?.(); last = null; }, 60);
  }
  onDestroy(() => clearTimeout(timer));
  const step = (r: GtaRow, by: number) => { uiSound.click(); setGta(r, (r.value + by + r.max + 1) % (r.max + 1)); };
  // Da qui si passa un momento dal menu di GTA: poi la pausa riapre su questa sezione.
  const leave = (callback: string, data: object = {}) => { uiSound.click(); keep(); fetchNui(callback, data).catch(() => undefined); };
</script>

<section class="set-card is-column">
  <span class="set-info"><strong>{tr('Opzioni di GTA')}</strong><small>{text}</small></span>
  {#if !started || failed}
    {#if failed}<p class="pause-note">{tr('Le opzioni non si sono caricate. Riprova, o usa il menu di GTA.')}</p>{/if}
    <div class="set-row">
      {#if started}<button class="set-open" onmouseenter={uiSound.hover} onclick={() => { uiSound.click(); fetchNui('gtaRetry').catch(() => undefined); }}><RotateCcw size={15} />{tr('Riprova')}</button>{/if}
      <button class="set-open" onmouseenter={uiSound.hover} onclick={() => { uiSound.click(); menu(); }}><ExternalLink size={15} />{tr('Apri le impostazioni di GTA')}</button>
    </div>
  {:else}
    {#if inside.length > 1}
      <div class="set-chips is-two" role="group" aria-label={tr('Opzioni di GTA')}>
        {#each inside as [id, name] (id)}
          <button class={['set-chip', page === id && 'is-on']} aria-pressed={page === id} onmouseenter={uiSound.hover} onclick={() => { uiSound.click(); if (page !== id) show(id); }}>{name}</button>
        {/each}
      </div>
    {/if}
    {#if $gta.page === page && $gta.rows.length > 0}
      <div class="gta-rows">
        {#each $gta.rows as r (r.slot)}
          {#if r.kind === 'head'}
            <h4 class="pause-label">{r.label}</h4>
          {:else if r.kind === 'press'}
            <button class="set-open is-ghost" onmouseenter={uiSound.hover} onclick={() => leave('gtaPress', { slot: r.slot })}><RotateCcw size={14} />{r.label}</button>
          {:else}
            <div class={['gta-row', !r.on && 'is-off', r.changed && 'is-changed']}>
              <span>{r.label}</span>
              {#if r.kind === 'bar'}
                <input class="set-range" type="range" min="0" max={r.max} step="1" value={r.value} disabled={!r.on} aria-label={r.label} oninput={(e) => slide(r, Number(e.currentTarget.value))} onchange={uiSound.click} />
                <b>{Math.round((r.value / Math.max(1, r.max)) * 100)}%</b>
              {:else}
                <button class="gta-step" disabled={!r.on} aria-label={tr('{0}: precedente', r.label)} onclick={() => step(r, -1)}><ChevronLeft size={16} /></button>
                <b>{r.text}</b>
                <button class="gta-step" disabled={!r.on} aria-label={tr('{0}: successivo', r.label)} onclick={() => step(r, 1)}><ChevronRight size={16} /></button>
              {/if}
            </div>
          {/if}
        {/each}
      </div>
    {:else if inside.length > 0}
      <p class="pause-note gta-wait"><LoaderCircle size={15} />{tr('Leggo le opzioni di GTA…')}</p>
    {/if}
    {#if locked}<p class="pause-note">{tr('Le righe grigie qui non si possono cambiare. Per passare allo schermo intero premi Alt+Invio, oppure prova dal menu di GTA.')}</p>{/if}
    {#if $gta.dirty}
      <div class="gta-apply">
        <p class="pause-note">{tr('Alcune modifiche valgono solo dopo Applica: GTA ti chiede di confermare.')}</p>
        <button class="set-open is-apply" onmouseenter={uiSound.hover} onclick={() => leave('gtaApply')}>{tr('Applica')}</button>
      </div>
    {/if}
    {#each pages.filter(([id]) => id === 'keymap') as [id, name] (id)}
      <button class="set-open" onmouseenter={uiSound.hover} onclick={() => leave('gtaPage', { page: id })}><Keyboard size={15} />{name}</button>
    {/each}
    <button class="set-open is-ghost" onmouseenter={uiSound.hover} onclick={() => leave('gtaPage', { page: 'native' })}><ExternalLink size={15} />{tr('Apri il menu di GTA')}</button>
  {/if}
</section>
