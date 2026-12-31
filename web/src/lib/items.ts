import type { ItemStack } from './types';
import { Backpack, Bandage, Crosshair, Droplets, Leaf, type LucideIcon, Package, Sandwich, Slice, Smartphone, Stethoscope, Swords, Wrench, Zap } from 'lucide-react';
import { tr } from './i18n';

/** Solo l'aspetto degli oggetti. Peso, quantità ed effetti li decide il server: src/Logic/Items.cs. */
export type Rarity = 'comune' | 'non_comune' | 'raro' | 'leggendario';

export interface ItemDef { label: string; grams: number; rarity: Rarity; category: string; description: string; icon: LucideIcon; image?: string; usable?: boolean; keep?: boolean; rpOnly?: boolean }

const ITEMS: Record<string, ItemDef> = {
  // --- NEXO: base ---
  water: { label: tr('Acqua'), grams: 500, rarity: 'comune', category: tr('Bevande'), description: tr("Bottiglia da mezzo litro. Toglie la sete."), icon: Droplets, image: 'water.svg', usable: true },
  bread: { label: tr('Panino'), grams: 300, rarity: 'comune', category: tr('Cibo'), description: tr('Panino farcito. Toglie la fame.'), icon: Sandwich, image: 'bread.svg', usable: true },
  medkit: { label: tr('Kit medico'), grams: 1200, rarity: 'raro', category: tr('Medicina'), description: tr('Riporta la salute al massimo.'), icon: Stethoscope, image: 'medkit.svg', usable: true },
  bandage: { label: tr('Benda'), grams: 100, rarity: 'comune', category: tr('Medicina'), description: tr("Ferma le ferite: recupera un po' di salute."), icon: Bandage, image: 'bandage.svg', usable: true },
  phone: { label: 'Smartphone', grams: 200, rarity: 'non_comune', category: tr('Elettronica'), description: tr('Il tuo telefono: banca, statistiche e personaggio.'), icon: Smartphone, image: 'phone.svg', usable: true, keep: true },
  backpack: { label: tr('Zaino tattico'), grams: 2000, rarity: 'leggendario', category: tr('Equipaggiamento'), description: tr('Finché lo porti puoi trasportare 15 kg in più.'), icon: Backpack, image: 'backpack.svg' },
  knife: { label: tr('Coltello'), grams: 300, rarity: 'raro', category: tr('Arma'), description: tr("Si impugna solo nell'RP."), icon: Slice, image: 'knife.svg', usable: true, rpOnly: true },
  bat: { label: tr('Mazza'), grams: 1000, rarity: 'non_comune', category: tr('Arma'), description: tr("Mazza da baseball. Si impugna solo nell'RP."), icon: Swords, image: 'bat.svg', usable: true, rpOnly: true },
  pistol: { label: tr('Pistola'), grams: 1100, rarity: 'leggendario', category: tr('Arma'), description: tr("Si impugna solo nell'RP. Le munizioni si comprano a parte."), icon: Crosshair, image: 'pistol.svg', usable: true, rpOnly: true },
  ammo: { label: tr('Munizioni'), grams: 400, rarity: 'raro', category: tr('Munizioni'), description: tr('24 colpi per la pistola.'), icon: Zap, image: 'ammo.svg', usable: true, rpOnly: true },
  smg: { label: tr('Mitraglietta'), grams: 2400, rarity: 'raro', category: tr('Arma'), description: tr("Si impugna solo nell'RP. Ricarica con le munizioni della mitraglietta."), icon: Crosshair, image: 'smg.svg', usable: true, rpOnly: true },
  ammo_smg: { label: tr('Munizioni mitraglietta'), grams: 500, rarity: 'raro', category: tr('Munizioni'), description: tr('30 colpi per la mitraglietta.'), icon: Zap, image: 'ammo_smg.svg', usable: true, rpOnly: true },
  shotgun: { label: tr('Fucile a pompa'), grams: 3000, rarity: 'leggendario', category: tr('Arma'), description: tr("Si impugna solo nell'RP. Ricarica con le cartucce da caccia."), icon: Crosshair, image: 'shotgun.svg', usable: true, rpOnly: true },
  ammo_shotgun: { label: tr('Cartucce da caccia'), grams: 500, rarity: 'raro', category: tr('Munizioni'), description: tr('8 cartucce per il fucile a pompa.'), icon: Zap, image: 'ammo_shotgun.svg', usable: true, rpOnly: true },
  repairkit: { label: tr('Kit di riparazione'), grams: 800, rarity: 'non_comune', category: tr('Attrezzo'), description: tr('Riporta a nuovo la tua arma più consumata.'), icon: Wrench, image: 'repairkit.svg', usable: true },
  canapa: { label: tr('Canapa'), grams: 50, rarity: 'non_comune', category: tr('Materiale'), description: tr('Foglie di canapa raccolte in giro: si lavorano in laboratorio.'), icon: Leaf, image: 'canapa.svg' },
  bustina: { label: tr('Bustina pronta'), grams: 20, rarity: 'raro', category: tr('Mercato nero'), description: tr('Prodotto finito, pronto per il mercato nero.'), icon: Package, image: 'bustina.svg' },

  // --- Inventario RP completo (dal vecchio server) ---
  snack: { label: tr('Patatine'), grams: 150, rarity: 'comune', category: tr('Cibo'), description: tr('Sacchetto di patatine croccanti: +12 fame e +10 salute.'), icon: Sandwich, image: 'snack.svg', usable: true },
  coffee: { label: tr('Caffè'), grams: 300, rarity: 'comune', category: tr('Bevande'), description: tr('Caffè caldo: +20 sete e +10 salute.'), icon: Droplets, image: 'coffee.svg', usable: true },
  soda: { label: tr('Bibita'), grams: 350, rarity: 'comune', category: tr('Bevande'), description: tr('Lattina di bibita gassata: +20 sete e +10 salute.'), icon: Droplets, image: 'soda.svg', usable: true },
  energy_drink: { label: tr('Energy Drink'), grams: 350, rarity: 'non_comune', category: tr('Bevande'), description: tr('Lattina energetica: +10 sete e una bella carica.'), icon: Droplets, image: 'energy_drink.svg', usable: true },
  painkiller: { label: tr('Antidolorifico'), grams: 50, rarity: 'non_comune', category: tr('Medicina'), description: tr('Compresse antidolorifiche: recupera 20 punti vita.'), icon: Stethoscope, image: 'painkiller.svg', usable: true },
  radio: { label: tr('Radio Ricetrasmittente'), grams: 300, rarity: 'non_comune', category: tr('Elettronica'), description: tr('Radio per comunicare sulla frequenza.'), icon: Smartphone, image: 'radio.svg' },
  flashlight: { label: tr('Torcia'), grams: 250, rarity: 'comune', category: tr('Elettronica'), description: tr('Torcia portatile a LED: utile quando cala il buio.'), icon: Zap, image: 'flashlight.svg' },
  lockpick: { label: tr('Grimaldello'), grams: 50, rarity: 'non_comune', category: tr('Strumenti'), description: tr('Attrezzo per aprire serrature. Usalo con cautela.'), icon: Wrench, image: 'lockpick.svg' },
  screwdriver: { label: tr('Cacciavite'), grams: 200, rarity: 'comune', category: tr('Strumenti'), description: tr('Cacciavite a testa piatta: indispensabile per piccole riparazioni.'), icon: Wrench, image: 'screwdriver.svg' },
  duct_tape: { label: tr('Nastro Adesivo'), grams: 150, rarity: 'comune', category: tr('Strumenti'), description: tr('Rotolo di nastro telato: ripara, lega e nasconde qualsiasi cosa.'), icon: Package, image: 'duct_tape.svg' },
  rope: { label: tr('Corda'), grams: 500, rarity: 'comune', category: tr('Strumenti'), description: tr('Corda resistente in fibra naturale.'), icon: Package, image: 'rope.svg' },
  money_case: { label: tr('Valigetta Contanti'), grams: 2000, rarity: 'raro', category: tr('Valori'), description: tr('Valigetta rinforzata per trasportare contanti. Oggetto raro.'), icon: Package, image: 'money_case.svg' },
  gold_bar: { label: tr("Lingotto d'Oro"), grams: 1000, rarity: 'raro', category: tr('Valori'), description: tr("Lingotto d'oro massiccio. Oggetto raro."), icon: Package, image: 'gold_bar.svg' },
  diamond: { label: tr('Diamante'), grams: 100, rarity: 'leggendario', category: tr('Valori'), description: tr('Diamante grezzo di grande valore. Oggetto raro.'), icon: Package, image: 'diamond.svg' },
  id_card: { label: tr("Carta d'Identità"), grams: 20, rarity: 'non_comune', category: tr('Documenti'), description: tr("Documento d'identità personale."), icon: Package, image: 'id_card.svg', keep: true },
  documents: { label: tr('Documenti'), grams: 50, rarity: 'non_comune', category: tr('Documenti'), description: tr('Cartella con documenti ufficiali.'), icon: Package, image: 'documents.svg', keep: true },
  handcuffs: { label: tr('Manette'), grams: 300, rarity: 'non_comune', category: tr('Personali'), description: tr('Manette in acciaio per le forze dell\'ordine.'), icon: Package, image: 'handcuffs.svg' },
  wallet: { label: tr('Portafoglio'), grams: 100, rarity: 'comune', category: tr('Personali'), description: tr('Portafoglio in pelle.'), icon: Package, image: 'wallet.svg', keep: true },

  // --- Pasticceria ---
  flour: { label: tr('Farina'), grams: 100, rarity: 'comune', category: tr('Pasticceria'), description: tr("Ingrediente per l'impasto dei biscotti."), icon: Package, image: 'flour.svg' },
  sugar: { label: tr('Zucchero'), grams: 100, rarity: 'comune', category: tr('Pasticceria'), description: tr("Ingrediente per l'impasto dei biscotti."), icon: Package, image: 'sugar.svg' },
  butter: { label: tr('Burro'), grams: 100, rarity: 'comune', category: tr('Pasticceria'), description: tr("Ingrediente per l'impasto dei biscotti."), icon: Package, image: 'butter.svg' },
  eggs: { label: tr('Uova'), grams: 60, rarity: 'comune', category: tr('Pasticceria'), description: tr("Ingrediente per l'impasto dei biscotti."), icon: Package, image: 'eggs.svg' },
  choc_chips: { label: tr('Gocce di Cioccolato'), grams: 50, rarity: 'comune', category: tr('Pasticceria'), description: tr('Gocce di cioccolato per i biscotti al cioccolato.'), icon: Package, image: 'choc_chips.svg' },
  dough_classic: { label: tr('Impasto Classico'), grams: 400, rarity: 'comune', category: tr('Pasticceria'), description: tr('Impasto crudo: va cotto nel forno della pasticceria.'), icon: Package, image: 'dough_classic.svg' },
  dough_choco: { label: tr('Impasto al Cioccolato'), grams: 450, rarity: 'comune', category: tr('Pasticceria'), description: tr('Impasto crudo: va cotto nel forno della pasticceria.'), icon: Package, image: 'dough_choco.svg' },
  dough_butter: { label: tr('Impasto al Burro'), grams: 400, rarity: 'comune', category: tr('Pasticceria'), description: tr('Impasto crudo: va cotto nel forno della pasticceria.'), icon: Package, image: 'dough_butter.svg' },
  cookie_classic: { label: tr('Biscotto Classico'), grams: 30, rarity: 'comune', category: tr('Cibo'), description: tr('Biscotto fatto in casa: +8 fame e +5 salute.'), icon: Sandwich, image: 'cookie_classic.svg', usable: true },
  cookie_choco: { label: tr('Biscotto al Cioccolato'), grams: 30, rarity: 'comune', category: tr('Cibo'), description: tr('Con gocce di cioccolato: +10 fame e +5 salute.'), icon: Sandwich, image: 'cookie_choco.svg', usable: true },
  cookie_butter: { label: tr('Biscotto al Burro'), grams: 30, rarity: 'comune', category: tr('Cibo'), description: tr('Friabile e burroso: +9 fame e +5 salute.'), icon: Sandwich, image: 'cookie_butter.svg', usable: true },
  cookie_burnt: { label: tr('Biscotto Bruciato'), grams: 30, rarity: 'comune', category: tr('Cibo'), description: tr('Lasciato troppo in forno: +2 fame, e basta.'), icon: Sandwich, image: 'cookie_burnt.svg', usable: true },

  // --- Cyber Bar NEXO 6 ---
  nexo_lager: { label: 'NEXO Lager', grams: 500, rarity: 'non_comune', category: tr('Cyber Bar'), description: tr('Birra bionda della casa NEXO 6: +32 sete.'), icon: Droplets, image: 'nexo_lager.svg', usable: true },
  nexo_classic: { label: 'NEXO Classic', grams: 500, rarity: 'comune', category: tr('Cyber Bar'), description: tr('Birra classica del bancone NEXO 6: +30 sete.'), icon: Droplets, image: 'nexo_classic.svg', usable: true },
  nexo_ipa: { label: 'NEXO IPA', grams: 500, rarity: 'non_comune', category: tr('Cyber Bar'), description: tr('IPA luppolata della casa NEXO 6: +28 sete.'), icon: Droplets, image: 'nexo_ipa.svg', usable: true },
  nexo_sunrise: { label: 'NEXO Sunrise', grams: 300, rarity: 'raro', category: tr('Cyber Bar'), description: tr('Cocktail agrumato del Cyber Bar: +24 sete.'), icon: Droplets, image: 'nexo_sunrise.svg', usable: true },
  nexo_power: { label: 'NEXO Power', grams: 350, rarity: 'raro', category: tr('Cyber Bar'), description: tr('Energy mix verde del Cyber Bar: +20 sete e +5 fame.'), icon: Droplets, image: 'nexo_power.svg', usable: true },
  nexo_ice: { label: 'NEXO Ice', grams: 350, rarity: 'non_comune', category: tr('Cyber Bar'), description: tr('Cocktail ghiacciato azzurro: +28 sete.'), icon: Droplets, image: 'nexo_ice.svg', usable: true },
  nexo_milk: { label: 'NEXO Milk', grams: 350, rarity: 'comune', category: tr('Cyber Bar'), description: tr('Latte dolce del Cyber Bar: +22 sete e +8 fame.'), icon: Droplets, image: 'nexo_milk.svg', usable: true },
  nexo_energy: { label: 'NEXO Energy', grams: 300, rarity: 'raro', category: tr('Cyber Bar'), description: tr('Shooter energetico del Cyber Bar: +15 sete.'), icon: Droplets, image: 'nexo_energy.svg', usable: true },
  nexo_juice: { label: 'NEXO Juice', grams: 350, rarity: 'comune', category: tr('Cyber Bar'), description: tr('Succo di frutta fresco del Cyber Bar: +26 sete.'), icon: Droplets, image: 'nexo_juice.svg', usable: true },
};

