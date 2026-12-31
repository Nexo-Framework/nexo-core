<script lang="ts">
  // Tablet con la mappa (tasto M). I dati arrivano da resources/nexo_mappa/client.lua; qui si disegna e si manda solo cio' che il giocatore sceglie.
  // EN: map tablet (M key). Data comes from client.lua; the page draws it and sends back the player's choices.
  import { onMount, tick } from 'svelte';
  import { Crosshair, Layers, LocateFixed, MapPin, Maximize, Minus, Navigation, Palette, Plus, Search, Siren, Trash2, X } from '@lucide/svelte';
  import { CODICI, caricaFoto, codiceVicino, disegna, type Forme, type Vista } from './disegno';
  import { INIZIO, NOMI, STRADE, TEMI, type Scelte } from './stili';
  import { TIPI, type Emergenza, type Io, type Luoghi, type Punto } from './tipi';
  import { suona } from './suoni';

  type Scheda = 'luoghi' | 'livelli' | 'emergenza' | 'aspetto';
  const ZOOM_MIN = 0.045;
  const ZOOM_MAX = 3;
  const GANG = ['#a855f7', '#22c55e', '#ef4444'];

  let aperto = $state(false);
  let esce = $state(false);
  let en = $state(false);
  let modo = $state('lobby');
  let guarda = $state('lobby'); // modalita' che si sta guardando
  let luoghi = $state.raw<Record<string, Luoghi>>({});
  let emergenze = $state.raw<Emergenza[]>([]);
  let ente = $state(''); // organizzazione che puo' creare zone, vuoto = nessuna
  let io = $state.raw<Io>({ x: 0, y: 0, h: 0 });
  let scheda = $state<Scheda>('luoghi');
  let cerca = $state('');
  let scelto = $state.raw<{ n: string; x: number; y: number; via?: string; zona?: string; id?: number } | null>(null);
  let nuova = $state({ nome: '', r: 120, c: '#ef4444', minuti: 15 });
  let errore = $state('');
  let vista = $state.raw<Vista>({ x: 0, y: 0, zoom: 0.2 });
  let segue = $state(true);
  let largo = $state(0);
  let alto = $state(0);
  let foto = $state(0);
  let caratteri = $state(0);
  let tela = $state<HTMLCanvasElement>();
  let s = $state<Scelte>(leggi());
  const tr = (it: string, inglese: string) => (en ? inglese : it);

  function leggi(): Scelte {
    try { return { ...INIZIO, ...JSON.parse(localStorage.getItem('nexo_mappa') ?? '{}') }; } catch { return { ...INIZIO }; }
  }
  async function manda<T>(cosa: string, corpo: object = {}): Promise<T | null> {
    const nome = (window as unknown as { GetParentResourceName?: () => string }).GetParentResourceName?.();
    if (!nome) return null;
    try { return (await (await fetch(`https://${nome}/${cosa}`, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(corpo) })).json()) as T; } catch { return null; }
  }
  const colori = () => manda('colori', { accento: s.accento, sfondo: s.sfondo, percorso: s.percorso });
  let primo = true;
  $effect(() => {
    const testo = JSON.stringify(s);
    if (primo) { primo = false; return; }
    try { localStorage.setItem('nexo_mappa', testo); } catch { /* resta per questa volta */ }
  });
  const tocco = (q: Parameters<typeof suona>[0] = 'tocco') => { if (s.suoni) suona(q); };

  const qui = $derived<Luoghi>(luoghi[guarda] ?? { nome: '', punti: [], cerchi: [], linee: [], aree: [] });
  const forme = $derived<Forme>({
    cerchi: [
      ...qui.cerchi.map((o) => {
        const g = guarda === modo ? io.gang?.find((q) => q.n === o.n) : undefined;
        if (!g) return o;
        return { ...o, c: GANG[g.o] ?? '#94a3b8', nota: g.o < 0 ? tr('libera', 'free') : g.p > 0 ? `${g.p}%` : '' };
      }),
      ...(guarda === modo ? (io.anelli ?? []).map((a) => ({ ...a, n: '' })) : []),
      ...emergenze.map((z) => ({ n: z.n, x: z.x, y: z.y, r: z.r, c: z.c, nota: z.ente })),
    ],
    linee: qui.linee,
    aree: qui.aree,
  });
  const modi = $derived(Object.entries(luoghi).filter(([id, l]) => id === modo || l.punti.length + l.cerchi.length + l.linee.length + l.aree.length));
  const visibili = $derived(qui.punti.filter((p) => !s.spente.includes(p.t)));
  const tipi = $derived([...new Set(qui.punti.map((p) => p.t))]);
  const dist = (p: { x: number; y: number }) => Math.hypot(p.x - io.x, p.y - io.y);
  const metri = (m: number) => (m < 1000 ? `${Math.round(m)} m` : `${(m / 1000).toFixed(1).replace('.', en ? '.' : ',')} km`);
  const elenco = $derived.by(() => {
    const q = cerca.trim().toLowerCase();
    const tutti: (Punto & { c?: string })[] = [...qui.punti, ...qui.cerchi.map((c) => ({ t: 'base', n: c.n, x: c.x, y: c.y, c: c.c }))];
    const codici: typeof tutti = /^\d{2,4}$/.test(q) ? CODICI.filter((c) => String(c.n).startsWith(q)).slice(0, 12).map((c) => ({ t: '', n: `${tr('Codice', 'Postal')} ${c.n}`, x: c.x, y: c.y })) : [];
    return [...codici, ...tutti.filter((p) => !q || p.n.toLowerCase().includes(q) || tr(TIPI[p.t]?.it ?? '', TIPI[p.t]?.en ?? '').toLowerCase().includes(q)).sort((a, b) => dist(a) - dist(b))];
  });
  const mioCodice = $derived(codiceVicino(io.x, io.y));
  const px = (x: number) => largo / 2 + (x - vista.x) * vista.zoom;
  const py = (y: number) => alto / 2 - (y - vista.y) * vista.zoom;
  const dentro = (x: number, y: number) => px(x) > -30 && px(x) < largo + 30 && py(y) > -30 && py(y) < alto + 30;
  const righello = $derived([20, 50, 100, 200, 500, 1000, 2000, 5000].find((m) => m * vista.zoom > 60) ?? 5000);

  $effect(() => {
    if (!aperto || !tela || !largo || !alto) return;
    void foto; void caratteri;
    const pin = visibili, v = vista, scelte = $state.snapshot(s) as Scelte, f = forme, inglese = en, t = tela, w = largo, h = alto;
    const id = requestAnimationFrame(() => {
      const k = Math.min(2, devicePixelRatio || 1);
      if (t.width !== Math.round(w * k) || t.height !== Math.round(h * k)) { t.width = Math.round(w * k); t.height = Math.round(h * k); }
      const c = t.getContext('2d', { alpha: false })!;
      c.setTransform(k, 0, 0, k, 0, 0);
      disegna(c, w, h, v, scelte, f, inglese, pin);
    });
    return () => cancelAnimationFrame(id);
  });
  $effect(() => { if (aperto && s.base === 'satellite') caricaFoto(() => (foto += 1)); });

  const limita = (z: number) => Math.min(ZOOM_MAX, Math.max(ZOOM_MIN, z));
  function zoom(k: number, dx = 0, dy = 0) {
    const z = limita(vista.zoom * k);
    if (segue && !dx && !dy) vista = { ...vista, zoom: z };
    else { segue = false; vista = { x: vista.x + dx / vista.zoom - dx / z, y: vista.y - dy / vista.zoom + dy / z, zoom: z }; }
  }
  function vai(x: number, y: number, z = Math.max(vista.zoom, 0.5)) {
    segue = false;
    const da = vista;
    const t0 = performance.now();
    const passo = (t: number) => {
      const k = Math.min(1, (t - t0) / 450);
      const e = 1 - (1 - k) ** 3;
      vista = { x: da.x + (x - da.x) * e, y: da.y + (y - da.y) * e, zoom: da.zoom * (z / da.zoom) ** e };
      if (k < 1 && !preso) requestAnimationFrame(passo);
    };
    requestAnimationFrame(passo);
  }
  /** Inquadra tutto quello che c'e' nella modalita'. */
  function tutto(subito = false) {
    const xs: number[] = [];
    const ys: number[] = [];
    const m = (x: number, y: number, r = 0) => { xs.push(x - r, x + r); ys.push(y - r, y + r); };
    qui.punti.forEach((p) => m(p.x, p.y));
    qui.cerchi.forEach((c) => m(c.x, c.y, c.r));
    [...qui.linee, ...qui.aree].forEach((l) => { for (let i = 0; i < l.p.length; i += 2) m(l.p[i], l.p[i + 1]); });
    if (!xs.length) { vai(450, 1900, limita(alto / 12500)); return; }
    const a = Math.min(...xs), b = Math.max(...xs), c = Math.min(...ys), d = Math.max(...ys);
    const z = limita(Math.min(largo / (b - a + 60), alto / (d - c + 60)) * 0.82);
    if (subito) { segue = false; vista = { x: (a + b) / 2, y: (c + d) / 2, zoom: z }; }
    else vai((a + b) / 2, (c + d) / 2, z);
  }
  function suDiMe() { vai(io.x, io.y, Math.max(vista.zoom, 0.35)); setTimeout(() => (segue = true), 470); }

  let preso = false;
  let mosso = false;
  let ultimo = { x: 0, y: 0 };
  // Il tablet e' inclinato solo mentre si apre: da fermo un pixel dello schermo e' un pixel della tela.
  const punto = (e: MouseEvent) => { const b = tela!.getBoundingClientRect(); return { x: ((e.clientX - b.left) * largo) / b.width, y: ((e.clientY - b.top) * alto) / b.height }; };
  const mondo = (p: { x: number; y: number }) => ({ x: Math.round((vista.x + (p.x - largo / 2) / vista.zoom) * 10) / 10, y: Math.round((vista.y - (p.y - alto / 2) / vista.zoom) * 10) / 10 });
  function giu(e: PointerEvent) { if (e.button !== 0) return; (e.currentTarget as HTMLElement).setPointerCapture(e.pointerId); preso = true; mosso = false; ultimo = punto(e); }
  function muove(e: PointerEvent) {
    if (!preso) return;
    const p = punto(e);
    const dx = p.x - ultimo.x, dy = p.y - ultimo.y;
    if (!mosso && Math.hypot(dx, dy) < 5) return;
    mosso = true; segue = false; ultimo = p;
    vista = { ...vista, x: vista.x - dx / vista.zoom, y: vista.y + dy / vista.zoom };
  }
  function su(e: PointerEvent) {
    if (!preso) return;
    preso = false;
    if (!mosso) { const m = mondo(punto(e)); void apriPunto('', m.x, m.y); }
  }
  async function apriPunto(n: string, x: number, y: number, id?: number) {
    tocco();
    const z = id === undefined && !n ? emergenze.find((q) => Math.hypot(q.x - x, q.y - y) < q.r) : undefined;
    scelto = { n: n || z?.n || tr('Punto sulla mappa', 'Point on the map'), x, y, id: z?.id };
    const r = await manda<{ via: string; zona: string }>('dove', { x, y });
    if (r && scelto && scelto.x === x && scelto.y === y) scelto = { ...scelto, via: r.via, zona: r.zona };
  }
  function segna(x: number, y: number) { tocco('segna'); io = { ...io, wx: x, wy: y }; void manda('segna', { x, y }); }
  function togli() { tocco(); io = { ...io, wx: undefined, wy: undefined }; void manda('togli'); }
  function rotella(e: WheelEvent) { e.preventDefault(); const p = punto(e); zoom(e.deltaY < 0 ? 1.22 : 0.82, p.x - largo / 2, p.y - alto / 2); }
  function cambia(t: string) { tocco(); s.spente = s.spente.includes(t) ? s.spente.filter((q) => q !== t) : [...s.spente, t]; }
  async function creaZona() {
    if (!scelto) { errore = tr('Prima tocca la mappa nel punto della zona.', 'First click the map where the zone goes.'); return; }
    const r = await manda<{ ok: boolean; testo?: string }>('zonaNuova', { ...$state.snapshot(nuova), x: scelto.x, y: scelto.y });
    errore = r?.testo ?? '';
    if (r?.ok) { tocco('segna'); nuova.nome = ''; scelto = null; }
  }
  function chiudi() {
    if (!aperto || esce) return;
    tocco('chiudi');
    esce = true;
    void manda('chiudi');
    setTimeout(() => { aperto = false; esce = false; }, 260);
  }

  function apri(m: { modo: string; en: boolean; luoghi?: Record<string, Luoghi>; emergenze?: Emergenza[]; ente?: string; io: Io }) {
    en = !!m.en; modo = m.modo; if (m.luoghi) luoghi = m.luoghi;
    guarda = modo; emergenze = m.emergenze ?? []; ente = m.ente ?? ''; io = m.io;
    if (!ente && scheda === 'emergenza') scheda = 'luoghi';
    scelto = null; cerca = ''; errore = ''; esce = false; aperto = true;
    vista = { x: io.x, y: io.y, zoom: modo.startsWith('pvp') ? 2 : 0.35 }; segue = true;
    tocco('apri');
    void tick().then(() => requestAnimationFrame(() => { if (!['lobby', 'rpfull', 'rpsemi', 'gta1', 'aimlab', 'sport', 'pvp', 'pvpsquadre'].includes(modo) && qui.punti.length + qui.cerchi.length + qui.linee.length + qui.aree.length) tutto(true); }));
  }

  onMount(() => {
    const ascolta = (e: MessageEvent) => {
      const m = e.data;
      if (!m || typeof m !== 'object') return;
      if (m.a === 'apri') apri(m);
      else if (m.a === 'chiudi') { if (aperto && !esce) { esce = true; setTimeout(() => { aperto = false; esce = false; }, 200); } }
      else if (m.a === 'luoghi') luoghi = m.luoghi;
      else if (m.a === 'io') { io = m.io; if (segue && !preso) vista = { ...vista, x: io.x, y: io.y }; }
      else if (m.a === 'emergenze') emergenze = m.emergenze;
    };
    const tasto = (e: KeyboardEvent) => {
      if (!aperto) return;
      const scrive = (e.target as HTMLElement).tagName === 'INPUT';
      if (e.key === 'Escape' || (e.key.toLowerCase() === 'm' && !scrive)) { e.preventDefault(); chiudi(); }
      else if (scrive) return;
      else if (e.key === '+') zoom(1.3);
      else if (e.key === '-') zoom(0.77);
    };
    addEventListener('message', ascolta);
    addEventListener('keydown', tasto);
    void Promise.allSettled(["800 13px 'Plus Jakarta Sans Variable'", "700 13px 'Orbitron Variable'", "800 13px 'Exo 2 Variable'", "700 13px 'Rajdhani'", "700 13px 'Chakra Petch'", "800 13px 'Syne Variable'"].map((f) => document.fonts.load(f, 'ABCà09'))).then(() => (caratteri += 1));
    void manda('pronta').then(colori);
    return () => { removeEventListener('message', ascolta); removeEventListener('keydown', tasto); };
  });
