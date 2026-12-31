import { stackDef } from '../../lib/items';
import { tr } from '../../lib/i18n';
import { useHand } from '../../store/hand';
import { useUi } from '../../store/ui';
import { catClass, ItemIcon } from './parts';
import './inventory.css';

/** Full RP: che cosa si ha in mano e con quale tasto rimetterlo via. Il punto per darlo o prenderlo lo mostra Nexo Target. */
export function HandHint() {
  const { item, giving } = useHand();
  const menu = useUi((s) => s.menu);
  if (!item || menu) return null;
  return (
    <div className={`hand-hint ${catClass(item)}`}>
      <ItemIcon item={item} />
      <div><b>{stackDef(item).label}{item.count > 1 ? ` x${item.count}` : ''}</b><span>{giving ? tr('Lo stai porgendo: aspetta che lo prenda') : tr('In mano. Vai vicino a una persona per darlo')}</span></div>
      <span className="hand-key"><kbd>G</kbd>{tr("Metti nell'inventario")}</span>
    </div>
  );
}
