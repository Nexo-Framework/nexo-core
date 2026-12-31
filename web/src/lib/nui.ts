import { tr } from './i18n';
/**
 * Ponte NUI lato web.
 * - fetchNui: POST https://<risorsa>/<callback> (compatibile con nui_callback_strict_mode, acceso nel manifest).
 * - onNuiMessage: UN SOLO listener "message" globale, smistato per `action`.
 */

declare global {
  interface Window {
    GetParentResourceName?: () => string;
  }
}

/** Pagina "#telefono": la stessa interfaccia, ma disegnata dal gioco sullo schermo di un modello 3D (lib/phoneLink.ts). */
export const isPhoneScreen = location.hash === '#telefono';

/** true quando la pagina gira in un browser normale (npm run dev), non dentro FiveM. */
export const isEnvBrowser = (): boolean => !isPhoneScreen && typeof window.GetParentResourceName !== 'function';

/** Nome della risorsa. */
export const resourceName = (): string =>
  window.GetParentResourceName?.() ?? 'ench_nui'; // fuori dal gioco e nella pagina #telefono la funzione non c'e'

export class NuiError extends Error {
  constructor(message: string, readonly status?: number) {
    super(message);
    this.name = 'NuiError';
  }
}

/** Risposte finte per lo sviluppo nel browser. */
const devMocks = new Map<string, (data: unknown) => unknown>();
export function mockNuiCallback<T>(name: string, fn: (data: unknown) => T): void {
  devMocks.set(name, fn);
}

/**
 * Chiama una NUI callback registrata dal client C#.
 * In strict mode una chiamata rifiutata NON lancia: risolve con 403 e corpo vuoto, quindi controlliamo response.ok.
 */
export async function fetchNui<TResponse = unknown>(
  callback: string,
  data: unknown = {},
  timeoutMs = 5000,
): Promise<TResponse> {
  if (isEnvBrowser()) {
    const mock = devMocks.get(callback);
    await new Promise((r) => setTimeout(r, 120));
    return (mock ? mock(data) : { ok: true }) as TResponse;
  }

  const controller = new AbortController();
  const timer = setTimeout(() => controller.abort(), timeoutMs);
  try {
    const response = await fetch(`https://${resourceName()}/${callback}`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json; charset=UTF-8' },
      body: JSON.stringify(data),
      signal: controller.signal,
    });
    if (!response.ok) {
      throw new NuiError(
        response.status === 403
          ? tr('Callback "{0}" bloccata (strict mode / risorsa diversa)', callback)
          : tr('Callback "{0}" fallita (HTTP {1})', callback, response.status),
        response.status,
      );
    }
    const text = await response.text();
    return (text ? JSON.parse(text) : {}) as TResponse;
  } catch (err) {
    if (err instanceof DOMException && err.name === 'AbortError') {
      throw new NuiError(tr('Callback "{0}" scaduta dopo {1} ms', callback, timeoutMs));
    }
    throw err;
  } finally {
    clearTimeout(timer);
  }
}

/** Richiesta al SERVER passando dal client C#. Argomenti semplici: una stringa e un numero intero. */
export async function fetchRpc<TResponse = unknown>(name: string, s = '', n = 0): Promise<TResponse> {
  if (isEnvBrowser()) {
    const mock = devMocks.get(`rpc:${name}`);
    await new Promise((r) => setTimeout(r, 120));
    return (mock ? mock({ s, n }) : {}) as TResponse;
  }
  const res = await fetchNui<{ ok: boolean; json?: string; error?: string }>('rpc', { name, s, n }, 6000);
  if (!res.ok) throw new NuiError(res.error ?? tr('Errore'));
  return (res.json ? JSON.parse(res.json) : {}) as TResponse;
}

/** Messaggio alla risorsa di una modalità: arriva al suo client come evento "ench_nui:client:mod:<nome>". */
export const toMod = (mod: string, action: string, text = ''): Promise<unknown> => fetchNui('mod', { mod, do: action, text }).catch(() => undefined);

// ---------------------------------------------------------------------------
// Messaggi C# -> NUI (SendNuiMessage). Formato: { action: string, ...payload }
// ---------------------------------------------------------------------------
type Handler = (payload: any) => void;
const handlers = new Map<string, Set<Handler>>();
let listening = false;

/** Chi passa i messaggi a un'altra pagina. true = qui non servono. */
let relay: (msg: { action: string }) => boolean = () => false;
export const setRelay = (fn: typeof relay): void => { relay = fn; };

function dispatch(event: MessageEvent): void {
  const msg = event.data;
  if (!msg || typeof msg !== 'object' || typeof msg.action !== 'string') return;
  if (relay(msg)) return;
  const set = handlers.get(msg.action);
  if (!set) return;
  for (const h of set) h(msg);
}

export function onNuiMessage<T>(action: string, handler: (payload: T) => void): () => void {
  if (!listening) {
    window.addEventListener('message', dispatch);
    listening = true;
  }
  let set = handlers.get(action);
  if (!set) handlers.set(action, (set = new Set()));
  set.add(handler as Handler);
  return () => {
    set!.delete(handler as Handler);
  };
}

/** Solo per sviluppo: simula un messaggio inviato dal client C#. */
export function debugMessage(message: { action: string; [k: string]: unknown }, delayMs = 0): void {
  if (!isEnvBrowser()) return;
  setTimeout(() => window.dispatchEvent(new MessageEvent('message', { data: message })), delayMs);
}
