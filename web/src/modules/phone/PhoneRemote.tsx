import { useEffect, useRef, useState } from 'react';
import { onNuiMessage, toMod } from '../../lib/nui';
import { phonePoint } from '../../lib/phonePose';

const STEADY = 8; // pixel: sotto, tra pressione e rilascio, e' un clic e vale il punto premuto
const EDGE = 0.04; // quanto fuori dal telefono vale ancora come bordo
interface Field { v: string; max: number; area: boolean }

/** Pagina principale quando lo schermo e' sul modello 3D: niente da mostrare, si passano mouse e tastiera al punto giusto. */
export function PhoneRemote() {
  const [field, setField] = useState<Field | null>(null);
  const input = useRef<HTMLTextAreaElement>(null);

  useEffect(() => onNuiMessage<{ field: Field | null }>('phoneField', (m) => setField(m.field ?? null)), []);
  useEffect(() => {
    const el = input.current;
    if (!el || !field) return;
    if (el.value !== field.v) el.value = field.v;
    if (document.activeElement !== el) { el.focus(); el.setSelectionRange(el.value.length, el.value.length); }
  }, [field]);

  useEffect(() => {
    let next = '';
    let frame = 0;
    let busy = false;
    let pressed = false;
    let held: { x: number; y: number; text: string } | null = null; // punto premuto, finche' il mouse non si sposta davvero
    const steady = (e: MouseEvent) => {
      if (held && Math.hypot(e.clientX - held.x, e.clientY - held.y) > STEADY) held = null;
      return held;
    };
    const at = (e: MouseEvent) => {
      const p = phonePoint(e.clientX, e.clientY);
      const inside = !!p && p.every((v) => v >= -EDGE && v <= 1 + EDGE);
      return { inside, text: p ? p.map((v) => Math.round(Math.min(1, Math.max(0, v)) * 10000)).join(';') : '' };
    };
    const send = (text: string) => toMod('telefono', 'mouse', text);
    // Un movimento per fotogramma, e il successivo parte quando il gioco ha ricevuto il precedente.
    const flush = () => {
      frame = 0;
      if (busy || !next) return;
      busy = true;
      const text = next;
      next = '';
      void send(text).then(() => { busy = false; if (next && !frame) frame = requestAnimationFrame(flush); });
    };
    const move = (e: MouseEvent) => {
      if (steady(e)) return;
      const p = at(e);
      if (!p.text || (!p.inside && !pressed)) return;
      next = `m;${p.text}`;
      if (!frame) frame = requestAnimationFrame(flush);
    };
    const down = (e: MouseEvent) => {
      const p = at(e);
      if (e.button !== 0) return;
      e.preventDefault(); // la casella nascosta tiene la tastiera: decide la pagina sul modello quando lasciarla
      if (!p.inside) return;
      next = '';
      pressed = true;
      held = { x: e.clientX, y: e.clientY, text: p.text };
      void send(`d;${p.text}`);
    };
    const up = (e: MouseEvent) => {
      if (e.button !== 0 || !pressed) return;
      pressed = false;
      next = '';
      const text = steady(e)?.text ?? at(e).text;
      held = null;
      void send(text ? `u;${text}` : 'u');
    };
    const wheel = (e: WheelEvent) => {
      const p = at(e);
      if (p.inside) void send(`w;${p.text};${e.deltaY > 0 ? -120 : 120}`);
    };
    window.addEventListener('mousemove', move);
    window.addEventListener('mousedown', down);
    window.addEventListener('mouseup', up);
    window.addEventListener('wheel', wheel, { passive: true });
    return () => {
      cancelAnimationFrame(frame);
      window.removeEventListener('mousemove', move);
      window.removeEventListener('mousedown', down);
      window.removeEventListener('mouseup', up);
      window.removeEventListener('wheel', wheel);
      if (pressed) void send('u');
    };
  }, []);

  return (
    <div className="pointer-events-auto fixed inset-0">
      {field && (
        <textarea
          ref={input}
          defaultValue={field.v}
          maxLength={field.max > 0 ? field.max : undefined}
          onInput={(e) => void toMod('telefono', 'testo', e.currentTarget.value.slice(0, 2000))}
          onKeyDown={(e) => {
            if (e.key !== 'Enter' || (field.area && e.shiftKey)) return;
            e.preventDefault();
            void toMod('telefono', 'invio');
          }}
          aria-hidden
          className="absolute left-0 top-0 h-px w-px resize-none opacity-0"
        />
      )}
    </div>
  );
}
