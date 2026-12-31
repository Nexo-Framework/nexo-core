<script lang="ts">
  // Tasti della modalità in cui si è, poi quelli di sempre. Col controller si vedono i suoi pulsanti.
  import { readable } from 'svelte/store';
  import { tr } from '../../lib/i18n';
  import { COMMON_KEYS, modeKeys, PAD_COMMON, type KeyHint } from '../../lib/keys';
  import { usePad } from '../../store/pad';

  let { mode, label }: { mode: string; label: string } = $props();
  const pad = readable(usePad.getState(), (set) => { set(usePad.getState()); return usePad.subscribe(set); });
  const own = $derived(modeKeys(mode, $pad.active));
</script>

{#snippet list(title: string, items: KeyHint[])}
  <section class="pause-keys">
    <h2 class="pause-label">{title}</h2>
    {#each items as k (k.label)}
      <div><span>{k.label}{#if k.hold}<em>{tr('tieni premuto')}</em>{/if}</span><span class="pause-kbds">{#each k.keys as key (key)}<kbd>{key}</kbd>{/each}</span></div>
    {/each}
  </section>
{/snippet}

{#if own.length > 0}{@render list(label, own)}{/if}
{@render list(tr('Sempre'), $pad.active ? PAD_COMMON : COMMON_KEYS)}
<p class="pause-note">{$pad.active ? tr('Pulsanti con i nomi Xbox. Guida, mira e sparo sono quelli di GTA.') : tr('Si cambiano dalle impostazioni di GTA, alla voce Associazioni tasti, FiveM.')}</p>
