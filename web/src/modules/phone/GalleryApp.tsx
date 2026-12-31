import { ChevronLeft, ChevronRight, Trash2 } from 'lucide-react';
import { useEffect, useMemo, useState } from 'react';
import { locale, tr } from '../../lib/i18n';
import { deletePhoto, listPhotos, onPhotos, type Photo } from '../../lib/photos';

/** Foto scattate col telefono: stanno solo sul PC di chi le ha fatte. */
export function GalleryApp() {
  const [photos, setPhotos] = useState<Photo[] | null>(null);
  const [failed, setFailed] = useState(false);
  const [open, setOpen] = useState<number | null>(null);
  const [sure, setSure] = useState(false);
  useEffect(() => {
    const load = () => listPhotos().then(setPhotos, () => setFailed(true));
    void load();
    return onPhotos(load);
  }, []);
  const urls = useMemo(() => new Map((photos ?? []).map((p) => [p.id, URL.createObjectURL(p.blob)])), [photos]);
  useEffect(() => () => urls.forEach((u) => URL.revokeObjectURL(u)), [urls]);

  if (failed) return <p className="rounded-2xl bg-white/10 p-6 text-center text-sm">{tr('Non riesco a leggere le foto.')}</p>;
  if (!photos) return null;
  if (photos.length === 0) return <p className="rounded-2xl bg-white/10 p-6 text-center text-sm text-white/80">{tr('Nessuna foto. Scattane una con la Fotocamera.')}</p>;

  const index = photos.findIndex((p) => p.id === open);
  const photo = photos[index];
  if (!photo)
    return (
      <div className="grid grid-cols-3 gap-1.5">
        {photos.map((p) => (
          <button key={p.id} onClick={() => { setOpen(p.id); setSure(false); }} aria-label={tr('Foto del {0}', new Date(p.at).toLocaleString(locale()))} className="aspect-[3/4] overflow-hidden rounded-lg bg-white/10">
            <img src={urls.get(p.id)} alt="" className="h-full w-full object-cover" />
          </button>
        ))}
      </div>
    );
  const go = (to: number) => { setOpen(photos[to].id); setSure(false); };
  const remove = () => {
    if (!sure) return setSure(true);
    const next = photos[index + 1] ?? photos[index - 1];
    deletePhoto(photo.id).then(() => {
      setPhotos(photos.filter((p) => p.id !== photo.id));
      setOpen(next?.id ?? null);
      setSure(false);
    }, () => setFailed(true));
  };
  const button = 'grid h-10 place-items-center rounded-xl bg-white/10 px-3 text-[13px] font-semibold disabled:opacity-30';
  return (
    <div>
      <button onClick={() => setOpen(null)} className="block w-full"><img src={urls.get(photo.id)} alt={tr("Foto aperta: premi per tornare all'elenco")} className="w-full rounded-2xl" /></button>
      <p className="my-2 text-center text-[12px] text-white/80">{new Date(photo.at).toLocaleString(locale(), { dateStyle: 'medium', timeStyle: 'short' })}</p>
      <div className="grid grid-cols-[auto_1fr_auto] gap-2">
        <button aria-label={tr('Foto più recente')} disabled={index === 0} onClick={() => go(index - 1)} className={button}><ChevronLeft size={18} /></button>
        <button onClick={remove} className={`${button} ${sure ? '!bg-red-600' : ''}`}>
          <span className="flex items-center gap-2"><Trash2 size={16} /> {sure ? tr('Premi ancora per cancellare') : tr('Cancella')}</span>
        </button>
        <button aria-label={tr('Foto meno recente')} disabled={index === photos.length - 1} onClick={() => go(index + 1)} className={button}><ChevronRight size={18} /></button>
      </div>
    </div>
  );
}
