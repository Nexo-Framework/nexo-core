# Disegna le immagini di Nexo Target: la gemma 3D in 30 fotogrammi (corpo da colorare + riflessi bianchi) e l'anello.
# Uso: python gemma.py <cartella img di nexo_target>. Servono numpy e Pillow.
import sys
import numpy as np
from PIL import Image

OUT, N, SS, FRAMES, LATI = sys.argv[1], 72, 5, 30, 6
M = N * SS
yy, xx = np.mgrid[0:M, 0:M]
X, Y = (xx + .5) / M * 2 - 1, 1 - (yy + .5) / M * 2
norm = lambda v: v / np.linalg.norm(v)
LUCE, OCCHIO = norm(np.array([-.55, .75, .6])), np.array([0, 0, 1.])
ALTO, RAGGIO, INCL = .74, .56, np.radians(20)
TILT = np.array([[1, 0, 0], [0, np.cos(INCL), -np.sin(INCL)], [0, np.sin(INCL), np.cos(INCL)]])

def salva(v, a, nome):
    """v = luminosita', a = opacita', riportate alla misura finale con la media pesata."""
    r = lambda m: m.reshape(N, SS, N, SS).mean((1, 3))
    A = r(a); V = r(v * a) / np.maximum(A, 1e-6)
    im = np.dstack([V, V, V, A]).clip(0, 1) * 255
    Image.fromarray(im.astype('uint8'), 'RGBA').save(f'{OUT}/{nome}.png', optimize=True)

def lato(p, q):
    return (q[0] - p[0]) * (Y - p[1]) - (q[1] - p[1]) * (X - p[0])

for f in range(FRAMES):
    giro = 2 * np.pi / LATI * f / FRAMES
    eq = [TILT @ np.array([RAGGIO * np.sin(giro + 2 * np.pi * k / LATI), 0, RAGGIO * np.cos(giro + 2 * np.pi * k / LATI)]) for k in range(LATI)]
    su, giu = TILT @ np.array([0, ALTO, 0]), TILT @ np.array([0, -ALTO, 0])
    v, dentro, bianco = np.zeros((M, M)), np.zeros((M, M), bool), np.zeros((M, M))
    for k in range(LATI):
        a, b = eq[k], eq[(k + 1) % LATI]
        for t in ([su, a, b], [giu, b, a]):
            n = norm(np.cross(t[1] - t[0], t[2] - t[0]))
            if n[2] <= 0: continue
            e = [lato(t[i], t[(i + 1) % 3]) / np.linalg.norm((t[(i + 1) % 3] - t[i])[:2]) for i in range(3)]
            m = (e[0] >= 0) & (e[1] >= 0) & (e[2] >= 0)
            diff = max(0, n @ LUCE); spec = max(0, n @ norm(LUCE + OCCHIO)) ** 14
            v[m] = (.30 + .70 * diff + .10 * (Y[m] + 1) / 2)
            bordo = np.minimum(np.minimum(e[0], e[1]), e[2])
            bianco[m] = np.maximum(.75 * spec, .55 * np.exp(-(bordo[m] / .022) ** 2) * (.35 + diff))
            dentro |= m
    # alone colorato e contorno scuro: si legge su chiaro e su scuro
    d = np.sqrt((X / .62) ** 2 + (Y / .80) ** 2)
    alone = np.clip(1.28 - d, 0, 1) ** 2 * .9
    scuro = np.zeros_like(dentro); s = int(.035 * M / 2)
    for dx, dy in ((s, 0), (-s, 0), (0, s), (0, -s), (s, s), (s, -s), (-s, s), (-s, -s)): scuro |= np.roll(dentro, (dy, dx), (0, 1))
    salva(np.where(dentro, v.clip(0, 1), np.where(scuro, .06, 1.)), np.where(dentro, 1., np.where(scuro, .75, alone)), f'gemma_{f}')
    salva(np.ones((M, M)), np.where(dentro, bianco, 0), f'luce_{f}')

r = np.hypot(X, Y)
nucleo = np.clip((.045 - abs(r - .84)) / .02 + .5, 0, 1)
salva(np.ones((M, M)), np.maximum(nucleo, .4 * np.exp(-((r - .84) / .09) ** 2) * (r < .99)), 'anello')
