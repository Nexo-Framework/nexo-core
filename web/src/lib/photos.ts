/**
 * Foto del telefono: restano nell'archivio della pagina (IndexedDB) sul PC del giocatore. Non vanno al server ne' a servizi esterni.
 */
export interface Photo {
  id: number;
  at: number;
  blob: Blob;
}
export const PHOTOS_MAX = 100;
const STORE = 'foto';
const channel = new BroadcastChannel('nexo-foto');

let opened: Promise<IDBDatabase> | null = null;
function database(): Promise<IDBDatabase> {
  opened ??= new Promise((resolve, reject) => {
    const ask = indexedDB.open('nexo-telefono', 1);
    ask.onupgradeneeded = () => ask.result.createObjectStore(STORE, { keyPath: 'id', autoIncrement: true });
    ask.onsuccess = () => resolve(ask.result);
    ask.onerror = () => {
      opened = null;
      reject(ask.error);
    };
  });
  return opened;
}

async function run<T>(mode: IDBTransactionMode, work: (store: IDBObjectStore) => IDBRequest<T>): Promise<T> {
  const tx = (await database()).transaction(STORE, mode);
  const request = work(tx.objectStore(STORE));
  // Si aspetta la fine della transazione: solo allora la foto e' scritta davvero.
  return new Promise((resolve, reject) => {
    tx.oncomplete = () => resolve(request.result);
    tx.onerror = tx.onabort = () => reject(tx.error ?? request.error);
  });
}

export const countPhotos = (): Promise<number> => run('readonly', (s) => s.count());
export const listPhotos = async (): Promise<Photo[]> => ((await run('readonly', (s) => s.getAll())) as Photo[]).reverse();

export async function savePhoto(blob: Blob): Promise<void> {
  void navigator.storage?.persist?.().catch(() => undefined); // chiede al browser di non liberare lo spazio da solo
  await run('readwrite', (s) => s.add({ at: Date.now(), blob }));
  channel.postMessage('nuova');
}

export async function deletePhoto(id: number): Promise<void> {
  await run('readwrite', (s) => s.delete(id));
  channel.postMessage('tolta');
}

/** Avvisa quando un'altra pagina dello stesso indirizzo ha cambiato le foto. */
export function onPhotos(changed: () => void): () => void {
  channel.addEventListener('message', changed);
  return () => channel.removeEventListener('message', changed);
}
