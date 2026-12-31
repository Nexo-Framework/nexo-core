<script lang="ts">
  // Scheda del selettore di entita'. I dati arrivano da resources/nexo_selettore/client.lua, gia' nella lingua del server.
  import { onMount } from 'svelte';

  interface Parte { titolo: string; righe: [string, string][] }
  interface Dati { titolo: string; pieno: boolean; parti: Parte[]; posto: number; quanti: number }

  let aperto = $state(false);
  let fermo = $state(false);
  let en = $state(false);
  let dati = $state<Dati | null>(null);
  let detto = $state(''); // cosa e' appena stato copiato o salvato
  let timer = 0;
  const tr = (it: string, inglese: string) => (en ? inglese : it);

  const manda = (cosa: string, corpo: object = {}) => {
    const nome = (window as unknown as { GetParentResourceName?: () => string }).GetParentResourceName?.();
    if (nome) void fetch(`https://${nome}/${cosa}`, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(corpo) }).catch(() => undefined);
  };
  const avviso = (id: string) => { detto = id; clearTimeout(timer); timer = window.setTimeout(() => (detto = ''), 1600); };

  // Nel gioco navigator.clipboard e' bloccato: si copia da un campo nascosto.
  function copia(testo: string, id: string) {
    const campo = document.createElement('textarea');
    campo.value = testo;
    campo.style.cssText = 'position:fixed;opacity:0';
    document.body.append(campo);
    campo.select();
    document.execCommand('copy');
    campo.remove();
    avviso(id);
  }
  const tutto = () => dati ? [dati.titolo, ...dati.parti.flatMap((p) => ['', `[${p.titolo}]`, ...p.righe.map(([n, v]) => `${n}: ${v}`)])].join('\n') : '';

  onMount(() => {
    const ascolta = (e: MessageEvent) => {
      const m = e.data;
      if (!m || typeof m !== 'object') return;
      if (m.a === 'apri') { en = !!m.en; dati = null; detto = ''; fermo = false; aperto = true; }
      else if (m.a === 'chiudi') { aperto = false; fermo = false; }
      else if (m.a === 'fermo') fermo = !!m.si;
      else if (m.a === 'dati') dati = m;
      else if (m.a === 'salvato') avviso(m.ok ? 'salvato' : 'errore');
    };
    const tasto = (e: KeyboardEvent) => {
      if (!fermo) return;
      if (e.key === 'Escape') { e.preventDefault(); manda('chiudi'); }
      else if (e.key === 'Backspace') { e.preventDefault(); manda('mira'); }
    };
    addEventListener('message', ascolta);
    addEventListener('keydown', tasto);
    return () => { removeEventListener('message', ascolta); removeEventListener('keydown', tasto); };
  });
</script>

