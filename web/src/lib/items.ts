import type { ItemStack } from './types';
import { Apple, Backpack, Bandage, Crosshair, Droplets, Leaf, type LucideIcon, Package, Sandwich, Slice, Smartphone, Stethoscope, Swords, Wrench, Zap } from 'lucide-react';
import { tr } from './i18n';

/** Solo l'aspetto degli oggetti. Peso, quantità ed effetti li decide il server: src/ench_core/Server/Items.cs. */
export type Rarity = 'comune' | 'non_comune' | 'raro' | 'leggendario';

export interface ItemDef { label: string; grams: number; rarity: Rarity; category: string; description: string; icon: LucideIcon; usable?: boolean; keep?: boolean; rpOnly?: boolean }

const ITEMS: Record<string, ItemDef> = {
  water: { label: tr('Acqua'), grams: 500, rarity: 'comune', category: tr('Consumabile'), description: tr('Bottiglia da mezzo litro. Toglie la sete.'), icon: Droplets, usable: true },
  bread: { label: tr('Panino'), grams: 300, rarity: 'comune', category: tr('Consumabile'), description: tr('Panino farcito. Toglie la fame.'), icon: Sandwich, usable: true },
  apple: { label: tr('Mela'), grams: 200, rarity: 'comune', category: tr('Consumabile'), description: tr("Fresca e croccante. Toglie un po' di fame e di sete."), icon: Apple, usable: true },
  medkit: { label: tr('Kit medico'), grams: 1200, rarity: 'raro', category: tr('Medicina'), description: tr('Riporta la salute al massimo.'), icon: Stethoscope, usable: true },
  bandage: { label: tr('Benda'), grams: 100, rarity: 'comune', category: tr('Medicina'), description: tr("Ferma le ferite: recupera un po' di salute."), icon: Bandage, usable: true },
  phone: { label: 'Smartphone', grams: 200, rarity: 'non_comune', category: tr('Elettronica'), description: tr('Il tuo telefono: banca, statistiche e personaggio.'), icon: Smartphone, usable: true, keep: true },
  backpack: { label: tr('Zaino tattico'), grams: 2000, rarity: 'leggendario', category: tr('Equipaggiamento'), description: tr('Finché lo porti puoi trasportare 15 kg in più.'), icon: Backpack },
  knife: { label: tr('Coltello'), grams: 300, rarity: 'raro', category: tr('Arma'), description: tr("Si impugna solo nell'RP."), icon: Slice, usable: true, rpOnly: true },
  bat: { label: tr('Mazza'), grams: 1000, rarity: 'non_comune', category: tr('Arma'), description: tr("Mazza da baseball. Si impugna solo nell'RP."), icon: Swords, usable: true, rpOnly: true },
  pistol: { label: tr('Pistola'), grams: 1100, rarity: 'leggendario', category: tr('Arma'), description: tr("Si impugna solo nell'RP. Le munizioni si comprano a parte."), icon: Crosshair, usable: true, rpOnly: true },
  ammo: { label: tr('Munizioni'), grams: 400, rarity: 'raro', category: tr('Munizioni'), description: tr('24 colpi per la pistola.'), icon: Zap, usable: true, rpOnly: true },
  smg: { label: tr('Mitraglietta'), grams: 2400, rarity: 'raro', category: tr('Arma'), description: tr("Si impugna solo nell'RP. Ricarica con le munizioni della mitraglietta."), icon: Crosshair, usable: true, rpOnly: true },
  ammo_smg: { label: tr('Munizioni mitraglietta'), grams: 500, rarity: 'raro', category: tr('Munizioni'), description: tr('30 colpi per la mitraglietta.'), icon: Zap, usable: true, rpOnly: true },
  shotgun: { label: tr('Fucile a pompa'), grams: 3000, rarity: 'leggendario', category: tr('Arma'), description: tr("Si impugna solo nell'RP. Ricarica con le cartucce da caccia."), icon: Crosshair, usable: true, rpOnly: true },
  ammo_shotgun: { label: tr('Cartucce da caccia'), grams: 500, rarity: 'raro', category: tr('Munizioni'), description: tr('8 cartucce per il fucile a pompa.'), icon: Zap, usable: true, rpOnly: true },
  repairkit: { label: tr('Kit di riparazione'), grams: 800, rarity: 'non_comune', category: tr('Attrezzo'), description: tr('Riporta a nuovo la tua arma più consumata.'), icon: Wrench, usable: true },
  canapa: { label: tr('Canapa'), grams: 50, rarity: 'non_comune', category: tr('Materiale'), description: tr('Foglie di canapa raccolte in giro: si lavorano in laboratorio.'), icon: Leaf },
  bustina: { label: tr('Bustina pronta'), grams: 20, rarity: 'raro', category: tr('Mercato nero'), description: tr('Prodotto finito, pronto per il mercato nero.'), icon: Package },
};

export const ITEM_NAMES = Object.keys(ITEMS);

const UNKNOWN: ItemDef = { label: tr('Sconosciuto'), grams: 0, rarity: 'comune', category: '', description: '', icon: Package };

export const itemDef = (name: string): ItemDef => ITEMS[name] ?? UNKNOWN;

/** Come itemDef, ma conosce anche gli oggetti aggiunti da altri script: li descrive il server. */
export function stackDef(item: ItemStack): ItemDef {
  if (ITEMS[item.name] || item.label === undefined) return itemDef(item.name);
  return {
    label: item.label, grams: item.grams ?? 0, rarity: item.weapon ? 'raro' : 'comune', category: item.weapon ? tr('Arma') : tr('Oggetto'),
    description: item.about ?? '', icon: item.weapon ? Crosshair : Package, usable: item.usable || item.weapon, rpOnly: item.weapon,
  };
}

/** Classi scritte per intero: Tailwind le deve vedere così. */
export const RARITY: Record<Rarity, { label: string; text: string; border: string; bg: string; pill: string }> = {
  comune: { label: tr('Comune'), text: 'text-slate-300', border: 'border-white/10', bg: 'from-slate-400/10', pill: 'bg-slate-400/15 text-slate-300 border-slate-400/25' },
  non_comune: { label: tr('Non comune'), text: 'text-emerald-300', border: 'border-emerald-400/25', bg: 'from-emerald-400/15', pill: 'bg-emerald-500/15 text-emerald-300 border-emerald-500/30' },
  raro: { label: tr('Raro'), text: 'text-sky-300', border: 'border-sky-400/25', bg: 'from-sky-400/15', pill: 'bg-sky-500/15 text-sky-300 border-sky-500/30' },
  leggendario: { label: tr('Leggendario'), text: 'text-amber-300', border: 'border-amber-400/35', bg: 'from-amber-400/20', pill: 'bg-amber-500/15 text-amber-300 border-amber-500/30' },
};
