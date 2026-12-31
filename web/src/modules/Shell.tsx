import { X } from 'lucide-react';
import type { ReactNode } from 'react';
import { closeMenu } from '../store/ui';
import { tr } from '../lib/i18n';

interface Props {
  title: string;
  subtitle?: string;
  icon?: ReactNode;
  actions?: ReactNode;
  children: ReactNode;
  className?: string;
}

/** Cornice comune dei menu con focus: pannello del tema attivo, header con icona, ESC/✕ per chiudere. */
export function Shell({ title, subtitle, icon, actions, children, className = '' }: Props) {
  return (
    <div className="fixed inset-0 flex items-center justify-center bg-gradient-to-b from-black/25 to-black/55">
      <div className={`ui-panel ui-panel--solid relative menu-enter p-5 ${className}`}>
        <header className="mb-4 flex items-center gap-3">
          {icon && <div className="ui-icon-tile h-10 w-10">{icon}</div>}
          <div className="flex-1">
            <h1 className="ui-title text-[15px] font-semibold tracking-tight">{title}</h1>
            {subtitle && <p className="ui-text-secondary text-xs">{subtitle}</p>}
          </div>
          {actions}
          <button onClick={closeMenu} className="ui-btn ui-text-secondary h-8 px-2 text-[11px] hover:text-main" aria-label={tr('Chiudi')}>
            <kbd className="font-mono">ESC</kbd>
            <X size={14} />
          </button>
        </header>
        {children}
      </div>
    </div>
  );
}
