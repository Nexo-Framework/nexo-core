<script lang="ts">
  // Bancone della Cyber Bar, con l'aspetto dell'inventario (TAB): bevande con icona, dettagli e borsa accanto.
  // Prezzi, soldi e posto li controlla sempre il server (resources/nexo_cyberbar/server.lua): qui si mostra e si chiede.
  import { onMount } from 'svelte';

  interface Bevanda { id: string; nome: string; prezzo: number; sete: number; fame: number; grammi: number; testo: string }
  interface Pezzo { slot: number; name: string; label: string; count: number }
  interface Stato { contanti: number; banca: number; grammi: number; massimo: number; posti: number; borsa: Pezzo[] }

  const RISORSA = (window as unknown as { GetParentResourceName?: () => string }).GetParentResourceName?.() ?? 'nexo_cyberbar';
  const MAX = 10;

  let aperto = $state(false);
  let en = $state(false);
  let semi = $state(false);
  let bevande = $state.raw<Bevanda[]>([]);
  let stato = $state.raw<Stato | null>(null);
  let scelta = $state('');
  let quanti = $state(1);
  let attesa = $state(false);
  let avviso = $state<{ bene: boolean; testo: string } | null>(null);
  let nuovo = $state(''); // appena comprato: lampeggia nella borsa
  let scade = 0, spegni = 0;

  const b = $derived(bevande.find((x) => x.id === scelta) ?? null);
  const totale = $derived(b ? b.prezzo * quanti : 0);
  const paga = $derived(!stato || !b ? '' : stato.contanti >= totale ? 'contanti' : stato.banca >= totale ? 'banca' : 'no');
  const pesa = $derived(!!stato && !!b && stato.grammi + b.grammi * quanti > stato.massimo);
  const posti = $derived.by(() => {
    const v: (Pezzo | null)[] = Array(stato?.posti ?? 40).fill(null);
    for (const p of stato?.borsa ?? []) if (p.slot >= 1 && p.slot <= v.length) v[p.slot - 1] = p;
    return v;
  });
  const hai = (id: string) => (stato?.borsa ?? []).reduce((n, p) => n + (p.name === id ? p.count : 0), 0);
  const tr = (it: string, ing: string) => (en ? ing : it);
  const kg = (g: number) => (g / 1000).toFixed(1).replace('.', en ? '.' : ',');
  const soldi = (n: number) => '$' + n.toLocaleString(en ? 'en-US' : 'it-IT');

  const chiedi = (nome: string, dati: object = {}) => void fetch(`https://${RISORSA}/${nome}`, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(dati) }).catch(() => {});
  function chiudi() { if (!aperto) return; aperto = false; chiedi('chiudi'); }
  function scegli(id: string) { if (id !== scelta) { scelta = id; quanti = 1; } avviso = null; }
  function compra() {
    if (!b || attesa || paga === 'no' || pesa) return;
    attesa = true; avviso = null;
    clearTimeout(scade); scade = window.setTimeout(() => (attesa = false), 4000); // il server non ha risposto: si puo' riprovare
    chiedi('compra', { id: b.id, quantita: quanti });
  }

  // Le icone sono quelle dell'inventario; un oggetto di altri script puo' averla in png o non averla.
  function manca(e: Event) {
    const img = e.currentTarget as HTMLImageElement;
    if (img.src.endsWith('.svg')) img.src = img.src.replace(/svg$/, 'png'); else img.style.visibility = 'hidden';
  }
  const icona = (nome: string) => `https://cfx-nui-ench_nui/oggetti/${encodeURIComponent(nome)}.svg`;

  onMount(() => {
    const ascolta = (e: MessageEvent) => {
      const m = e.data;
      if (!m || typeof m !== 'object') return;
      if (m.a === 'apri') {
        en = m.en; semi = m.semi; bevande = m.bevande; stato = m.stato; quanti = 1; avviso = null; attesa = false; nuovo = '';
        if (!bevande.some((x) => x.id === scelta)) scelta = bevande[0]?.id ?? '';
        aperto = true;
      } else if (m.a === 'esito') {
        clearTimeout(scade); attesa = false;
        if (m.stato) stato = m.stato;
        avviso = { bene: m.bene, testo: m.testo };
        if (m.bene) { nuovo = m.id; quanti = 1; clearTimeout(spegni); spegni = window.setTimeout(() => (nuovo = ''), 1400); }
      } else if (m.a === 'chiudi') aperto = false;
    };
    const tasto = (e: KeyboardEvent) => {
      if (!aperto) return;
      const i = bevande.findIndex((x) => x.id === scelta);
      const vai = (d: number) => { const n = i + d; if (n >= 0 && n < bevande.length) scegli(bevande[n].id); };
      if (e.key === 'Escape' || e.key === 'Backspace') chiudi();
      else if (e.key === 'ArrowRight') vai(1); else if (e.key === 'ArrowLeft') vai(-1);
      else if (e.key === 'ArrowDown') vai(3); else if (e.key === 'ArrowUp') vai(-3);
      else if (e.key === '+') quanti = Math.min(MAX, quanti + 1); else if (e.key === '-') quanti = Math.max(1, quanti - 1);
      else if (e.key === 'Enter' && !e.repeat) compra(); else return;
      e.preventDefault();
    };
    addEventListener('message', ascolta); addEventListener('keydown', tasto);
    return () => { removeEventListener('message', ascolta); removeEventListener('keydown', tasto); };
  });
