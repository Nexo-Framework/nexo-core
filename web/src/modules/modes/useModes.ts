import { useEffect, useState } from 'react';
import { fetchRpc } from '../../lib/nui';
import type { ModesResult } from '../../lib/types';
import { uiSound } from '../../lib/uiSounds';
import { closeMenu, useUi } from '../../store/ui';

/** Elenco delle modalità accese sul server e ingresso in una di loro: lo usano il selettore (F5) e la pagina RP (F4). */
export function useModes() {
  const [data, setData] = useState<ModesResult | null>(null);
  const [error, setError] = useState('');
  const [busy, setBusy] = useState('');
  useEffect(() => {
    uiSound.open();
    fetchRpc<ModesResult>('modes:list').then(setData, (e: Error) => setError(e.message));
  }, []);
  const go = async (id: string) => {
    if (busy) return;
    uiSound.select();
    setBusy(id);
    setError('');
    try {
      await fetchRpc('modes:set', id);
      // Il server può aver già aperto un menu della modalità (per esempio la scelta della pista): chiudi solo il selettore F5.
      if (useUi.getState().menu === 'modes') closeMenu();
    } catch (e) {
      setError((e as Error).message);
      setBusy('');
    }
  };
  return { data, error, busy, go };
}
