import { useEffect, useState } from 'react';
import { tr } from './i18n';
import { fetchRpc, onNuiMessage } from './nui';

/** Danno di un'arma del PvP (risorsa ench_danno). base = valore originale, head = un colpo in testa uccide. */
export interface PvpWeapon { id: string; label: string; kind: string; damage: number; base: number; head: boolean; baseHead: boolean }

export const KINDS: [string, string][] = [
  ['pistol', tr('Pistole')], ['sniper', tr('Cecchino')], ['rifle', tr("Fucili d'assalto")], ['mg', tr('Mitragliatrici')], ['smg', tr('Mitragliette')], ['shotgun', tr('Fucili a pompa')],
];

export const isChanged = (w: PvpWeapon): boolean => w.damage !== w.base || w.head !== w.baseHead;

/** Elenco attuale: si aggiorna da solo quando un admin cambia un valore. */
export function usePvpDamage(refresh = 0) {
  const [weapons, setWeapons] = useState<PvpWeapon[] | null>(null);
  const [error, setError] = useState('');
  useEffect(() => onNuiMessage<{ weapons: PvpWeapon[] }>('pvpDamage', (m) => setWeapons(m.weapons)), []);
  useEffect(() => {
    let alive = true;
    fetchRpc<{ weapons: PvpWeapon[] }>('danno:list').then(
      (r) => { if (alive) { setWeapons(r.weapons); setError(''); } },
      (e) => { if (alive) setError((e as Error).message); },
    );
    return () => { alive = false; };
  }, [refresh]);
  return { weapons, setWeapons, error };
}
