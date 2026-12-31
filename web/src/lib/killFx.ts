import { create } from 'zustand';
import { tr } from './i18n';
import { toMod } from './nui';

export type KillStyle = 'cenere' | 'fulmine' | 'anima' | 'cristalli' | 'nessuno';
/** Gli stessi nomi di src/Logic/GangWarRules.cs. */
export const KILL_STYLES: { id: KillStyle; name: string; about: string }[] = [
  { id: 'cenere', name: tr('Cenere'), about: tr('Il corpo brucia e sale in braci') },
  { id: 'fulmine', name: tr('Fulmine'), about: tr('Un lampo dal cielo e un\'onda a terra') },
  { id: 'anima', name: tr('Anima'), about: tr('Anelli e luci che salgono piano') },
  { id: 'cristalli', name: tr('Cristalli'), about: tr('Un\'esplosione di schegge') },
  { id: 'nessuno', name: tr('Nessun effetto'), about: tr('Le tue uccisioni restano normali') },
];

export const useKillFx = create<{ style: KillStyle; on: boolean }>(() => ({ style: 'cenere', on: true }));
/** what: leggi, scegli, mostra, prova (KillShow.cs). */
export const sendKill = (what: string, text = ''): void => void toMod('uccisioni', what, text);
