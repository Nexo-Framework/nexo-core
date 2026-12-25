import { Crosshair, Minus, Plus, ShieldAlert } from 'lucide-react';
import { useEffect, useState } from 'react';
import { itemDef, RARITY } from '../../lib/items';
import { fmt } from '../../lib/level';
import { fetchRpc } from '../../lib/nui';
import type { ArmoryResult } from '../../lib/types';
import { Shell } from '../Shell';
import { tr } from '../../lib/i18n';

/** Armeria (M5): armi, munizioni e kit con prezzi in data/armeria.txt; il porto d'armi dipende da ench_gun_license. */
export default function Armory() {
  const [data, setData] = useState<ArmoryResult | null>(null);
  const [msg, setMsg] = useState<{ ok: boolean; text: string } | null>(null);
  useEffect(() => {
    fetchRpc<ArmoryResult>('armory:list').then(setData, (e: Error) => setMsg({ ok: false, text: e.message }));
  }, []);

  const buy = async (name: string, n: number) => {
    setMsg(null);
    try {
      setData(await fetchRpc<ArmoryResult>('armory:buy', name, n));
      setMsg({ ok: true, text: tr('Comprato: {0} x{1}', itemDef(name).label, n) });
    } catch (e) {
      setMsg({ ok: false, text: (e as Error).message });
    }
  };

  const noLicense = !!data && data.licenseOn && !data.licensed;
  return (
    <Shell title={tr('Armeria')} subtitle={tr('Armi, munizioni e kit di riparazione')} icon={<Crosshair size={18} />} className="w-[760px]"
      actions={data && <span className="mr-2 text-lg font-bold tabular-nums text-emerald-300">$ {fmt(data.money)}</span>}>
      {data && !data.open && <p className="mb-3 rounded-lg bg-amber-500/15 px-3 py-2 text-sm text-amber-200">{data.why}</p>}
      {noLicense && (
        <p className="mb-3 flex items-center gap-2 rounded-lg bg-amber-500/15 px-3 py-2 text-xs text-amber-200">
          <ShieldAlert size={14} /> {tr("Porto d'armi: serve un lavoro di polizia. Munizioni e kit restano in vendita.")}
        </p>
      )}
      <div className="grid grid-cols-3 gap-3">
        {data?.items.map((i) => <Item key={i.name} name={i.name} price={i.price} money={data.money} open={data.open} blocked={noLicense && i.weapon} onBuy={(n) => buy(i.name, n)} />)}
      </div>
      <p className={`mt-3 min-h-5 text-sm ${msg?.ok ? 'text-emerald-300' : 'text-rose-300'}`} role="status">{msg?.text}</p>
    </Shell>
  );
}

function Item({ name, price, money, open, blocked, onBuy }: { name: string; price: number; money: number; open: boolean; blocked: boolean; onBuy: (n: number) => void }) {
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
        <button disabled={!open || blocked || price * n > money} onClick={() => onBuy(n)} className="flex-1 rounded-lg bg-emerald-500 py-1.5 text-xs font-semibold text-emerald-950 enabled:hover:bg-emerald-400 disabled:bg-white/10 disabled:text-slate-400">
          {blocked ? tr("Serve il porto d'armi") : tr('Compra')}
        </button>
      </div>
    </div>
  );
}
