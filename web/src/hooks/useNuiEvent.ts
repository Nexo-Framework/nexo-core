import { useEffect, useRef } from 'react';
import { onNuiMessage } from '../lib/nui';

/** Si iscrive a un `action` inviato da SendNuiMessage. L'handler piu' recente viene sempre usato. */
export function useNuiEvent<T>(action: string, handler: (payload: T) => void): void {
  const ref = useRef(handler);
  ref.current = handler;
  useEffect(() => onNuiMessage<T>(action, (p) => ref.current(p)), [action]);
}
