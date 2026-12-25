import { Home } from 'lucide-react';
import { Shell } from '../Shell';
import { CasaPanel } from './CasaPanel';
import { tr } from '../../lib/i18n';

/** Pannello Casa (M6): si apre col tasto E alla porta di una casa; lo stesso contenuto è nell'app Casa del telefono. */
export default function Casa() {
  return (
    <Shell title={tr('Casa')} subtitle={tr('Contratto, entra ed esci, armadio')} icon={<Home size={18} />} className="w-[440px]">
      <CasaPanel />
    </Shell>
  );
}
