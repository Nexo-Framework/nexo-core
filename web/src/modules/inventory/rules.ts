import { type ItemDef, stackDef } from '../../lib/items';
import { locale, tr } from '../../lib/i18n';
import type { Bag, ItemStack } from '../../lib/types';

/** Come si divide la borsa: gli stessi numeri di src/Logic/BagLayout.cs, che è quello che decide. */
export const POCKETS = 6, GEAR = 36;
export const GEAR_SLOTS = [
  { label: tr('Telefono'), items: ['phone'] }, { label: 'Radio', items: ['radio'] },
  { label: tr('Documenti'), items: ['id_card', 'documents'] }, { label: tr('Portafoglio'), items: ['wallet'] },
];

export type Side = 'b' | 's'; // borsa o contenitore, come nella richiesta inv:put
export interface Ref { side: Side; i: number }
export interface Entry extends Ref { item: ItemStack; def: ItemDef; cat: Cat; where: string }

export const kg = (g: number, digits = 2) => (g / 1000).toFixed(digits).replace('.', locale() === 'it-IT' ? ',' : '.');

export type Cat = 'food' | 'drink' | 'medical' | 'tech' | 'tool' | 'weapon' | 'valuable' | 'document' | 'misc';
export const CATS: [Cat, string][] = [
  ['food', tr('Cibo')], ['drink', tr('Bevande')], ['medical', tr('Medicina')], ['weapon', tr('Armi')], ['tech', tr('Elettronica')],
  ['tool', tr('Strumenti')], ['valuable', tr('Valori')], ['document', tr('Documenti')], ['misc', tr('Personali')],
];
const GROUP: Record<string, Cat> = {
  [tr('Cibo')]: 'food', [tr('Pasticceria')]: 'food', [tr('Bevande')]: 'drink', [tr('Cyber Bar')]: 'drink', [tr('Medicina')]: 'medical',
  [tr('Arma')]: 'weapon', [tr('Munizioni')]: 'weapon', [tr('Elettronica')]: 'tech', [tr('Strumenti')]: 'tool', [tr('Attrezzo')]: 'tool', [tr('Materiale')]: 'tool',
  [tr('Valori')]: 'valuable', [tr('Mercato nero')]: 'valuable', [tr('Documenti')]: 'document',
};
export const catOf = (def: ItemDef): Cat => GROUP[def.category] ?? 'misc';

/** Ingombro nella vista Griglia, larghezza per altezza (dal catalogo di ENCH 2). Conta solo per l'aspetto: il limite vero è il peso. */
const SIZE: Record<string, [number, number]> = {
  water: [1, 2], soda: [1, 2], energy_drink: [1, 2], medkit: [2, 2], phone: [1, 2], radio: [1, 2], flashlight: [1, 2], money_case: [2, 2], gold_bar: [2, 1], backpack: [3, 3],
  knife: [1, 2], bat: [1, 4], pistol: [2, 1], smg: [3, 2], shotgun: [5, 1], repairkit: [2, 1], rope: [2, 2],
  nexo_lager: [1, 2], nexo_classic: [1, 2], nexo_ipa: [1, 2], nexo_sunrise: [1, 2], nexo_ice: [1, 2], nexo_milk: [1, 2], nexo_juice: [1, 2],
};
export const sizeOf = (item: ItemStack): [number, number] => SIZE[item.name] ?? (item.weapon ? [3, 1] : [1, 1]);

export const gearOf = (name: string) => GEAR_SLOTS.findIndex((g) => g.items.includes(name));
export const inGear = (r: Ref) => r.side === 'b' && r.i >= GEAR;

export function entries(bag: Bag): Entry[] {
  const make = (side: Side, slots: (ItemStack | null)[]) => slots.flatMap((item, i) => {
    if (!item || item.hidden) return [];
    const def = stackDef(item);
    return [{ side, i, item, def, cat: catOf(def), where: side === 's' ? bag.box!.label : i < POCKETS ? tr('Tasche') : i < GEAR ? tr('Zaino') : tr('Equipaggiamento') }];
  });
  return [...make('b', bag.slots), ...(bag.box ? make('s', bag.box.slots) : [])];
}
export const weightOf = (slots: (ItemStack | null)[]) => slots.reduce((s, x) => s + (x ? stackDef(x).grams * x.count : 0), 0);