</script>

{#if aperto && stato}
  <div class={['velo', { semi }]}>
    <main>
      <header>
        <img class="marchio" src={icona('nexo_lager')} alt="" onerror={manca} />
        <div class="testa">
          <h1>Cyber Bar NEXO 6</h1>
          <p>{tr('Scegli da bere: quello che compri va nella tua borsa', 'Pick a drink: what you buy goes in your bag')}</p>
        </div>
        <dl>
          <div><dt>{tr('Contanti', 'Cash')}</dt><dd>{soldi(stato.contanti)}</dd></div>
          <div><dt>{tr('Banca', 'Bank')}</dt><dd>{soldi(stato.banca)}</dd></div>
        </dl>
        <button class="esci" onclick={chiudi} aria-label={tr('Chiudi', 'Close')}><kbd>ESC</kbd> ✕</button>
      </header>

      <div class="colonne">
        <section class="lista" aria-label={tr('Bevande', 'Drinks')}>
          {#each bevande as x (x.id)}
            <button class={['voce', { scelta: x.id === scelta, cara: stato.contanti < x.prezzo && stato.banca < x.prezzo }]} aria-pressed={x.id === scelta} onclick={() => scegli(x.id)}>
              {#if hai(x.id)}<span class="hai">x{hai(x.id)}</span>{/if}
              <img src={icona(x.id)} alt="" draggable="false" onerror={manca} />
              <strong>{x.nome.replace('NEXO ', '')}</strong>
              <span class="prezzo">{soldi(x.prezzo)}</span>
            </button>
          {/each}
        </section>

        {#if b}
          <aside>
            {#key b.id}<div class="grande"><img src={icona(b.id)} alt="" draggable="false" onerror={manca} /></div>{/key}
            <div class="dati">
              <h2>{b.nome}</h2>
              <p>{b.testo}</p>
              <ul>
                <li class="sete"><b>+{b.sete}</b> {tr('sete', 'thirst')}</li>
                {#if b.fame}<li class="fame"><b>+{b.fame}</b> {tr('fame', 'hunger')}</li>{/if}
                <li><b>{kg(b.grammi)}</b> kg</li>
              </ul>
              <div class="quanti">
                <span>{tr('Quantità', 'Quantity')}</span>
                <button onclick={() => (quanti = Math.max(1, quanti - 1))} disabled={quanti <= 1} aria-label={tr('Uno in meno', 'One less')}>−</button>
                <output>{quanti}</output>
                <button onclick={() => (quanti = Math.min(MAX, quanti + 1))} disabled={quanti >= MAX} aria-label={tr('Uno in più', 'One more')}>+</button>
              </div>
              <button class="compra" onclick={compra} disabled={attesa || paga === 'no' || pesa}>
                {#if paga === 'no'}{tr('Non hai abbastanza soldi', 'Not enough money')}
                {:else if pesa}{tr('Pesa troppo per la tua borsa', 'Too heavy for your bag')}
                {:else}{tr('Compra', 'Buy')} · {soldi(totale)}{/if}
              </button>
              <p class={['nota', avviso && (avviso.bene ? 'bene' : 'male')]} role="status">
                {avviso ? avviso.testo : paga === 'banca' ? tr('I contanti non bastano: paghi dalla banca', 'Not enough cash: paid from the bank') : ''}
              </p>
            </div>
          </aside>
        {/if}

        <section class="borsa">
          <div class="peso"><h2>{tr('La tua borsa', 'Your bag')}</h2><span><b>{kg(stato.grammi)}</b> / {kg(stato.massimo)} kg</span></div>
          <div class="barra"><i class:piena={stato.grammi / stato.massimo > 0.85} style:transform="scaleX({Math.min(1, stato.grammi / stato.massimo)})"></i></div>
          <div class="posti">
            {#each posti as p, i (i)}
              <div class={['posto', { pieno: p, nuovo: p && p.name === nuovo }]} title={p?.label}>
                {#if i < 5}<span class="numero">{i + 1}</span>{/if}
                {#if p}
                  {#key p.name}<img src={icona(p.name)} alt={p.label} draggable="false" onerror={manca} />{/key}
                  {#if p.count > 1}<span class="conta">x{p.count}</span>{/if}
                {/if}
              </div>
            {/each}
          </div>
        </section>
      </div>
    </main>
  </div>
{/if}

<style>
  @font-face { font-family: 'Plus Jakarta Sans Variable'; font-weight: 200 800; src: url('../node_modules/@fontsource-variable/plus-jakarta-sans/files/plus-jakarta-sans-latin-wght-normal.woff2') format('woff2'); }
  @font-face { font-family: 'Saira Variable'; font-weight: 100 900; src: url('../node_modules/@fontsource-variable/saira/files/saira-latin-wght-normal.woff2') format('woff2'); }
  :global(html), :global(body) { margin: 0; height: 100%; overflow: hidden; background: transparent; user-select: none; }
  h1, h2, p, dl, dd, ul { margin: 0; padding: 0; }
  button { font: inherit; color: inherit; border: 0; background: none; cursor: pointer; }
  button:disabled { cursor: default; }
  button:focus-visible { outline: 2px solid #10b981; outline-offset: 2px; }

  /* Colori del tema RP (web/src/themes.css, nopixel): gli stessi dell'inventario. */
  .velo { position: fixed; inset: 0; display: grid; place-items: center; font: 500 calc(100vh / 1080 * 16) 'Plus Jakarta Sans Variable', sans-serif; color: #f1f5f9; background: linear-gradient(rgba(0, 0, 0, 0.25), rgba(0, 0, 0, 0.55)); font-variant-numeric: tabular-nums; }
  .velo.semi { font-family: 'Saira Variable', sans-serif; }
  main { padding: 1.25em; border: 1px solid rgba(45, 212, 191, 0.18); border-radius: 0.65em; background: radial-gradient(120% 90% at 0 0, rgba(16, 185, 129, 0.1), transparent 55%), rgba(8, 12, 22, 0.97); box-shadow: 0 22px 48px rgba(0, 0, 0, 0.55); animation: entra 0.18s ease-out; }
  header { display: flex; align-items: center; gap: 0.8em; margin-bottom: 1.1em; }
  .marchio { width: 2.7em; height: 2.7em; padding: 0.2em; box-sizing: border-box; border-radius: 0.5em; background: rgba(16, 185, 129, 0.15); }
  .testa { flex: 1; }
  h1 { font-size: 1.1em; font-weight: 700; }
  .testa p { font-size: 0.8em; color: #94a3b8; }
  dl { display: flex; gap: 0.5em; }
  dl div { padding: 0.35em 0.8em; border-radius: 0.45em; background: rgba(255, 255, 255, 0.05); text-align: right; }
  dt { font-size: 0.68em; color: #94a3b8; }
  dd { font-size: 0.95em; font-weight: 700; color: #6ee7b7; }
  .esci { padding: 0.5em 0.6em; font-size: 0.75em; color: #94a3b8; }
  .esci:hover { color: #fff; }
  kbd { font: inherit; padding: 0.1em 0.4em; border: 1px solid rgba(255, 255, 255, 0.2); border-radius: 0.3em; }

  .colonne { display: flex; gap: 1.25em; align-items: stretch; }
  .lista { display: grid; grid-template-columns: repeat(3, 7.4em); grid-auto-rows: 9.1em; gap: 0.5em; }
  .voce { position: relative; display: flex; flex-direction: column; align-items: center; justify-content: center; gap: 0.15em; border: 1px solid rgba(255, 255, 255, 0.08); border-radius: 0.55em; background: linear-gradient(to top, rgba(52, 211, 153, 0.12), rgba(255, 255, 255, 0.03)); transition: border-color 0.12s, background 0.12s; }
  .voce img { width: 4.4em; height: 4.4em; transition: transform 0.15s ease-out; }
  .voce:hover { border-color: rgba(110, 231, 183, 0.45); }
  .voce:hover img, .voce.scelta img { transform: translateY(-0.12em) scale(1.08); }
  .voce.scelta { border-color: #10b981; background: linear-gradient(to top, rgba(16, 185, 129, 0.3), rgba(16, 185, 129, 0.06)); }
  .voce strong { font-size: 0.86em; font-weight: 600; }
  .prezzo { font-size: 0.84em; font-weight: 700; color: #6ee7b7; }
  .cara img { opacity: 0.4; }
  .cara .prezzo { color: #fda4af; }
  .hai { position: absolute; right: 0.5em; top: 0.4em; font-size: 0.7em; font-weight: 700; color: #cbd5e1; }

  aside { width: 15.5em; display: flex; flex-direction: column; border: 1px solid rgba(52, 211, 153, 0.25); border-radius: 0.55em; overflow: hidden; background: linear-gradient(rgba(52, 211, 153, 0.15), transparent); }
  .grande { flex: 1; display: grid; place-items: center; min-height: 8.5em; }
  .grande img { width: 7.4em; height: 7.4em; animation: arriva 0.22s cubic-bezier(0.2, 0.9, 0.25, 1); }
  .dati { padding: 0.9em; background: rgba(0, 0, 0, 0.3); }
  h2 { font-size: 1.05em; font-weight: 700; }
  .dati > p:not(.nota) { margin-top: 0.3em; font-size: 0.82em; color: #cbd5e1; }
  ul { display: flex; gap: 0.35em; margin-top: 0.7em; list-style: none; }
  li { padding: 0.25em 0.6em; border-radius: 0.4em; font-size: 0.76em; background: rgba(255, 255, 255, 0.07); color: #cbd5e1; }
  .sete { color: #7dd3fc; background: rgba(56, 189, 248, 0.13); }
  .fame { color: #fcd34d; background: rgba(251, 191, 36, 0.13); }
  .quanti { display: flex; align-items: center; margin-top: 0.9em; font-size: 0.85em; color: #94a3b8; }
  .quanti span { flex: 1; }
  .quanti button { width: 2.2em; height: 2.2em; border-radius: 0.4em; background: rgba(255, 255, 255, 0.09); color: #fff; font-weight: 700; }
  .quanti button:hover:enabled { background: rgba(255, 255, 255, 0.18); }
  .quanti button:disabled { opacity: 0.35; }
  output { width: 2.6em; text-align: center; font-size: 1.1em; font-weight: 700; color: #fff; }
  .compra { width: 100%; margin-top: 0.8em; padding: 0.75em 0.4em; border-radius: 0.45em; font-size: 0.88em; font-weight: 700; color: #022c22; background: #10b981; }
  .compra:hover:enabled { background: #34d399; }
  .compra:disabled { color: #94a3b8; background: rgba(255, 255, 255, 0.1); }
  .nota { min-height: 2.6em; margin-top: 0.6em; font-size: 0.76em; line-height: 1.3; color: #94a3b8; }
  .nota.bene { color: #6ee7b7; }
  .nota.male { color: #fda4af; }

  .borsa { width: 21.9em; }
  .peso { display: flex; align-items: baseline; justify-content: space-between; font-size: 0.95em; }
  .peso span { font-size: 0.75em; color: #94a3b8; }
  .peso b { color: #e2e8f0; }
  .barra { height: 0.35em; margin: 0.45em 0 0.75em; border-radius: 1em; overflow: hidden; background: rgba(255, 255, 255, 0.1); }
  .barra i { display: block; height: 100%; background: #10b981; transform-origin: left; transition: transform 0.25s; }
  .barra .piena { background: #fbbf24; }
  .posti { display: grid; grid-template-columns: repeat(5, 4em); grid-auto-rows: 4em; gap: 0.375em; max-height: 25.9em; overflow-y: auto; padding-right: 0.3em; scrollbar-width: thin; scrollbar-color: rgba(255, 255, 255, 0.2) transparent; }
  .posto { position: relative; display: grid; place-items: center; border: 1px solid rgba(255, 255, 255, 0.06); border-radius: 0.5em; background: rgba(0, 0, 0, 0.3); }
  .posto.pieno { border-color: rgba(255, 255, 255, 0.12); background: linear-gradient(to top, rgba(148, 163, 184, 0.12), rgba(255, 255, 255, 0.03)); }
  .posto img { width: 2.4em; height: 2.4em; object-fit: contain; font-size: 1em; color: transparent; }
  .numero { position: absolute; left: 0.5em; top: 0.25em; font-size: 0.65em; color: #fcd34d; }
  .conta { position: absolute; right: 0.5em; bottom: 0.3em; font-size: 0.7em; font-weight: 700; }
  .posto.nuovo { animation: preso 0.7s ease-out 2; }

  @keyframes entra { from { opacity: 0; transform: scale(0.98); } }
  @keyframes arriva { from { opacity: 0; transform: translateY(0.6em) scale(0.85); } }
  @keyframes preso { 30% { border-color: #10b981; background: rgba(16, 185, 129, 0.4); } }
</style>
