import { useEffect, useState } from 'react';
import { PHONE_H, PHONE_W } from '../../lib/phonePose';
import { useUi } from '../../store/ui';
import Phone from './Phone';
import './phoneScreen.css';

/** Pagina #telefono: riempie lo schermo del modello 3D. A telefono chiuso resta nera, come uno schermo spento. */
export default function PhoneScreen() {
  const open = useUi((s) => s.menu === 'phone');
  const [scale, setScale] = useState('');
  useEffect(() => {
    const fit = () => setScale(`scale(${innerWidth / PHONE_W}, ${innerHeight / PHONE_H})`);
    fit();
    window.addEventListener('resize', fit);
    return () => window.removeEventListener('resize', fit);
  }, []);
  if (!open) return null;
  return <div data-pad-root className="fixed left-0 top-0 origin-top-left" style={{ width: PHONE_W, height: PHONE_H, transform: scale }}><Phone /></div>;
}
