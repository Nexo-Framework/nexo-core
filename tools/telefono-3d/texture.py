# Texture originali del telefono: scocca, riflessi, schermo di gioco (vuoto) e schermo fisso per gli altri giocatori.
import io, struct, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont
OUT = sys.argv[1]
FONT = '/usr/share/fonts/opentype/inter/Inter-SemiBold.otf'

def head(w, h, mips, fourcc=None):
    fmt = struct.pack('<2I4s5I', 32, 4, fourcc, 0, 0, 0, 0, 0) if fourcc else struct.pack('<2I4s5I', 32, 0x41, b'\0' * 4, 32, 0xFF0000, 0xFF00, 0xFF, 0xFF000000)
    size = max(1, w // 4) * max(1, h // 4) * 8 if fourcc else w * 4
    flags = 0x1007 | (0x80000 if fourcc else 8) | (0x20000 if mips > 1 else 0)
    return b'DDS ' + struct.pack('<7I44x', 124, flags, h, w, size, 0, mips) + fmt + struct.pack('<5I', 0x1000 | (0x400008 if mips > 1 else 0), 0, 0, 0, 0)

def dxt1(img, name):
    img = img.convert('RGB'); w, h = img.size; data, n = b'', 0
    while min(w, h) >= 4:
        b = io.BytesIO(); img.resize((w, h), Image.LANCZOS).save(b, 'DDS', pixel_format='DXT1')
        raw = b.getvalue(); data += raw[128:]; n += 1
        assert len(raw) - 128 == w * h // 2, len(raw)
        w //= 2; h //= 2
    open(f'{OUT}/{name}.dds', 'wb').write(head(*img.size, n, b'DXT1') + data)

# --- scocca 1024x1024: a sinistra il retro (512x1024), a destra le tinte unite (vedi Program.cs: Swatch) ---
rng = np.random.default_rng(7)
y, x = np.mgrid[0:1024, 0:512]
shade = 1.10 - 0.22 * (y / 1024) + 0.05 * np.sin(x / 512 * 3.1)
grain = rng.normal(0, 1.3, (1024, 512))
back = np.stack([np.clip(c * shade + grain, 0, 255) for c in (34, 44, 58)], -1).astype(np.uint8)
im = Image.new('RGB', (1024, 1024)); im.paste(Image.fromarray(back), (0, 0))
d = ImageDraw.Draw(im)
f = ImageFont.truetype(FONT, 46)
word, gap = 'NEXO', 13
w = sum(d.textlength(c, font=f) for c in word) + gap * 3
px = 256 - w / 2
for c in word: d.text((px, 640), c, font=f, fill=(150, 168, 188)); px += d.textlength(c, font=f) + gap
SW = [(7, 8, 10), (104, 112, 122), (18, 22, 30), (4, 5, 9), (30, 44, 84), (235, 238, 242), (58, 64, 72), (0, 0, 0)]
for i, c in enumerate(SW): d.rectangle([512, i * 128, 1023, i * 128 + 127], fill=c)
dxt1(im, 'nexo_phone_body')
im.save(f'{OUT}/anteprima_scocca.png')
# riflessi: rosso = intensita', verde = lucidita'
sp = Image.new('RGB', (1024, 1024), (70, 90, 0)); d = ImageDraw.Draw(sp)
for i, c in enumerate([(210, 240, 0), (190, 150, 0), (150, 200, 0), (255, 255, 0), (255, 255, 0), (120, 120, 0), (170, 150, 0), (0, 0, 0)]): d.rectangle([512, i * 128, 1023, i * 128 + 127], fill=c)
dxt1(sp.resize((256, 256), Image.NEAREST), 'nexo_phone_spec')

# --- schermo del giocatore: ci disegna il gioco ---
open(f'{OUT}/script_rt_nexophone.dds', 'wb').write(head(1024, 2048, 1) + b'\x0d\x07\x05\xff' * (1024 * 2048))

# --- schermo fisso: blocco schermo, per i telefoni in mano agli altri ---
W, H = 512, 1024
y, x = np.mgrid[0:H, 0:W].astype(np.float32)
g = np.clip(1 - np.hypot((x - 380) / 420, (y - 260) / 620), 0, 1)[..., None]; k = np.clip(1 - np.hypot((x - 60) / 380, (y - 860) / 460), 0, 1)[..., None]
bg = np.array([7, 12, 24]) + g * np.array([20, 96, 150]) + k * np.array([92, 34, 130])
s = Image.fromarray(np.clip(bg, 0, 255).astype(np.uint8)); d = ImageDraw.Draw(s, 'RGBA')
d.text((W / 2, 235), '21:47', font=ImageFont.truetype(FONT, 118), fill=(255, 255, 255, 240), anchor='mm')
d.text((W / 2, 140), 'NEXO', font=ImageFont.truetype(FONT, 26), fill=(255, 255, 255, 180), anchor='mm')
for i in range(2):
    top = 640 + i * 112
    d.rounded_rectangle([34, top, W - 34, top + 94], 26, fill=(255, 255, 255, 38))
    d.rounded_rectangle([52, top + 21, 104, top + 73], 15, fill=((52, 211, 153, 255), (56, 189, 248, 255))[i])
    d.rounded_rectangle([122, top + 26, 290, top + 40], 7, fill=(255, 255, 255, 210)); d.rounded_rectangle([122, top + 54, 410, top + 66], 6, fill=(255, 255, 255, 110))
d.rounded_rectangle([W / 2 - 75, H - 26, W / 2 + 75, H - 19], 4, fill=(255, 255, 255, 200))
dxt1(s, 'nexo_phone_fisso'); s.save(f'{OUT}/anteprima_fisso.png')
