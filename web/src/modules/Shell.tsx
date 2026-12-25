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

/** Cornice comune dei menu con focus: vetro, luce dall'alto, header con icona, ESC/✕ per chiudere. */
export function Shell({ title, subtitle, icon, actions, children, className = '' }: Props) {
  return (
    <div className="fixed inset-0 flex items-center justify-center bg-black/40">
      <div className={`glass menu-enter rounded-2xl p-5 font-sans text-slate-100 ${className}`}>
        <header className="mb-4 flex items-center gap-3">
          {icon && (
            <div className="flex h-10 w-10 items-center justify-center rounded-xl border border-white/10 bg-white/5 text-emerald-300 shadow-[0_0_15px_rgba(16,185,129,0.25)]">
              {icon}
            </div>
          )}
          <div className="flex-1">
            <h1 className="text-[15px] font-semibold tracking-tight">{title}</h1>
            {subtitle && <p className="text-xs text-slate-400">{subtitle}</p>}
          </div>
          {actions}
          <button
            onClick={closeMenu}
            className="flex h-8 items-center gap-1.5 rounded-lg border border-white/10 bg-white/5 px-2 text-[11px] text-slate-400 transition-colors hover:bg-white/10 hover:text-white"
            aria-label={tr('Chiudi')}
          >
            <kbd className="font-mono">ESC</kbd>
            <X size={14} />
          </button>
        </header>
        {children}
      </div>
    </div>
  );
}
