import { Minus, Plus, ShoppingCart } from 'lucide-react';
import { useEffect, useState } from 'react';
import { itemDef, RARITY } from '../../lib/items';
import { fmt } from '../../lib/level';
import { fetchRpc } from '../../lib/nui';
import type { ShopResult } from '../../lib/types';
import { Shell } from '../Shell';
import { tr } from '../../lib/i18n';

/** Negozio: nell'RP dentro i negozi (tasto E), altrove dal telefono. Prezzi e soldi li controlla il server. */
export default function Shop() {
  const [shop, setShop] = useState<ShopResult | null>(null);
  const [message, setMessage] = useState<{ ok: boolean; text: string } | null>(null);
  useEffect(() => {
    fetchRpc<ShopResult>('shop:list').then(setShop, (e: Error) => setMessage({ ok: false, text: e.message }));
  }, []);

  const buy = async (name: string, n: number) => {
    try {
      const { money } = await fetchRpc<{ money: number }>('shop:buy', name, n);
      setShop((s) => s && { ...s, money });
      setMessage({ ok: true, text: tr('Comprato: {0} x{1}', itemDef(name).label, n) });
    } catch (e) {
      setMessage({ ok: false, text: (e as Error).message });
    }
  };

  return (
    <Shell title={tr('Negozio')} subtitle={tr('Paghi con i contanti, poi con la banca')} icon={<ShoppingCart size={18} />} className="w-[760px]"
      actions={shop && <span className="mr-2 text-lg font-bold tabular-nums text-emerald-300">$ {fmt(shop.money)}</span>}>
      {shop && !shop.open && <p className="mb-3 rounded-lg bg-amber-500/15 px-3 py-2 text-sm text-amber-200">{shop.why}</p>}
      <div className="grid grid-cols-3 gap-3">
        {shop?.items.map((i) => <Item key={i.name} {...i} money={shop.money} open={shop.open} onBuy={(n) => buy(i.name, n)} />)}
      </div>
      <p className={`mt-3 min-h-5 text-sm ${message?.ok ? 'text-emerald-300' : 'text-rose-300'}`} role="status">{message?.text}</p>
    </Shell>
  );
}

function Item({ name, price, money, open, onBuy }: { name: string; price: number; money: number; open: boolean; onBuy: (n: number) => void }) {
  const [n, setN] = useState(1);
  const def = itemDef(name);
  const rar = RARITY[def.rarity];
  return (
    <div className={`flex flex-col rounded-xl border bg-gradient-to-b p-3.5 ${rar.border} ${rar.bg} to-transparent`}>
      <div className="flex items-start justify-between">
        <def.icon size={30} strokeWidth={1.75} className={rar.text} />
        <span className="text-lg font-bold tabular-nums">$ {fmt(price)}</span>
      </div>
      <h3 className="mt-2 text-sm font-semibold">{def.label}</h3>
      <p className="mt-0.5 min-h-8 text-xs leading-snug text-slate-300">{def.description}</p>
      <div className="mt-3 flex items-center gap-2">
        <button aria-label={tr('Meno')} disabled={n <= 1} onClick={() => setN(n - 1)} className="rounded-lg bg-white/10 p-1.5 enabled:hover:bg-white/20 disabled:opacity-40"><Minus size={13} /></button>
        <span className="w-5 text-center text-sm tabular-nums">{n}</span>
        <button aria-label={tr('Più')} disabled={n >= 20} onClick={() => setN(n + 1)} className="rounded-lg bg-white/10 p-1.5 enabled:hover:bg-white/20 disabled:opacity-40"><Plus size={13} /></button>
        <button disabled={!open || price * n > money} onClick={() => onBuy(n)} className="flex-1 rounded-lg bg-emerald-500 py-1.5 text-xs font-semibold text-emerald-950 enabled:hover:bg-emerald-400 disabled:bg-white/10 disabled:text-slate-400">{tr('Compra')}</button>
      </div>
    </div>
  );
}
