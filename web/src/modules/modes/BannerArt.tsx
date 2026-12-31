import { useEffect, useState } from 'react';
import { isEnvBrowser } from '../../lib/nui';

/** Disegno neon di riserva per il banner di una modalità: uno sfondo per genere, più l'icona in grande. */
type Scene = 'city' | 'target' | 'road' | 'ruins' | 'pitch';

const SCENES: Record<string, Scene> = {
  lobby: 'city', rpfull: 'city', rpsemi: 'city', gangwar: 'city', supereroi: 'city', rush: 'city', extraction: 'ruins',
  arena: 'target', pvp: 'target', pvpsquadre: 'target', aimlab: 'target', gungame: 'target', duello: 'target',
  drift: 'road', ipower: 'road', moto: 'road', motocross: 'ruins',
  battleroyale: 'ruins', survival: 'ruins',
  sport: 'pitch', gta1: 'city',
};

/** Ogni modalità con lo stesso sfondo lo vede da un punto diverso. */
const SHIFT: Record<string, number> = { rpfull: -70, rpsemi: -140, gangwar: -210, gungame: 60, duello: -60, ipower: 40, pvp: 110, pvpsquadre: -45, survival: -90, supereroi: 30 };

const BUILDINGS = [
  [0, 46], [34, 78], [62, 58], [98, 96], [126, 66], [168, 84], [196, 50], [236, 104], [262, 72], [300, 90], [334, 56], [370, 80],
  [398, 100], [432, 62], [470, 88], [500, 54], [538, 94], [566, 70], [604, 82], [640, 60],
];

function SceneShapes({ scene }: { scene: Scene }) {
  switch (scene) {
    case 'city':
      return (
        <>
          <circle cx="330" cy="70" r="46" fill="currentColor" opacity="0.22" />
          {BUILDINGS.map(([x, h], i) => (
            <g key={x}>
              <rect x={x} y={140 - h} width="32" height={h} fill="#0a0f1a" stroke="currentColor" strokeOpacity="0.55" />
              {[0, 1, 2, 3].map((r) => (r * 14 + 16 < h ? <rect key={r} x={x + 6 + ((i + r) % 2) * 11} y={148 - h + r * 14} width="8" height="4" fill="currentColor" opacity="0.6" /> : null))}
            </g>
          ))}
        </>
      );
    case 'target':
      return (
        <g fill="none" stroke="currentColor">
          {[22, 44, 70, 100, 134].map((r, i) => (
            <circle key={r} cx="290" cy="62" r={r} strokeWidth={i % 2 ? 1 : 2.5} strokeDasharray={i % 2 ? '10 7' : undefined} opacity={0.75 - i * 0.12} />
          ))}
          <path d="M290 -40V44M290 80V170M130 62H272M308 62H480" opacity="0.6" strokeWidth="1.5" />
        </g>
      );
    case 'road':
      return (
        <g fill="none" stroke="currentColor">
          {[-7, -5, -3, -1, 1, 3, 5, 7].map((k) => (
            <path key={k} d={`M${240 + k * 9} 52L${240 + k * 80} 140`} opacity="0.5" />
          ))}
          {[52, 58, 68, 84, 108].map((y) => (
            <path key={y} d={`M-40 ${y}H700`} opacity={0.2 + y / 180} />
          ))}
          <path d="M-40 30H150L172 18H330M360 34H700" strokeWidth="3" opacity="0.75" />
          <path d="M-40 14H90M210 6H480" strokeWidth="1.5" opacity="0.5" />
        </g>
      );
    case 'ruins':
      return (
        <>
          <circle cx="360" cy="52" r="34" fill="currentColor" opacity="0.35" />
          <path d="M-200 140L-120 62L-60 104L20 40L90 98L150 70L230 118L310 58L390 110L470 50L560 104L640 66L760 140Z" fill="#131722" stroke="currentColor" strokeOpacity="0.5" />
          <path d="M-200 140L-90 100L0 122L110 88L200 126L320 96L430 128L540 92L760 140Z" fill="#070a11" stroke="currentColor" strokeOpacity="0.75" />
        </>
      );
    case 'pitch':
      return (
        <g fill="none" stroke="currentColor" strokeWidth="2" opacity="0.7">
          <path d="M-20 140L70 30H410L500 140M240 30V140" />
          <ellipse cx="240" cy="78" rx="62" ry="22" />
          <path d="M26 84H92L112 54H50M454 84H388L368 54H430" />
        </g>
      );
  }
}

export function BannerArt({ code }: { code: string }) {
  return (
      <svg className="hub-art" viewBox="0 0 480 140" preserveAspectRatio="xMidYMid slice" aria-hidden>
        <g transform={`translate(${SHIFT[code] ?? 0} 0)`}>
          <SceneShapes scene={SCENES[code] ?? 'city'} />
        </g>
      </svg>
  );
}

const exists = (url: string): Promise<boolean> =>
  new Promise((resolve) => {
    const img = new Image();
    img.onload = () => resolve(true);
    img.onerror = () => resolve(false);
    img.src = url;
  });

async function findBanner(code: string): Promise<string | null> {
  for (const ext of ['jpg', 'webp', 'png']) {
    const url = isEnvBrowser() ? `./banners/${code}.${ext}` : `../data/banners/${code}.${ext}`;
    if (await exists(url)) return url;
  }
  return null;
}

/** Cercate una volta sola: aprire il selettore o cambiare filtro non ripete la ricerca. */
const banners = new Map<string, Promise<string | null>>();

/** Immagine scelta dal proprietario in data/banners/<codice>; senza file resta visibile BannerArt. */
export function BannerPhoto({ code }: { code: string }) {
  const [url, setUrl] = useState<string | null>(null);
  useEffect(() => {
    let alive = true;
    if (!banners.has(code)) banners.set(code, findBanner(code));
    void banners.get(code)?.then((u) => alive && setUrl(u));
    return () => {
      alive = false;
    };
  }, [code]);
  return url ? <span className="hub-photo" style={{ backgroundImage: `url("${url}")` }} /> : null;
}
