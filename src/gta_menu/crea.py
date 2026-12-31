"""Aggiunge al menu di GTA (pause_menu_sp_content.gfx) quattro funzioni nostre, chiamate da NuiClient.Gta.cs.
Il file del gioco non viene ricompilato: si inserisce un solo blocco DoAction dopo quello che crea TIMELINE. Tutto il resto resta uguale, byte per byte.
Uso: py crea.py originale.gfx uscita.gfx   (originale: update.rpf / x64 / data / cdimages / scaleform_frontend.rpf)

NEXO_LINE(colonna, riga, da)  30 caratteri di una riga; riga -1 = "righe|pagina|livello", e 'da' e' l'opacita' del contenuto di GTA (0 o 100)
NEXO_GO(riga)                 sceglie una pagina nella colonna 0, come un clic
NEXO_SET(riga, valore)        cambia un'opzione della colonna 1, come fa la riga di GTA
NEXO_PRESS(riga)              preme una voce della colonna 1 (es. ripristina)
"""
import struct
import sys

def z(s): return s.encode('latin1') + b'\0'
def op(code, data=b''): return bytes([code]) + (struct.pack('<H', len(data)) + data if code >= 0x80 else b'')
def push(v):
    if isinstance(v, bool): return op(0x96, b'\x05' + bytes([v]))
    if isinstance(v, int): return op(0x96, b'\x07' + struct.pack('<i', v))
    return op(0x96, b'\x00' + z(v))

# Espressioni: ogni funzione restituisce i byte che lasciano il valore sulla pila.
def var(n): return push(n) + op(0x1C)
def get(o, *keys):
    for k in keys: o = o + (k if isinstance(k, bytes) else push(k)) + op(0x4E)
    return o
def call(o, name, *args): return b''.join(reversed(args)) + push(len(args)) + o + push(name) + op(0x52)
def array(*items): return b''.join(reversed(items)) + push(len(items)) + op(0x42)
def add(a, b): return a + b + op(0x47)
def sub(a, b): return a + b + op(0x0B)
def less(a, b): return a + b + op(0x48)
# Istruzioni
def local(n, v): return push(n) + v + op(0x3C)
def put(o, k, v): return o + (k if isinstance(k, bytes) else push(k)) + v + op(0x4F)
def do(v): return v + op(0x17)
def ret(v): return v + op(0x3E)
def when(cond, body): return cond + op(0x12) + op(0x9D, struct.pack('<h', len(body))) + body
def func(params, body): return op(0x9B, z('') + struct.pack('<H', len(params)) + b''.join(z(p) for p in params) + struct.pack('<H', len(body))) + body

this = var('this')
UP = get(var('com'), 'rockstargames', 'ui', 'game', 'GamePadConstants', 'DPADUP')
GAME = get(var('com'), 'rockstargames', 'ui', 'game', 'GameInterface')
def rows(col): return get(call(get(call(this, 'GET_COLUMN', col), 'model'), 'getCurrentView', push(0)), 'dataList')
free = do(call(this, 'restartInteractState'))
def shift(d): return do(call(this, 'MENU_SHIFT_DEPTH', push(d), push(False), push(False)))
def pick(row): return free + do(call(this, 'MENU_INTERACTION', UP, push(True), row)) + free
d = var('d')

LINE = func(['col', 'row', 'from'],
    local('d', rows(var('col')))
    + when(less(var('row'), push(0)),
        put(get(this, 'content'), '_alpha', var('from'))
        + ret(call(array(get(d, 'length'), get(this, 'menuState'), get(this, 'menuLevel')), 'join', push('|'))))
    + local('d', get(d, var('row')))
    # tipo | valore | scelta possibile (2 = da applicare) | id | menu | quanti | primo valore | valore scritto | nome
    + ret(call(call(array(get(d, push(3)), get(d, push(4)), get(d, push(5)), get(d, push(2)), get(d, push(1)), sub(get(d, 'length'), push(7)),
        get(d, push(7)), get(d, add(push(7), get(d, push(4)))), get(d, push(6))), 'join', push('|')), 'substr', var('from'), push(30))))
GO = func(['row'], free + when(less(push(1), get(this, 'menuLevel')), shift(-1)) + when(less(get(this, 'menuLevel'), push(1)), shift(1)) + pick(var('row')))
SET = func(['row', 'value'],
    local('d', get(rows(push(1)), var('row')))
    + put(d, push(4), var('value'))
    + do(call(GAME, 'call', push('SET_PAUSE_MENU_PREF'), get(GAME, 'PAUSE_TYPE'), get(d, push(2)), var('value'))))
PRESS = func(['row'], free + when(less(get(this, 'menuLevel'), push(1)), shift(1)) + free + when(less(get(this, 'menuLevel'), push(2)), shift(1)) + pick(var('row')) + shift(1))

CODE = b''.join(put(var('TIMELINE'), n, f) for n, f in (('NEXO_LINE', LINE), ('NEXO_GO', GO), ('NEXO_SET', SET), ('NEXO_PRESS', PRESS))) + b'\0'

def patch(src):
    if src[:3] != b'GFX' or struct.unpack_from('<I', src, 4)[0] != len(src): raise SystemExit('non è un GFX intero')
    if b'NEXO_LINE' in src: raise SystemExit('già modificato')
    i = 8 + (5 + 4 * (src[8] >> 3) + 7) // 8 + 4
    while i < len(src):
        head, = struct.unpack_from('<H', src, i)
        size, at = head & 63, i + 2
        if size == 63: size, at = struct.unpack_from('<I', src, at)[0], at + 4
        i = at + size
        if head >> 6 == 12 and b'PAUSE_MENU_SP_CONTENT\0' in src[at:i]: break
    else: raise SystemExit('blocco di TIMELINE non trovato')
    tag = struct.pack('<HI', 12 << 6 | 63, len(CODE)) + CODE
    out = src[:i] + tag + src[i:]
    return out[:4] + struct.pack('<I', len(out)) + out[8:], i, len(tag)

if __name__ == '__main__':
    out, at, size = patch(open(sys.argv[1], 'rb').read())
    open(sys.argv[2], 'wb').write(out)
    print('inseriti', size, 'byte a', hex(at), '- totale', len(out))
