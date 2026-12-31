<script lang="ts">
  // Maxischermo nel mondo di gioco (1024x576, disegnato da ScreenClient.cs). Si guarda da lontano: poche cose, molto grandi.
  // Le animazioni partono solo quando cambia qualcosa, a riposo la pagina non si ridisegna.
  import { flip } from 'svelte/animate';
  import { fly } from 'svelte/transition';
  import { fmt, levelOf } from '../src/lib/level';
  import type { BoardRow, Boards, Match, Stats } from '../src/lib/types';
  import { tr } from '../src/lib/i18n';

  let mode = $state('lobby');
  let boards = $state<Boards | null>(null);
  let stats = $state<Stats | null>(null);
  let match = $state<Match | null>(null);

  function onMessage({ data: m }: MessageEvent) {
    if (m?.kind === 'mode') { mode = m.data; match = null; }
    else if (m?.kind === 'boards') boards = m.data;
    else if (m?.kind === 'stats') stats = m.data;
    else if (m?.kind === 'match') match = m.data?.match ?? null;
  }

  const lvl = $derived(levelOf(stats?.xp ?? 0));
  const best = $derived(boards?.drift[0]);
</script>

<svelte:window onmessage={onMessage} />

{#snippet list(rows: BoardRow[], level: boolean)}
  <ol>
    {#each rows as r, i (r.name + rows.slice(0, i).filter((x) => x.name === r.name).length)}
      <li animate:flip={{ duration: 500 }} in:fly={{ x: 60, duration: 400 }}>
        <span class="n">{i + 1}</span><span class="who">{r.name}</span><b>{level ? tr('Liv. {0}', r.level) : fmt(r.value)}</b>
      </li>
    {:else}
      <li class="none">{tr('Ancora nessuno: tocca a te')}</li>
    {/each}
  </ol>
{/snippet}

<div class="screen {mode}">
  {#if mode === 'drift'}
    <section class="big">
      <h1>{tr('Miglior derapata')}</h1>
      {#key best?.value}<p class="score" in:fly={{ y: 80, duration: 600 }}>{fmt(best?.value ?? 0)}</p>{/key}
      <p class="by">{best?.name ?? tr('Il primo record è tuo')}</p>
    </section>
    <section class="side">
      <h2>{tr('In pista adesso')}</h2>
      <ol>
        {#each match?.rows.slice(0, 5) ?? [] as r, i (r.id)}
          <li animate:flip={{ duration: 500 }}><span class="n">{i + 1}</span><span class="who">{r.name}</span><b>{fmt(Number(r.value) || 0)}</b></li>
        {:else}
          <li class="none">{tr('Pista libera')}</li>
        {/each}
      </ol>
    </section>
  {:else if mode === 'lobby'}
    <section class="big">
      <h1>{stats?.name || 'Nexo Legacy'}</h1>
      <p class="score">{tr('Liv. {0}', lvl.level)}</p>
      <div class="bar"><i style:transform={`scaleX(${lvl.into / lvl.need})`}></i></div>
      <dl>
        <div><dt>{tr('Kill')}</dt><dd>{fmt(stats?.kills ?? 0)}</dd></div>
        <div><dt>{tr('Vittorie')}</dt><dd>{fmt(stats?.wins ?? 0)}</dd></div>
        <div><dt>Drift</dt><dd>{fmt(stats?.drift ?? 0)}</dd></div>
      </dl>
    </section>
    <section class="side">
      <h2>{tr('I migliori')}</h2>
      {@render list((boards?.xp ?? []).slice(0, 5), true)}
    </section>
  {:else}
    <section class="big wide">
      <h1>{match?.title ?? tr('Classifica')}</h1>
      <ol>
        {#each match?.rows.slice(0, 5) ?? [] as r, i (r.id)}
          <li animate:flip={{ duration: 500 }}><span class="n">{i + 1}</span><span class="who">{r.name}</span><b>{r.value}</b></li>
        {:else}
          <li class="none">{tr('In attesa di giocatori')}</li>
        {/each}
      </ol>
    </section>
  {/if}
</div>

<style>
  @font-face {
    font-family: "Inter Variable";
    font-weight: 100 900;
    src: url("../node_modules/@fontsource-variable/inter/files/inter-latin-wght-normal.woff2") format("woff2-variations");
  }
  :global(body) { margin: 0; overflow: hidden; background: #080c14; }
  .screen {
    --ink: #090e1c; --main: #38bdf8; --panel: #13233f;
    box-sizing: border-box; width: 1024px; height: 576px; overflow: hidden;
    display: grid; grid-template-columns: 1fr 432px;
    background: var(--ink); color: #fff; font-family: "Inter Variable", system-ui, sans-serif;
    border: 8px solid var(--main);
  }
  .drift { --ink: #07070e; --main: #06b6d4; --panel: #1a1033; }
  .arena, .gungame, .duello { --ink: #0f1115; --main: #eab308; --panel: #2a2410; }
  .big { display: flex; flex-direction: column; justify-content: center; padding: 0 36px; min-width: 0; }
  .wide { grid-column: span 2; }
  .side { background: var(--panel); padding: 34px 28px; min-width: 0; }
  h1, h2, p, ol, dl, dd { margin: 0; padding: 0; }
  h1 { font-size: 46px; line-height: 1.1; font-weight: 750; letter-spacing: -0.03em; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
  h2 { font-size: 32px; font-weight: 700; margin-bottom: 18px; }
  .score { font-size: 124px; line-height: 1.15; font-weight: 850; letter-spacing: -0.055em; color: var(--main); font-variant-numeric: tabular-nums; white-space: nowrap; }
  .by { font-size: 40px; font-weight: 600; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
  .bar { height: 18px; margin: 10px 0 30px; border-radius: 9px; overflow: hidden; background: var(--panel); }
  .bar i { display: block; height: 100%; background: var(--main); transform-origin: left; transition: transform 800ms ease-out; }
  dl { display: flex; gap: 40px; }
  dt { font-size: 24px; color: #b3c0d2; }
  dd { font-size: 46px; font-weight: 750; font-variant-numeric: tabular-nums; }
  ol { list-style: none; }
  li { display: flex; align-items: baseline; gap: 14px; padding: 13px 0; font-size: 30px; font-weight: 600; border-top: 2px solid rgb(255 255 255 / 0.14); }
  li b { margin-left: auto; font-variant-numeric: tabular-nums; white-space: nowrap; color: var(--main); }
  .wide li { font-size: 44px; padding: 12px 0; }
  .wide h1 { margin-bottom: 18px; }
  .n { width: 24px; opacity: 0.6; }
  .who { min-width: 0; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
  .none { opacity: 0.75; font-weight: 500; }
</style>
