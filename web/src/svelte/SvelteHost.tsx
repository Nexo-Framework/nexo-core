import { useEffect, useRef } from 'react';
import { mount, unmount, type Component } from 'svelte';

/** Monta un componente Svelte dentro la NUI: una sola pagina, un solo ponte con il gioco. */
export function svelteHost(component: Component): () => React.JSX.Element {
  return function SvelteHost() {
    const ref = useRef<HTMLDivElement>(null);
    useEffect(() => {
      const app = mount(component, { target: ref.current!, intro: true });
      return () => void unmount(app);
    }, []);
    return <div ref={ref} />;
  };
}
