import { tr } from '../../lib/i18n';
import { KINDS, usePvpDamage } from '../../lib/pvpDamage';

/** Danno di ogni arma del PvP, con i valori che valgono adesso. */
export function DamageTable() {
  const { weapons, error } = usePvpDamage();
  if (!weapons) return <p className="mt-4 text-sm text-dim">{error ? tr('Il danno delle armi non è disponibile: {0}', error) : tr('Caricamento...')}</p>;
  return (
    <table className="mt-4 w-full text-[15px]">
      <thead>
        <tr className="border-b border-line text-left text-xs text-dim">
          <th className="py-1.5 font-normal">{tr('Arma')}</th>
          <th className="py-1.5 text-right font-normal">{tr('Danno al corpo')}</th>
          <th className="w-44 py-1.5 pl-6 font-normal">{tr('Colpo in testa')}</th>
        </tr>
      </thead>
      {KINDS.map(([kind, title]) => {
        const rows = weapons.filter((w) => w.kind === kind);
        if (rows.length === 0) return null;
        return (
          <tbody key={kind}>
            <tr><th colSpan={3} scope="rowgroup" className="pb-1 pt-3 text-left text-xs font-semibold text-slate-300">{title}</th></tr>
            {rows.map((w) => (
              <tr key={w.id} className="border-b border-line/50">
                <td className="py-1.5">{w.label}</td>
                <td className="py-1.5 text-right font-semibold tabular-nums">{w.damage}</td>
                <td className={`py-1.5 pl-6 ${w.head ? 'font-semibold text-amber-200' : 'text-dim'}`}>{w.head ? tr('Uccide subito') : tr('Danno maggiore')}</td>
              </tr>
            ))}
          </tbody>
        );
      })}
    </table>
  );
}
