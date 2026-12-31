-- Regole dell'insegna Vinewood (ench_vinewood/regole.lua).
dofile('../../server-data/resources/[nexo]/ench_vinewood/regole.lua')
local n, bad = 0, 0
local function ok(c, che) n = n + 1; if not c then bad = bad + 1; print('NO   ' .. che) end end
ok(Regole.pulisci(Regole.base()), 'i valori di partenza sono validi')
local v = Regole.pulisci({ text = 'nexo <b>legacy', color = 'red', mode = 'boh', images = { 'arena', 'arena', '../x', 5 }, video = '', speed = 9999 })
ok(v.text == 'NEXO BLE' and v.color == '#FFFFFF' and v.mode == 'color' and #v.images == 1 and v.speed == 200, 'valori storti riportati nei limiti')
ok(not Regole.pulisci({ text = '   ' }) and Regole.pulisci({ text = '' }, true), 'testo vuoto solo in anteprima')
ok(not Regole.pulisci({ text = 'A', mode = 'images', images = {} }), 'immagini: ne serve una')
for _, x in ipairs({ 'http://a/b.mp4', '../b.mp4', 'a.exe', 'https://a/"onerror', 'a..mp4', 5 }) do ok(not Regole.pulisci({ text = 'A', mode = 'video', video = x }), 'video rifiutato: ' .. x) end
ok(Regole.pulisci({ text = 'A', mode = 'video', video = 'https://a/b.mp4' }) and Regole.pulisci({ text = 'A', mode = 'video', video = 'promo.webm' }), 'video accettati')
ok(not Regole.pulisci(nil) and not Regole.pulisci('x'), 'dati di tipo sbagliato')
print(('insegna: %d/%d prove'):format(n - bad, n))
os.exit(bad == 0)