{#if aperto}
  {#if !fermo}<div class="mirino"></div>{/if}
  <section class={['scheda', fermo && 'fermo']}>
    <header>
      <small>{fermo ? tr('Oggetto scelto', 'Selected') : tr('Selettore entità', 'Entity selector')}</small>
      <strong>{dati?.titolo ?? tr('Mira un oggetto', 'Aim at an object')}</strong>
      {#if dati && dati.quanti > 1}
        <div class="giro">
          {#if fermo}<button aria-label={tr('Precedente', 'Previous')} onclick={() => manda('gira', { di: -1 })}>‹</button>{/if}
          <span>{tr(`${dati.posto} di ${dati.quanti} sotto il mirino`, `${dati.posto} of ${dati.quanti} under the crosshair`)}</span>
          {#if fermo}<button aria-label={tr('Successivo', 'Next')} onclick={() => manda('gira', { di: 1 })}>›</button>{/if}
        </div>
      {/if}
    </header>
    <div class="corpo">
      {#each dati?.parti ?? [] as parte, i (i)}
        <h2>{parte.titolo}</h2>
        {#each parte.righe as [nome, valore], k (k)}
          <button class="riga" disabled={!fermo} title={tr('Copia', 'Copy')} onclick={() => copia(valore, `${i}-${k}`)}>
            <span>{nome}</span><b>{detto === `${i}-${k}` ? tr('Copiato', 'Copied') : valore}</b>
          </button>
        {/each}
      {/each}
    </div>
    <footer>
      {#if fermo}
        <button class="primo" onclick={() => manda('salva', { testo: tutto() })}>{detto === 'salvato' ? tr('Salvato', 'Saved') : detto === 'errore' ? tr('Non salvato, riprova', 'Not saved, retry') : tr('Salva', 'Save')}</button>
        <button onclick={() => copia(tutto(), 'tutto')}>{detto === 'tutto' ? tr('Copiato', 'Copied') : tr('Copia tutto', 'Copy all')}</button>
        <button onclick={() => manda('mira')}>{tr('Mira ancora', 'Aim again')}</button>
        <button onclick={() => manda('chiudi')}>{tr('Chiudi', 'Close')}</button>
      {:else}
        <p><kbd>{tr('Clic', 'Click')}</kbd> {tr('scegli', 'select')} <kbd>{tr('Rotella', 'Wheel')}</kbd> {tr('cambia oggetto', 'next object')} <kbd>Esc</kbd> {tr('chiudi', 'close')}</p>
      {/if}
    </footer>
  </section>
{/if}

<style>
  @font-face { font-family: 'Chakra Petch'; font-weight: 600; font-display: block; src: url('../node_modules/@fontsource/chakra-petch/files/chakra-petch-latin-600-normal.woff2') format('woff2'); }
  @font-face { font-family: 'Plex'; font-weight: 400; font-display: block; src: url('../node_modules/@fontsource/ibm-plex-mono/files/ibm-plex-mono-latin-400-normal.woff2') format('woff2'); }
  :global(html, body) { margin: 0; background: transparent; overflow: hidden; }
  .mirino { position: fixed; left: 50%; top: 50%; width: 0.9vh; height: 0.9vh; margin: -0.45vh 0 0 -0.45vh; box-sizing: border-box; border: 0.2vh solid #22d3ee; border-radius: 50%; box-shadow: 0 0 0 0.1vh rgb(0 0 0 / 0.6); }
  .scheda {
    position: fixed; right: 2.4vh; top: 50%; transform: translateY(-50%); width: 25em; max-height: 88vh; display: flex; flex-direction: column;
    font: 600 calc(100vh / 1080 * 15) 'Chakra Petch', sans-serif; color: #e8f1f5; background: rgb(9 14 20 / 0.9); border: 1px solid rgb(148 190 210 / 0.22); border-radius: 0.9em; overflow: hidden;
  }
  .scheda.fermo { border-color: #22d3ee; }
  header { padding: 0.9em 1.1em 0.75em; border-bottom: 1px solid rgb(148 190 210 / 0.16); }
  small { display: block; color: #22d3ee; font-size: 0.85em; }
  strong { display: block; margin-top: 0.1em; font-size: 1.25em; line-height: 1.2; overflow-wrap: anywhere; }
  .giro { display: flex; align-items: center; gap: 0.6em; margin-top: 0.4em; font-size: 0.88em; color: #a9bcc7; }
  .corpo { overflow-y: auto; padding: 0.2em 0.5em 0.7em; }
  .corpo::-webkit-scrollbar { width: 6px; }
  .corpo::-webkit-scrollbar-thumb { background: rgb(148 190 210 / 0.35); border-radius: 3px; }
  h2 { margin: 0.75em 0.6em 0.15em; font-size: 0.88em; color: #8fd9e8; }
  button { font: inherit; color: inherit; background: rgb(148 190 210 / 0.12); border: 1px solid transparent; border-radius: 0.5em; padding: 0.45em 0.8em; cursor: pointer; }
  button:hover { background: rgb(148 190 210 / 0.24); }
  button:focus-visible { outline: 2px solid #22d3ee; }
  .giro button { padding: 0 0.6em; font-size: 1.3em; line-height: 1.2; }
  .riga { display: flex; justify-content: space-between; align-items: baseline; gap: 1em; width: 100%; padding: 0.2em 0.6em; background: none; text-align: left; font-size: 0.88em; }
  .riga:disabled { cursor: default; background: none; }
  .riga span { flex: none; max-width: 48%; color: #a9bcc7; }
  .riga b { font: 400 0.95em 'Plex', monospace; text-align: right; overflow-wrap: anywhere; }
  footer { display: flex; flex-wrap: wrap; gap: 0.5em; padding: 0.75em 1.1em; border-top: 1px solid rgb(148 190 210 / 0.16); font-size: 0.9em; }
  footer p { margin: 0; color: #a9bcc7; line-height: 1.9; }
  .primo { background: #22d3ee; color: #06222a; }
  .primo:hover { background: #67e3f5; }
  kbd { font: inherit; color: #e8f1f5; border: 1px solid rgb(148 190 210 / 0.4); border-radius: 0.35em; padding: 0.05em 0.45em; margin-left: 0.4em; }
  kbd:first-child { margin-left: 0; }
</style>
