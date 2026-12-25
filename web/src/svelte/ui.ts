import { readable } from 'svelte/store';
import { useUi } from '../store/ui';

/** Lo stesso store dei moduli React, letto da Svelte con `$ui`: un solo ponte con il gioco per tutti e due. */
export const ui = readable(useUi.getState(), (set) => {
  set(useUi.getState());
  return useUi.subscribe(set);
});
