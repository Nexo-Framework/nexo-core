import { X } from 'lucide-react';
import type { ReactNode } from 'react';
import { tr } from '../../lib/i18n';
import { uiSound } from '../../lib/uiSounds';
import { closeMenu } from '../../store/ui';
import './hub.css';

/** Cornice del selettore di ENCH 2: angoli luminosi, titolo e tasto per chiudere. Stile proprio, uguale in ogni modalità. */
export function Hub({ title, sub, className = '', children }: { title: ReactNode; sub: ReactNode; className?: string; children: ReactNode }) {
  return (
    <div className="hub-root">
      <div className={`hub-shell ${className}`}>
        <span aria-hidden className="hub-corner hub-corner--tl" />
        <span aria-hidden className="hub-corner hub-corner--br" />
        <header className="hub-head">
          <div className="min-w-0">
            <p className="hub-tag">Nexo Legacy</p>
            <h1>{title}</h1>
            <p className="hub-sub">{sub}</p>
          </div>
          <button type="button" className="hub-close" onMouseEnter={uiSound.hover} onClick={() => { uiSound.click(); closeMenu(); }}>
            <X size={18} /> {tr('Chiudi')} <kbd>ESC</kbd>
          </button>
        </header>
        {children}
      </div>
    </div>
  );
}
