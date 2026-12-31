import { create } from 'zustand';
import type { ItemStack } from '../lib/types';

/** Oggetto tenuto in mano nel Full RP, detto dal server. */
export const useHand = create<{ item: ItemStack | null; giving: boolean }>(() => ({ item: null, giving: false }));
