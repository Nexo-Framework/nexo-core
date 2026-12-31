import { create } from 'zustand';
import { tr } from '../lib/i18n';

export type IconLook = '3d' | 'olo' | 'luce' | 'piatta';
export const ICON_LOOKS: { id: IconLook; name: string }[] = [
  { id: '3d', name: '3D' }, { id: 'olo', name: tr('Olografiche') }, { id: 'luce', name: tr('Luminose') }, { id: 'piatta', name: tr('Normali') },
];
export type IconSet = 'fluent' | 'nexo';
export const ICON_SETS: { id: IconSet; name: string }[] = [{ id: 'fluent', name: 'Fluent' }, { id: 'nexo', name: 'Nexo' }];
const KEY = 'nexo-icone-modo';
const read = (): IconLook => {
  try { const v = localStorage.getItem(KEY); return ICON_LOOKS.find((l) => l.id === v)?.id ?? '3d'; } catch { return '3d'; }
};
const SET = 'nexo-icone-serie';
const readSet = (): IconSet => {
  try { return localStorage.getItem(SET) === 'nexo' ? 'nexo' : 'fluent'; } catch { return 'fluent'; }
};
/** Stile delle icone delle modalità, uguale ovunque: F5, HUD e ingresso. */
export const useIconLook = create<{ look: IconLook; set: IconSet }>(() => ({ look: read(), set: readSet() }));
export function setIconSet(set: IconSet): void {
  useIconLook.setState({ set });
  try { localStorage.setItem(SET, set); } catch { /* solo per questa sessione */ }
}
export function setIconLook(look: IconLook): void {
  useIconLook.setState({ look });
  try { localStorage.setItem(KEY, look); } catch { /* solo per questa sessione */ }
}
