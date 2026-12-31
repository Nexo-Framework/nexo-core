import { useEffect, useState } from 'react';
import { tr } from './i18n';
import { fetchRpc, onNuiMessage } from './nui';

/** Una regola degli Zombie (src/ench_zombie/Shared/ZombieBook.cs): il server tiene valori e limiti. */
export interface ZombieRule { key: string; value: number; base: number; min: number; max: number }
export type ZombiePart = 'tipi' | 'ondate' | 'boss' | 'radar';
interface Reply { can: boolean; rules: ZombieRule[] }

export const ZOMBIE_KINDS: { id: string; name: string; about: string; color: string }[] = [
  { id: 'comuni', name: tr('Comuni'), about: tr('I cinque Rhizome. Lenti e tanti.'), color: '#94a3b8' },
  { id: 'armadillo', name: 'Armadillo', about: tr('Veloce e fragile. Ti salta addosso, ti fa barcollare e può buttarti a terra.'), color: '#fbbf24' },
  { id: 'fafnir', name: 'Fafnir', about: tr('Resistente, picchia più forte dei comuni.'), color: '#fb923c' },
  { id: 'tauron', name: 'Tauron', about: tr('Il più forte: poca corsa, tanta vita, colpi pesanti.'), color: '#f43f5e' },
];

/** Valori attuali: si aggiornano da soli quando chi gestisce il server ne cambia uno. */
export function useZombieRules() {
  const [data, setData] = useState<Reply | null>(null);
  const [error, setError] = useState('');
  useEffect(() => onNuiMessage<{ rules: ZombieRule[] }>('zombieRules', (m) => setData((d) => (d ? { ...d, rules: m.rules } : d))), []);
  useEffect(() => {
    let alive = true;
    fetchRpc<Reply>('zombie:get').then((r) => { if (alive) setData(r); }, (e) => { if (alive) setError((e as Error).message); });
    return () => { alive = false; };
  }, []);
  const save = async (text: string) => {
    try { setData(await fetchRpc<Reply>('zombie:set', text)); setError(''); }
    catch (e) { setError((e as Error).message); }
  };
  return { data, error, save };
}
