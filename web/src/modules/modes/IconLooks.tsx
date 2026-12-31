import { tr } from '../../lib/i18n';
import { ICON_LOOKS, ICON_SETS, setIconLook, setIconSet, useIconLook } from '../../store/modeIcon';
import { ModeIcon } from './ModeIcon';

/** I quattro stili fra cui scegliere, ognuno con l'icona della modalità data. */
export function IconLooks({ mode }: { mode: string }) {
  const { look, set } = useIconLook();
  return (
    <div>
    <div className="icon-sets" role="group" aria-label={tr('Disegni')}>
      {ICON_SETS.map((s) => <button key={s.id} aria-pressed={set === s.id} onClick={() => setIconSet(s.id)}>{tr('Disegni')} {s.name}</button>)}
    </div>
    <div className="icon-looks" role="group" aria-label={tr('Icone delle modalità')}>
      {ICON_LOOKS.map((l) => (
        <button key={l.id} className="mode-icon-host" aria-pressed={look === l.id} onClick={() => setIconLook(l.id)}>
          <ModeIcon mode={mode} size={40} look={l.id} live={look === l.id} />{l.name}
        </button>
      ))}
    </div>
    </div>
  );
}
