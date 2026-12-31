import { useUi } from '../store/ui';
import { useTorch } from '../store/phone';
import { fetchNui, onNuiMessage, setRelay, toMod } from './nui';
import { phonePose } from './phonePose';

/**
 * Le due pagine del telefono quando lo schermo e' disegnato sul modello 3D da un modulo a parte:
 *   principale   quella di sempre: riceve i messaggi del gioco, il mouse e la tastiera
 *   #telefono    la stessa interfaccia fuori schermo: il gioco la disegna sul modello
 * Si parlano passando dal modulo, con toMod('telefono', ...) da una parte e i messaggi del gioco dall'altra: BroadcastChannel e localStorage
 * possono essere separati fra le due (dipende dal Chromium di FiveM). Senza modulo non succede niente.
 */
const COPY = ['stats', 'gps', 'padDevice', 'torch']; // servono a tutte e due
const MOVE = ['pad', 'padStick']; // solo alla pagina che si vede
const PREFIX = 'nexo-';
const MARK = PREFIX + 'ponte';
const TEXT_MAX = 4000; // il client C# scarta i testi oltre 4096

const say = (what: string, data: unknown) => {
  const text = JSON.stringify(data);
  if (text.length <= TEXT_MAX) void toMod('telefono', what, text);
};

let writing = false;
/** Una preferenza cambiata nell'altra pagina. */
function store({ k, v }: { k: string; v: string }): void {
  if (typeof k !== 'string' || !k.startsWith(PREFIX) || typeof v !== 'string') return;
  try {
    if (localStorage.getItem(k) === v) return;
    writing = true;
    localStorage.setItem(k, v);
  } catch { /* solo per questa sessione */ } finally { writing = false; }
  window.dispatchEvent(new StorageEvent('storage', { key: k, newValue: v }));
  window.dispatchEvent(new Event('nexo-prefs'));
}

// ------------------------------------------------------------------ pagina principale
let startApp: string | null = null;
/** App con cui partire, chiesta dalla pagina sul modello (vedi photosElsewhere). Vale una volta. */
export const takeStartApp = (): string | null => { const a = startApp; startApp = null; return a; };

export function servePhoneScreen(): void {
  let linked = false;
  setRelay((msg) => {
    if (!linked || phonePose() !== 'model') return false;
    const move = MOVE.includes(msg.action);
    if (move || COPY.includes(msg.action)) say('msg', msg);
    return move;
  });
  onNuiMessage<{ on: boolean }>('phoneLink', (m) => {
    linked = m.on;
    if (!linked) return;
    say('msg', { action: 'stats', ...useUi.getState().stats });
    say('msg', { action: 'torch', on: useTorch.getState().on });
    const mark = String(Date.now());
    try {
      localStorage.setItem(MARK, mark);
      for (let i = 0; i < localStorage.length; i++) {
        const k = localStorage.key(i)!;
        if (k.startsWith(PREFIX) && k !== MARK) say('msg', { action: 'phoneStore', k, v: localStorage.getItem(k) });
      }
    } catch { /* memoria del browser spenta */ }
    say('msg', { action: 'phoneMark', mark });
  });
  onNuiMessage<{ k: string; v: string }>('phoneStore', store);
  onNuiMessage<{ app: string }>('phoneApp', (m) => { startApp = m.app; });
}

// ------------------------------------------------------------------ pagina #telefono
let samePlace = true;
/** Le foto stanno nell'archivio della pagina principale: se da qui non si vedono, la galleria la apre lei. */
export function photosElsewhere(): boolean {
  if (!samePlace) void toMod('telefono', 'pannello', 'gallery');
  return !samePlace;
}

type Field = HTMLInputElement | HTMLTextAreaElement;
const TEXT = ['text', 'number', 'search', 'tel', 'password', 'email', 'url'];
const isField = (e: Element | null): e is Field => e instanceof HTMLTextAreaElement || (e instanceof HTMLInputElement && TEXT.includes(e.type));

export function joinPhoneScreen(): void {
  document.documentElement.classList.add('is-telefono');

  // Si presenta finche' il modulo risponde: cosi' si sa che si parlano in tutte e due le direzioni.
  let known = false;
  onNuiMessage('phoneHello', () => { known = true; });
  void (async () => {
    for (let i = 0; i < 60 && !known; i++) {
      await fetchNui('mod', { mod: 'telefono', do: 'schermo', text: String(innerWidth) }, 1500).catch(() => undefined);
      await new Promise((r) => setTimeout(r, 400));
    }
  })();

  // Preferenze e avvisi vanno alla pagina principale.
  onNuiMessage<{ k: string; v: string }>('phoneStore', store);
  onNuiMessage<{ mark: string }>('phoneMark', (m) => {
    try { samePlace = localStorage.getItem(MARK) === m.mark; } catch { samePlace = false; }
  });
  const setItem = Storage.prototype.setItem;
  Storage.prototype.setItem = function (k: string, v: string) {
    setItem.call(this, k, v);
    if (this === localStorage && !writing && k.startsWith(PREFIX)) say('salva', { k, v: String(v) });
  };
  useUi.subscribe((s, p) => {
    for (const n of s.notices) if (!p.notices.some((o) => o.key === n.key)) say('avviso', { kind: n.kind, text: n.text });
  });

  // La tastiera la riceve la pagina principale: le si dice quale casella e' attiva, e da li' torna il testo.
  let field: Field | null = null;
  let sent = '';
  const tell = () => {
    const now = isField(document.activeElement) && !document.activeElement.readOnly && document.activeElement.isConnected ? document.activeElement : null;
    const data = now ? { v: now.value.slice(0, 2000), max: now.maxLength, area: now instanceof HTMLTextAreaElement } : null;
    const text = JSON.stringify(data);
    if (now === field && text === sent) return;
    field?.classList.remove('is-writing');
    now?.classList.add('is-writing');
    [field, sent] = [now, text];
    say('campo', data);
  };
  setInterval(() => { if (useUi.getState().menu === 'phone' || field) tell(); }, 120);
  onNuiMessage<{ v: string }>('phoneText', ({ v }) => {
    if (!field?.isConnected) return;
    const proto = field instanceof HTMLTextAreaElement ? HTMLTextAreaElement.prototype : HTMLInputElement.prototype;
    Object.getOwnPropertyDescriptor(proto, 'value')!.set!.call(field, v);
    field.dispatchEvent(new Event('input', { bubbles: true }));
    field.scrollLeft = field.scrollWidth;
    sent = JSON.stringify({ v, max: field.maxLength, area: field instanceof HTMLTextAreaElement }); // se la casella ha corretto il testo, "tell" lo rimanda
  });
  onNuiMessage('phoneEnter', () => {
    if (!field?.isConnected) return;
    const go = field.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter', code: 'Enter', bubbles: true, cancelable: true }));
    if (go && field instanceof HTMLInputElement) field.form?.requestSubmit();
  });
}
