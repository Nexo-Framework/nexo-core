import { Camera, RefreshCw } from 'lucide-react';
import { useEffect, useRef, useState } from 'react';
import { openGameView, type GameView } from '../../lib/gameView';
import { fetchNui } from '../../lib/nui';
import { takePad } from '../../lib/pad';
import { countPhotos, PHOTOS_MAX, savePhoto } from '../../lib/photos';
import { uiSound } from '../../lib/uiSounds';
import { usePad } from '../../store/pad';
import { usePhoto, useTorch } from '../../store/phone';
import { locale, tr } from '../../lib/i18n';

const RATIO = 3 / 4;
const MAX_HEIGHT = 1440;
const post = (name: string, data: object = {}) => fetchNui(name, data, 1500).catch(() => undefined);
const wait = (ms: number) => new Promise((r) => setTimeout(r, ms));

/** Mirino a tutto schermo: la parte chiara e' la foto (3:4). La telecamera la muove il gioco (NuiClient.Phone.cs). */
export default function PhotoCamera() {
  const { selfie, zoom, shots } = usePhoto();
  const pad = usePad((s) => s.active);
  const root = useRef<HTMLDivElement>(null);
  const view = useRef<GameView | null>(null);
  const [state, setState] = useState<'start' | 'ready' | 'no'>('start');
  const [note, setNote] = useState('');
  const [flash, setFlash] = useState(0);
  const [last, setLast] = useState('');
  const busy = useRef(false);

  useEffect(() => {
    let left = false;
    openGameView().then(
      (v) => {
        if (left) return v?.close();
        view.current = v;
        setState(v ? 'ready' : 'no');
        void post('photoResult', { text: v ? `cattura pronta, metodo ${v.way}, ${v.canvas.width}x${v.canvas.height}` : 'cattura non disponibile su questo client' });
      },
      (e: unknown) => {
        setState('no');
        void post('photoResult', { text: `cattura non riuscita: ${e instanceof Error ? e.message : e}` });
      },
    );
    return () => {
      left = true;
      view.current?.close();
      view.current = null;
    };
  }, []);
  useEffect(() => () => URL.revokeObjectURL(last), [last]);

  const shoot = async () => {
    const v = view.current;
    if (!v || busy.current) return;
    busy.current = true;
    try {
      if ((await countPhotos()) >= PHOTOS_MAX) {
        setNote(tr('Galleria piena: ci sono già {0} foto. Cancellane qualcuna.', PHOTOS_MAX));
        return;
      }
      // Il mirino sparisce prima dello scatto: se il gioco cattura anche le pagine, non finisce nella foto.
      if (root.current) root.current.style.visibility = 'hidden';
      await wait(90);
      v.draw();
      const h = Math.min(v.canvas.height, MAX_HEIGHT);
      const w = Math.round(h * RATIO);
      const cut = v.canvas.height * RATIO;
      const photo = document.createElement('canvas');
      photo.width = w;
      photo.height = h;
      photo.getContext('2d')!.drawImage(v.canvas, (v.canvas.width - cut) / 2, 0, cut, v.canvas.height, 0, 0, w, h);
      if (root.current) root.current.style.visibility = '';
      setFlash((n) => n + 1);
      uiSound.shutter();
      const blob = await new Promise<Blob | null>((r) => photo.toBlob(r, 'image/jpeg', 0.92));
      if (!blob) throw new Error('immagine vuota');
      await savePhoto(blob);
      setLast(URL.createObjectURL(blob));
      setNote(tr('Foto salvata nella Galleria'));
    } catch (e) {
      setNote(tr('Foto non salvata. Riprova.'));
      void post('photoResult', { text: `foto non salvata: ${e instanceof Error ? e.message : e}` });
    } finally {
      if (root.current) root.current.style.visibility = '';
      busy.current = false;
    }
  };
  const fire = useRef(shoot);
  fire.current = shoot;

  // Clic del mouse: lo legge il gioco e arriva come numero che cresce.
  const seen = useRef(shots);
  useEffect(() => {
    if (shots === seen.current) return;
    seen.current = shots;
    void fire.current();
  }, [shots]);

  useEffect(() => {
    const act = (key: string): boolean => {
      if (key === ' ' || key === 'Enter' || key === 'a') void fire.current();
      else if (key === 'f' || key === 'F' || key === 'y') void post('photoFlip');
      else if (key === 'l' || key === 'L' || key === 'x') void post('torch', { on: !useTorch.getState().on });
      else if (key === 'ArrowUp' || key === 'rt' || key === 'up') void post('photoZoom', { closer: true });
      else if (key === 'ArrowDown' || key === 'lt' || key === 'down') void post('photoZoom', { closer: false });
      else return false;
      return true;
    };
    const down = (e: KeyboardEvent) => {
      if (e.key === 'Escape') {
        e.stopImmediatePropagation(); // ESC torna al telefono, non lo chiude
        if (!e.repeat) void post('photoMode', { on: false });
      } else if (e.key.length !== 1 || ' fFlL'.includes(e.key)) {
        if ((!e.repeat || e.key.startsWith('Arrow')) && act(e.key)) e.preventDefault();
      }
    };
    window.addEventListener('keydown', down, true);
    const release = takePad({ press: (key) => key !== 'b' && key !== 'start' && (act(key), true), stick: () => undefined });
    return () => {
      window.removeEventListener('keydown', down, true);
      release();
    };
  }, []);

  useEffect(() => {
    if (!note) return;
    const timer = window.setTimeout(() => setNote(''), 2600);
    return () => window.clearTimeout(timer);
  }, [note, flash]);

  const other = selfie ? tr('Fotocamera dietro') : 'Selfie';
  const keys: [string, string][] = pad ? [['A', tr('Scatta')], ['Y', other], ['X', tr('Torcia')], ['RT LT', 'Zoom'], ['B', tr('Indietro')]]
    : [[tr('CLIC'), tr('Scatta')], [tr('DESTRO'), other], ['L', tr('Torcia')], [tr('ROTELLA'), 'Zoom'], ['ESC', tr('Indietro')]];
  return (
    <div ref={root} className="pointer-events-none fixed inset-0 z-50 font-sans text-white">
      <button data-pad-back tabIndex={-1} aria-label={tr('Indietro')} onClick={() => void post('photoMode', { on: false })} className="absolute h-px w-px opacity-0" />
      <div className="absolute left-1/2 top-0 h-full -translate-x-1/2 border-x border-white/70 shadow-[0_0_0_100vmax_rgba(2,6,12,0.72)]" style={{ aspectRatio: '3 / 4' }}>
        {[1, 2].map((i) => <span key={'v' + i} className="absolute inset-y-0 w-px bg-white/25" style={{ left: `${i * 33.33}%` }} />)}
        {[1, 2].map((i) => <span key={'h' + i} className="absolute inset-x-0 h-px bg-white/25" style={{ top: `${i * 33.33}%` }} />)}
        <span className="absolute left-1/2 top-5 flex -translate-x-1/2 items-center gap-2 rounded-full bg-slate-950/80 px-3 py-1.5 text-sm font-semibold">
          {selfie ? <RefreshCw size={15} /> : <Camera size={15} />} {selfie ? 'Selfie' : tr('Fotocamera')} · {(zoom / 10).toLocaleString(locale(), { minimumFractionDigits: 1, maximumFractionDigits: 1 })}x
        </span>
        {(note || state === 'no') && (
          <p role="status" className="absolute bottom-24 left-1/2 w-max max-w-[88%] -translate-x-1/2 rounded-xl bg-slate-950/90 px-4 py-2 text-center text-base">
            {note || tr("Qui le foto non funzionano: il gioco non passa l'immagine. Dillo allo staff.")}
          </p>
        )}
        {flash > 0 && <span key={flash} className="photo-flash absolute inset-0 bg-white" />}
      </div>
      {last && <img src={last} alt={tr('Ultima foto')} className="absolute bottom-7 left-7 h-40 rounded-xl border-2 border-white" />}
      <div className="absolute bottom-7 right-7 grid gap-2 rounded-2xl bg-slate-950/85 p-4 text-sm">
        {keys.map(([k, label]) => <span key={k} className="flex items-center gap-3"><kbd className="min-w-10 rounded-md border border-white/25 bg-white/10 px-2 py-0.5 text-center font-mono text-xs font-bold">{k}</kbd> {label}</span>)}
      </div>
    </div>
  );
}