</script>

{#snippet scelta(nome: string, valori: string[], ora: number, metti: (n: number) => void)}
  <div class="riga">
    <span>{nome}{#if valori.length > 3 && ora}: <b>{valori[ora - 1]}</b>{/if}</span>
    <div class={['stili', valori.length > 3 && 'numeri']}>
      {#each [tr('No', 'Off'), ...valori] as v, i (i)}
        <button class:acceso={ora === i} title={v} onclick={() => { tocco(); metti(i); }}>{i === 0 ? v : valori.length > 3 ? i : v}</button>
      {/each}
    </div>
  </div>
{/snippet}

{#if aperto}
  <div class={['velo', esce && 'esce']} style:--a={s.accento} style:--a1={s.accento + '24'} style:--a2={s.accento + '38'} style:--s={s.sfondo} style:--s2={s.sfondo + 'f0'}>
    <div class="tablet">
      <i class="tasto uno"></i><i class="tasto due"></i>
      <div class="vetro">
        <header>
          <img src="./nexo6.png" alt="" />
          <div class="titolo"><b>{tr('Mappa', 'Map')}</b><small>{qui.nome || tr('Los Santos', 'Los Santos')}</small></div>
          <div class="dove"><b>{io.via || '...'}</b><small>{io.zona ?? ''}</small></div>
          {#if mioCodice}<div class="codice"><small>{tr('Codice', 'Postal')}</small><b>{mioCodice.n}</b></div>{/if}
          <div class="fondo">
            <button class:acceso={s.base === 'nexo'} onclick={() => { tocco(); s.base = 'nexo'; }}>Nexo</button>
            <button class:acceso={s.base === 'satellite'} onclick={() => { tocco(); s.base = 'satellite'; }}>{tr('Satellite', 'Satellite')}</button>
          </div>
          <button class="chiudi" aria-label={tr('Chiudi', 'Close')} onclick={chiudi}><X size={20} /></button>
        </header>

        <nav>
          <button class:acceso={scheda === 'luoghi'} onclick={() => { tocco(); scheda = 'luoghi'; }}><MapPin size={18} />{tr('Luoghi', 'Places')}</button>
          <button class:acceso={scheda === 'livelli'} onclick={() => { tocco(); scheda = 'livelli'; }}><Layers size={18} />{tr('Livelli', 'Layers')}</button>
          {#if ente}<button class:acceso={scheda === 'emergenza'} onclick={() => { tocco(); scheda = 'emergenza'; }}><Siren size={18} />{tr('Zone', 'Zones')}</button>{/if}
          <button class:acceso={scheda === 'aspetto'} onclick={() => { tocco(); scheda = 'aspetto'; }}><Palette size={18} />{tr('Aspetto', 'Look')}</button>
        </nav>

        <aside>
          {#if scheda === 'luoghi'}
            <label class="cerca"><Search size={16} /><input bind:value={cerca} maxlength="40" placeholder={tr('Cerca un luogo o un codice', 'Search a place or postal')} /></label>
            <select value={guarda} onchange={(e) => { tocco(); guarda = e.currentTarget.value; scelto = null; void tick().then(() => tutto()); }} aria-label={tr('Modalità da guardare', 'Mode to look at')}>
              {#each modi as [id, l] (id)}<option value={id}>{l.nome}{id === modo ? tr(' (sei qui)', ' (you are here)') : ''}</option>{/each}
            </select>
            <ul>
              {#each elenco as p (p.t + p.n + p.x + p.y)}
                {@const T = TIPI[p.t]}
                <li><button class:acceso={scelto?.x === p.x && scelto?.y === p.y} onclick={() => { vai(p.x, p.y); void apriPunto(p.n, p.x, p.y); }}>
                  <i style:background={p.c ?? T?.c ?? s.accento}>{#if T}<T.i size={14} />{:else}<MapPin size={14} />{/if}</i><span>{p.n}</span><small>{metri(dist(p))}</small>
                </button></li>
              {:else}<li class="vuoto">{cerca ? tr('Nessun risultato.', 'No results.') : tr('In questa modalità non ci sono luoghi da raggiungere.', 'This mode has no places to reach.')}</li>{/each}
            </ul>
          {:else if scheda === 'livelli'}
            <div class="corpo">
              <h3>{tr('Sulla mappa', 'On the map')}</h3>
              {@render scelta(tr('Nomi delle zone', 'Zone names'), NOMI.map((n) => tr(n.it, n.en)), s.nomi, (n) => (s.nomi = n))}
              {#each STRADE as g (g.id)}{@render scelta(tr(g.it, g.en), g.stili.map((q) => tr(q.it, q.en)), s[g.id], (n) => (s[g.id] = n))}{/each}
              <button class="spunta" class:acceso={s.postali} onclick={() => { tocco(); s.postali = !s.postali; }}><i></i>{tr('Codici postali', 'Postal codes')}</button>
              {#if s.postali && vista.zoom <= 0.13}<p class="nota">{tr('Avvicina la mappa per leggerli.', 'Zoom in to read them.')}</p>{/if}
              {#if tipi.length}<h3>{tr('Punti', 'Points')}</h3>
                {#each tipi as t (t)}<button class="spunta" class:acceso={!s.spente.includes(t)} style:--a={TIPI[t]?.c} onclick={() => cambia(t)}><i></i>{tr(TIPI[t]?.it ?? t, TIPI[t]?.en ?? t)}</button>{/each}{/if}
            </div>
          {:else if scheda === 'emergenza'}
            <div class="corpo">
              <h3>{tr('Zona di emergenza', 'Emergency zone')} · {ente}</h3>
              <p class="nota">{scelto ? tr('La zona nasce nel punto scelto sulla mappa.', 'The zone goes on the selected point.') : tr('Tocca la mappa nel punto della zona.', 'Click the map where the zone goes.')}</p>
              <label class="campo">{tr('Nome', 'Name')}<input bind:value={nuova.nome} maxlength="32" placeholder={tr('Rapina in corso', 'Robbery in progress')} /></label>
              <label class="campo">{tr('Raggio', 'Radius')}: {nuova.r} m<input type="range" min="30" max="600" step="10" bind:value={nuova.r} /></label>
              <label class="campo">{tr('Durata', 'Duration')}: {nuova.minuti} min<input type="range" min="5" max="60" step="5" bind:value={nuova.minuti} /></label>
              <div class="tinte">{#each ['#ef4444', '#f97316', '#facc15', '#3b82f6', '#a855f7'] as c (c)}<button aria-label={c} class:acceso={nuova.c === c} style:background={c} onclick={() => (nuova.c = c)}></button>{/each}</div>
              <button class="pieno" onclick={creaZona}>{tr('Crea la zona', 'Create zone')}</button>
              {#if errore}<p class="nota male">{errore}</p>{/if}
              {#each emergenze as z (z.id)}
                <div class="zona"><i style:background={z.c}></i><span>{z.n}<small>{z.ente}</small></span><button aria-label={tr('Vai', 'Go')} onclick={() => vai(z.x, z.y)}><Crosshair size={16} /></button><button aria-label={tr('Togli', 'Remove')} onclick={() => { tocco(); void manda('zonaVia', { id: z.id }); }}><Trash2 size={16} /></button></div>
              {/each}
            </div>
          {:else}
            <div class="corpo">
              <h3>{tr('Tema della mappa Nexo', 'Nexo map theme')}</h3>
              <div class="temi">{#each TEMI as t (t.id)}<button class:acceso={s.tema === t.id} onclick={() => { tocco(); s.tema = t.id; s.base = 'nexo'; }}><i style:background={`linear-gradient(120deg, ${t.mare} 35%, ${t.terra} 35% 60%, ${t.strade[0]} 60% 70%, ${t.citta} 70%)`}></i>{tr(t.it, t.en)}</button>{/each}</div>
              <h3>{tr('Colori', 'Colours')}</h3>
              <label class="colore">{tr('Tablet e scelte', 'Tablet and highlights')}<input type="color" bind:value={s.accento} onchange={colori} /></label>
              <label class="colore">{tr('Sfondo', 'Background')}<input type="color" bind:value={s.sfondo} onchange={colori} /></label>
              <label class="colore">{tr('Segnaposto e percorso', 'Waypoint and route')}<input type="color" bind:value={s.percorso} onchange={colori} /></label>
              <p class="nota">{tr('Valgono anche nel menu di pausa di GTA.', "They also apply to GTA's own pause menu.")}</p>
              <button class="spunta" class:acceso={s.suoni} onclick={() => { s.suoni = !s.suoni; tocco(); }}><i></i>{tr('Suoni del tablet', 'Tablet sounds')}</button>
              <button class="vuotobtn" onclick={() => { s = { ...INIZIO }; void tick().then(colori); }}>{tr('Torna ai valori iniziali', 'Reset to defaults')}</button>
            </div>
          {/if}
        </aside>

        <!-- svelte-ignore a11y_no_static_element_interactions -->
        <div class="mappa" bind:clientWidth={largo} bind:clientHeight={alto} onwheel={rotella}>
          <canvas bind:this={tela} onpointerdown={giu} onpointermove={muove} onpointerup={su} onpointercancel={() => (preso = false)} oncontextmenu={(e) => { e.preventDefault(); const m = mondo(punto(e)); segna(m.x, m.y); }}></canvas>
          <div class="sopra">
            {#each visibili as p (p.t + p.n + p.x + p.y)}
              {#if dentro(p.x, p.y)}
                {@const T = TIPI[p.t] ?? TIPI.base}
                <button class={['spillo', scelto?.x === p.x && scelto?.y === p.y && 'scelto']} style:transform={`translate(${px(p.x)}px, ${py(p.y)}px)`} style:--c={T.c} onclick={() => void apriPunto(p.n, p.x, p.y)}><i><T.i size={14} /></i><span>{p.n}</span></button>
              {/if}
            {/each}
            {#if guarda === modo}
              {#each io.segnali ?? [] as q, i (i)}<b class="segnale" style:transform={`translate(${px(q.x)}px, ${py(q.y)}px)`}></b>{/each}
              {#each io.amici ?? [] as q, i (i)}<b class="amico" style:transform={`translate(${px(q.x)}px, ${py(q.y)}px)`}></b>{/each}
            {/if}
            {#if io.wx !== undefined && io.wy !== undefined}<div class="meta" style:transform={`translate(${px(io.wx)}px, ${py(io.wy)}px)`} style:--c={s.percorso}><i></i></div>{/if}
            {#if scelto}<div class="mira" style:transform={`translate(${px(scelto.x)}px, ${py(scelto.y)}px)`}></div>{/if}
            <div class="io" style:transform={`translate(${px(io.x)}px, ${py(io.y)}px)`}><i></i><svg viewBox="-12 -14 24 28" style:transform={`rotate(${-io.h}deg)`}><path d="M0 -12 L9 10 L0 5 L-9 10 Z" /></svg></div>
          </div>

          <div class="comandi">
            <button aria-label={tr('Avvicina', 'Zoom in')} onclick={() => zoom(1.35)}><Plus size={18} /></button>
            <button aria-label={tr('Allontana', 'Zoom out')} onclick={() => zoom(0.74)}><Minus size={18} /></button>
            <button class:acceso={segue} aria-label={tr('Su di me', 'On me')} title={tr('Su di me', 'On me')} onclick={() => { tocco(); suDiMe(); }}><LocateFixed size={18} /></button>
            <button aria-label={tr('Vedi tutto', 'See all')} title={tr('Vedi tutto', 'See all')} onclick={() => { tocco(); tutto(); }}><Maximize size={18} /></button>
          </div>
          <div class="scala" style:width={`${righello * vista.zoom}px`}>{metri(righello)}</div>

          {#if scelto}
            {@const k = codiceVicino(scelto.x, scelto.y)}
            <section class="carta">
              <button class="chiudi" aria-label={tr('Chiudi', 'Close')} onclick={() => (scelto = null)}><X size={16} /></button>
              <b>{scelto.n}</b>
              <p>{[scelto.via, scelto.zona].filter(Boolean).join(', ')}</p>
              <p>{#if k}{tr('Codice postale', 'Postal code')} <strong>{k.n}</strong> · {/if}{metri(dist(scelto))}</p>
              {#if io.wx === scelto.x && io.wy === scelto.y}<button class="pieno chiaro" onclick={togli}>{tr('Togli il segnaposto', 'Remove waypoint')}</button>
              {:else}<button class="pieno" onclick={() => segna(scelto!.x, scelto!.y)}><Navigation size={15} />{tr('Portami qui', 'Take me here')}</button>{/if}
            </section>
          {:else if io.wx !== undefined && io.wy !== undefined}
            <section class="carta piccola"><p>{tr('Destinazione a', 'Destination in')} <strong>{metri(dist({ x: io.wx, y: io.wy }))}</strong></p><button class="pieno chiaro" onclick={togli}>{tr('Togli', 'Remove')}</button></section>
          {/if}
        </div>
      </div>
      <footer>NEXO <em>6</em></footer>
    </div>
    <p class="aiuto"><kbd>{tr('Trascina', 'Drag')}</kbd>{tr('sposta', 'move')}<kbd>{tr('Rotella', 'Wheel')}</kbd>zoom<kbd>{tr('Clic destro', 'Right click')}</kbd>{tr('segnaposto', 'waypoint')}<kbd>M</kbd><kbd>ESC</kbd>{tr('chiudi', 'close')}</p>
  </div>
{/if}

<style>
  @font-face { font-family: 'Plus Jakarta Sans Variable'; font-weight: 200 800; src: url('../node_modules/@fontsource-variable/plus-jakarta-sans/files/plus-jakarta-sans-latin-wght-normal.woff2') format('woff2'); }
  @font-face { font-family: 'Orbitron Variable'; font-weight: 400 900; src: url('../node_modules/@fontsource-variable/orbitron/files/orbitron-latin-wght-normal.woff2') format('woff2'); }
  @font-face { font-family: 'Exo 2 Variable'; font-weight: 100 900; src: url('../node_modules/@fontsource-variable/exo-2/files/exo-2-latin-wght-normal.woff2') format('woff2'); }
  @font-face { font-family: 'Syne Variable'; font-weight: 400 800; src: url('../node_modules/@fontsource-variable/syne/files/syne-latin-wght-normal.woff2') format('woff2'); }
  @font-face { font-family: 'Rajdhani'; font-weight: 700; src: url('../node_modules/@fontsource/rajdhani/files/rajdhani-latin-700-normal.woff2') format('woff2'); }
  @font-face { font-family: 'Chakra Petch'; font-weight: 700; src: url('../node_modules/@fontsource/chakra-petch/files/chakra-petch-latin-700-normal.woff2') format('woff2'); }
  :global(html), :global(body) { margin: 0; height: 100%; overflow: hidden; background: transparent; user-select: none; }
  :global(*) { box-sizing: border-box; }
  button, input, select { font: inherit; color: inherit; border: 0; background: none; }
  button { cursor: pointer; }
  button:focus-visible, input:focus-visible, select:focus-visible { outline: 2px solid var(--a); outline-offset: 1px; }
  p, h3, ul { margin: 0; padding: 0; list-style: none; }

  .velo { position: fixed; inset: 0; display: grid; place-content: center; justify-items: center; gap: 0.7em; perspective: 1700px; font: 500 calc(100vh / 1080 * 16) 'Plus Jakarta Sans Variable', sans-serif; color: #f1f5f9; background: rgba(0, 0, 0, 0.38); font-variant-numeric: tabular-nums; animation: velo 0.25s; }
  .tablet { position: relative; width: min(92vw, 150vh); height: 86vh; padding: 1.15em 1.15em 2.1em; border-radius: 2.1em; background: linear-gradient(145deg, #2a3040, #0c0f16 22% 78%, #232938); box-shadow: 0 0 0 1px #3b4458, inset 0 0 0 2px #05070b, 0 40px 90px rgba(0, 0, 0, 0.65), 0 0 70px var(--a1); transform-origin: 50% 120%; animation: sale 0.48s cubic-bezier(0.2, 0.9, 0.25, 1); }
  .esce { opacity: 0; transition: opacity 0.24s; }
  .esce .tablet { transform: translateY(60vh) rotateX(38deg) scale(0.8); transition: transform 0.26s ease-in; }
  .tasto { position: absolute; right: -4px; width: 4px; border-radius: 0 3px 3px 0; background: #3b4458; }
  .uno { top: 12%; height: 7%; } .due { top: 21%; height: 11%; }
  .vetro { height: 100%; display: grid; grid-template: auto minmax(0, 1fr) / 5.4em 19em minmax(0, 1fr); border-radius: 1.1em; overflow: hidden; background: var(--s); animation: accende 0.55s; }
  footer { position: absolute; inset: auto 0 0.45em; text-align: center; font: 700 0.82em 'Orbitron Variable', sans-serif; letter-spacing: 0.35em; color: #94a3b8; }
  footer em { font-style: normal; color: #ff6b5e; }

  header { grid-column: 1 / -1; display: flex; align-items: center; gap: 1.1em; height: 4em; padding: 0 0.9em; background: rgba(255, 255, 255, 0.035); }
  header img { width: 2.6em; height: 2.6em; object-fit: contain; }
  header small { display: block; font-size: 0.75em; color: #a3b0c2; }
  .titolo { min-width: 9em; } .titolo b { font-size: 1.15em; }
  .dove { flex: 1; min-width: 0; } .dove b, .dove small { display: block; white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }
  .codice { text-align: right; } .codice b { font-size: 1.15em; color: var(--a); }
  .fondo { display: flex; padding: 0.22em; border-radius: 0.6em; background: rgba(0, 0, 0, 0.4); }
  .fondo button { padding: 0.5em 1em; border-radius: 0.45em; font-size: 0.86em; font-weight: 700; color: #a3b0c2; }
  .fondo .acceso { background: var(--a); color: #04110f; }
  .chiudi { display: grid; place-items: center; width: 2.3em; height: 2.3em; border-radius: 0.5em; color: #cbd5e1; } .chiudi:hover { background: rgba(255, 255, 255, 0.1); }

  nav { display: flex; flex-direction: column; gap: 0.3em; padding: 0.5em 0.4em; }
  nav button { display: grid; justify-items: center; gap: 0.35em; padding: 0.8em 0; border-radius: 0.6em; font-size: 0.76em; font-weight: 600; color: #a3b0c2; }
  nav button:hover { background: rgba(255, 255, 255, 0.06); }
  nav .acceso { color: #fff; background: var(--a2); }

  aside { display: flex; flex-direction: column; gap: 0.6em; min-height: 0; padding: 0.8em 0.8em 0.8em 0.4em; }
  .cerca { display: flex; align-items: center; gap: 0.5em; padding: 0 0.7em; border-radius: 0.55em; background: rgba(255, 255, 255, 0.07); }
  .cerca input { flex: 1; min-width: 0; height: 2.5em; outline: none; font-size: 0.9em; }
  input::placeholder { color: #94a3b8; }
  select { height: 2.5em; padding: 0 0.6em; border-radius: 0.55em; font-size: 0.9em; background: #1a2130; color: #f1f5f9; }
  ul, .corpo { flex: 1; min-height: 0; overflow-y: auto; scrollbar-width: thin; scrollbar-color: rgba(255, 255, 255, 0.22) transparent; }
  li button { display: flex; align-items: center; gap: 0.65em; width: 100%; padding: 0.5em; border-radius: 0.5em; text-align: left; font-size: 0.88em; }
  li button:hover { background: rgba(255, 255, 255, 0.07); } li .acceso { background: var(--a2); }
  li i { flex: none; display: grid; place-items: center; width: 1.9em; height: 1.9em; border-radius: 0.5em; color: #0b1220; }
  li span { flex: 1; min-width: 0; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; } li small { color: #a3b0c2; }
  .vuoto, .nota { font-size: 0.82em; line-height: 1.45; color: #a3b0c2; } .vuoto { padding: 1em 0.5em; } .male { color: #fda4af; }
  .corpo { display: flex; flex-direction: column; gap: 0.6em; padding-right: 0.3em; }
  h3 { margin-top: 0.4em; font-size: 0.95em; font-weight: 700; }
  .riga span { display: block; margin-bottom: 0.35em; font-size: 0.84em; color: #cbd5e1; }
  .stili { display: flex; flex-wrap: wrap; gap: 0.3em; }
  .numeri { display: grid; grid-template-columns: repeat(5, 1fr); }
  .stili button { flex: 1 0 auto; min-width: 2.1em; padding: 0.42em 0.55em; border-radius: 0.42em; font-size: 0.82em; font-weight: 600; background: rgba(255, 255, 255, 0.07); }
  .stili button:hover { background: rgba(255, 255, 255, 0.14); } .stili .acceso { background: var(--a); color: #04110f; }
  .spunta { display: flex; align-items: center; gap: 0.6em; padding: 0.3em 0; font-size: 0.88em; color: #a3b0c2; text-align: left; }
  .spunta i { width: 2em; height: 1.1em; padding: 0.15em; border-radius: 1em; background: rgba(255, 255, 255, 0.16); } .spunta i::after { content: ''; display: block; width: 0.8em; height: 0.8em; border-radius: 50%; background: #cbd5e1; transition: transform 0.15s; }
  .spunta.acceso { color: #fff; } .spunta.acceso i { background: var(--a); } .spunta.acceso i::after { transform: translateX(0.9em); background: #04110f; }
  .campo { display: grid; gap: 0.35em; font-size: 0.86em; color: #cbd5e1; } .campo input:not([type='range']) { height: 2.4em; padding: 0 0.7em; border-radius: 0.5em; background: rgba(255, 255, 255, 0.08); color: #fff; }
  input[type='range'] { accent-color: var(--a); }
  .tinte { display: flex; gap: 0.5em; } .tinte button { width: 2em; height: 2em; border-radius: 0.5em; opacity: 0.55; } .tinte .acceso { opacity: 1; box-shadow: 0 0 0 2px #fff; }
  .pieno { display: flex; align-items: center; justify-content: center; gap: 0.5em; padding: 0.7em 1em; border-radius: 0.55em; font-size: 0.9em; font-weight: 700; background: var(--a); color: #04110f; } .pieno:hover { filter: brightness(1.12); }
  .chiaro { background: rgba(255, 255, 255, 0.14); color: #fff; }
  .vuotobtn { padding: 0.6em; border-radius: 0.5em; font-size: 0.86em; background: rgba(255, 255, 255, 0.08); }
  .zona { display: flex; align-items: center; gap: 0.6em; font-size: 0.88em; } .zona i { width: 0.8em; height: 0.8em; border-radius: 50%; } .zona span { flex: 1; min-width: 0; } .zona small { display: block; color: #a3b0c2; } .zona button { padding: 0.45em; border-radius: 0.4em; background: rgba(255, 255, 255, 0.08); }
  .temi { display: grid; grid-template-columns: repeat(3, 1fr); gap: 0.5em; } .temi button { padding: 0.35em; border-radius: 0.55em; font-size: 0.8em; background: rgba(255, 255, 255, 0.06); } .temi i { display: block; height: 3em; margin-bottom: 0.35em; border-radius: 0.35em; } .temi .acceso { box-shadow: 0 0 0 2px var(--a); }
  .colore { display: flex; align-items: center; justify-content: space-between; font-size: 0.88em; } .colore input { width: 3em; height: 1.9em; padding: 0; border-radius: 0.4em; cursor: pointer; }

  .mappa { position: relative; overflow: hidden; border-top-left-radius: 0.8em; }
  canvas { display: block; width: 100%; height: 100%; cursor: grab; touch-action: none; } canvas:active { cursor: grabbing; }
  .sopra { position: absolute; inset: 0; pointer-events: none; } .sopra > * { position: absolute; left: 0; top: 0; }
  .spillo { width: 0; height: 0; padding: 0; pointer-events: auto; }
  .spillo i { position: absolute; left: -0.85em; top: -0.85em; display: grid; place-items: center; width: 1.7em; height: 1.7em; border-radius: 0.55em; background: var(--c); color: #0b1220; box-shadow: 0 0 0 2px #0b1220, 0 4px 10px rgba(0, 0, 0, 0.5); transition: transform 0.12s; }
  .spillo:hover, .scelto { z-index: 3; } .spillo:hover i, .scelto i { transform: scale(1.3); }
  .spillo span { position: absolute; bottom: 1.5em; left: 0; transform: translateX(-50%); padding: 0.3em 0.6em; border-radius: 0.4em; white-space: nowrap; font-size: 0.8em; font-weight: 700; background: #0b1220; opacity: 0; } .spillo:hover span, .scelto span { opacity: 1; }
  .segnale, .amico { width: 0.7em; height: 0.7em; margin: -0.35em; border-radius: 50%; background: #fbbf24; box-shadow: 0 0 0 2px #0b1220; } .amico { background: #4dff9a; }
  .meta i { position: absolute; left: -0.75em; top: -1.9em; width: 1.5em; height: 1.5em; border-radius: 50% 50% 50% 0; transform: rotate(-45deg); background: var(--c); border: 2px solid #0b1220; } .meta i::after { content: ''; position: absolute; inset: 32%; border-radius: 50%; background: #fff; }
  .mira { width: 1.8em; height: 1.8em; margin: -0.9em; border: 2px solid #fff; border-radius: 50%; box-shadow: 0 0 0 1px #0b1220; }
  .io { z-index: 4; } .io svg { position: absolute; left: -0.8em; top: -0.95em; width: 1.6em; height: 1.9em; fill: #fff; stroke: #0b1220; stroke-width: 2; } .io i { position: absolute; left: -1.7em; top: -1.7em; width: 3.4em; height: 3.4em; border-radius: 50%; background: var(--a); opacity: 0; animation: onda 2s infinite; }
  .comandi { position: absolute; right: 0.9em; top: 0.9em; display: grid; gap: 0.35em; } .comandi button { display: grid; place-items: center; width: 2.5em; height: 2.5em; border-radius: 0.55em; background: var(--s2); } .comandi button:hover { background: #26304a; } .comandi .acceso { color: var(--a); }
  .scala { position: absolute; left: 1em; bottom: 0.9em; border-bottom: 3px solid #fff; font-size: 0.78em; font-weight: 700; text-shadow: 0 0 4px #000, 0 0 2px #000; }
  .carta { position: absolute; right: 0.9em; bottom: 0.9em; width: 18em; padding: 0.95em; border-radius: 0.8em; background: var(--s2); box-shadow: 0 12px 30px rgba(0, 0, 0, 0.5); animation: carta 0.18s ease-out; }
  .carta > b { display: block; padding-right: 2em; } .carta p { margin-top: 0.3em; font-size: 0.86em; color: #cbd5e1; } .carta strong { color: var(--a); } .carta .pieno { width: 100%; margin-top: 0.8em; } .carta .chiudi { position: absolute; right: 0.4em; top: 0.4em; }
  .piccola { display: flex; align-items: center; justify-content: space-between; } .piccola p { margin: 0; } .piccola .pieno { width: auto; margin: 0; }
  .aiuto { display: flex; align-items: center; gap: 0.6em; font-size: 0.82em; color: #e2e8f0; text-shadow: 0 1px 3px #000; } kbd { margin-left: 0.8em; padding: 0.2em 0.55em; border-radius: 0.35em; font: inherit; font-weight: 700; background: rgba(8, 12, 22, 0.85); }

  @keyframes velo { from { opacity: 0; } }
  @keyframes sale { from { transform: translateY(75vh) rotateX(46deg) scale(0.72); } }
  @keyframes accende { 0%, 45% { filter: brightness(0); } 70% { filter: brightness(1.7); } }
  @keyframes onda { from { transform: scale(0.3); opacity: 0.55; } to { transform: scale(1.25); opacity: 0; } }
  @keyframes carta { from { transform: translateY(0.8em); opacity: 0; } }
  @media (prefers-reduced-motion: reduce) { .tablet, .vetro, .io i { animation: none; } }
</style>