export const ITEM_NAMES = Object.keys(ITEMS);

const UNKNOWN: ItemDef = { label: tr('Sconosciuto'), grams: 0, rarity: 'comune', category: '', description: '', icon: Package };

export const itemDef = (name: string): ItemDef => ITEMS[name] ?? UNKNOWN;

/** Come itemDef, ma conosce anche gli oggetti aggiunti da altri script: li descrive il server. */
export function stackDef(item: ItemStack): ItemDef {
  if (ITEMS[item.name] || item.label === undefined) return itemDef(item.name);
  return {
    label: item.label, grams: item.grams ?? 0, rarity: item.weapon ? 'raro' : 'comune', category: item.weapon ? tr('Arma') : tr('Oggetto'),
    description: item.about ?? '', icon: item.weapon ? Crosshair : Package, image: item.image, usable: item.usable || item.weapon, rpOnly: item.weapon,
  };
}

/** Classi scritte per intero: Tailwind le deve vedere così. */
export const RARITY: Record<Rarity, { label: string; text: string; border: string; bg: string; pill: string }> = {
  comune: { label: tr('Comune'), text: 'text-slate-300', border: 'border-white/10', bg: 'from-slate-400/10', pill: 'bg-slate-400/15 text-slate-300 border-slate-400/25' },
  non_comune: { label: tr('Non comune'), text: 'text-emerald-300', border: 'border-emerald-400/25', bg: 'from-emerald-400/15', pill: 'bg-emerald-500/15 text-emerald-300 border-emerald-500/30' },
  raro: { label: tr('Raro'), text: 'text-sky-300', border: 'border-sky-400/25', bg: 'from-sky-400/15', pill: 'bg-sky-500/15 text-sky-300 border-sky-500/30' },
  leggendario: { label: tr('Leggendario'), text: 'text-amber-300', border: 'border-amber-400/35', bg: 'from-amber-400/20', pill: 'bg-amber-500/15 text-amber-300 border-amber-500/30' },
};
