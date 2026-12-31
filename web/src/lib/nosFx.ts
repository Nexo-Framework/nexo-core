import { create } from 'zustand';
import { tr } from './i18n';
import { toMod } from './nui';

export type NosStyle = 'fiamma' | 'plasma' | 'scintille';
export type NosColor = 'azzurro' | 'viola' | 'magenta' | 'rosso' | 'arancio' | 'verde' | 'bianco';
export interface NosLook { size: number; color: NosColor }

export const NOS_STYLES: { id: NosStyle | 'nessuno'; name: string; about: string }[] = [
  { id: 'fiamma', name: tr('Fiamma'), about: tr('Getto di fuoco stretto dagli scarichi') },
  { id: 'plasma', name: 'Plasma', about: tr('Anelli di energia che si aprono dietro l\'auto') },
  { id: 'scintille', name: tr('Scintille'), about: tr('Scia lunga di luci che resta sulla strada') },
  { id: 'nessuno', name: tr('Nessun effetto'), about: tr('Il NOS spinge lo stesso') },
];
/** Gli stessi colori di src/Logic/NosLook.cs. */
export const NOS_COLORS: { id: NosColor; name: string; hex: string }[] = [
  { id: 'azzurro', name: tr('Azzurro'), hex: '#20a8ff' }, { id: 'viola', name: tr('Viola'), hex: '#8038ff' }, { id: 'magenta', name: 'Magenta', hex: '#ff2888' },
  { id: 'rosso', name: tr('Rosso'), hex: '#ff2a20' }, { id: 'arancio', name: tr('Arancio'), hex: '#ff7a18' }, { id: 'verde', name: tr('Verde'), hex: '#28ff60' }, { id: 'bianco', name: tr('Bianco'), hex: '#ffffff' },
];

export const useNosFx = create<{ style: NosStyle | 'nessuno'; looks: Record<NosStyle, NosLook> }>(() => ({
  style: 'fiamma', looks: { fiamma: { size: 100, color: 'azzurro' }, plasma: { size: 100, color: 'viola' }, scintille: { size: 100, color: 'arancio' } },
}));

/** what: leggi, scegli, salva, prova (NosEffects.cs). */
export const sendNos = (what: string, text = ''): void => void toMod('nos', what, text);
export function saveNos(style: NosStyle, look: NosLook): void {
  useNosFx.setState((s) => ({ looks: { ...s.looks, [style]: look } }));
  sendNos('salva', `${style}|${look.size}|${look.color}`);
}
