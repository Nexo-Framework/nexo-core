import { Car } from 'lucide-react';
import { useState } from 'react';
import { tr } from '../../lib/i18n';
import { fetchRpc } from '../../lib/nui';
import { closeMenu, notify } from '../../store/ui';

/** Gli stessi modelli di src/Logic/GangWarRules.cs. */
const CARS: { id: string; name: string; about: string }[] = [
  { id: 'baller', name: 'Baller', about: tr('SUV, 4 posti') },
  { id: 'granger', name: 'Granger', about: tr('SUV grande, 8 posti') },
  { id: 'kuruma', name: 'Kuruma', about: tr('Berlina veloce, 4 posti') },
  { id: 'sultan', name: 'Sultan', about: tr('Berlina da rally, 4 posti') },
  { id: 'buffalo', name: 'Buffalo', about: tr('Muscle car, 4 posti') },
  { id: 'bison', name: 'Bison', about: tr('Pickup, si spara dal cassone') },
  { id: 'sandking', name: 'Sandking', about: tr('Fuoristrada alto') },
  { id: 'speedo', name: 'Speedo', about: tr('Furgone') },
];

/** Gang War: l'auto arriva sulla strada più vicina, già accesa e con te alla guida. */
export function RaidCarApp() {
  const [busy, setBusy] = useState('');
  const call = async (id: string) => {
    setBusy(id);
    try {
      await fetchRpc('gangwar:car', id);
      closeMenu();
    } catch (e) {
      notify('error', (e as Error).message);
      setBusy('');
    }
  };
  return (
    <div className="flex flex-col gap-2">
      <p className="mb-1 text-xs leading-relaxed text-white/70">{tr('Compare sulla strada più vicina, con te alla guida. La precedente sparisce. Una ogni 30 secondi.')}</p>
      {CARS.map((c) => (
        <button key={c.id} disabled={busy !== ''} onClick={() => void call(c.id)} className="flex items-center gap-3 rounded-xl bg-white/10 px-3.5 py-2.5 text-left enabled:hover:bg-white/20 disabled:opacity-50">
          <Car size={20} className="shrink-0" />
          <span className="min-w-0 flex-1"><b className="block text-sm">{c.name}</b><span className="block text-xs text-white/70">{c.about}</span></span>
        </button>
      ))}
    </div>
  );
}
