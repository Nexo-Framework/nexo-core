-- Minimappa rotonda: qui si accende e si spegne modalita' per modalita'.
-- true = si vede, false = non si vede nessuna minimappa, nemmeno quella di GTA; 'gta' = si vede quella normale di GTA (per esempio nelle gare).
-- Le modalita' che non sono in elenco (lobby compresa) valgono false. Poi, nella finestra del server: restart nexo_minimappa (nessuno viene scollegato).
-- EN: round minimap, on (true) or off (false) for each mode; then "restart nexo_minimappa" in the server window.
Modalita = {
    arena = true,          -- Arena PvP
    gungame = false,       -- Gungame
    duello = false,        -- Duello
    gangwar = true,        -- Gang War: compagni in verde, avversari in rosso, Ballas in arancione
    survival = true,       -- Zombie: compagni in verde, zombie in arancione (si spegne anche da F1)
    battleroyale = false,  -- meglio spenta: vedere tutti rovina la partita
    extraction = false,    -- meglio spenta, per lo stesso motivo
    rush = false,
    ipower = false,
    drift = false,
    moto = false,          -- Moto Sprint
    motocross = false,     -- Moto Cross
    sport = false,         -- il Calcio ha gia' il suo radar
}

-- Il radar: la linea fa un giro ogni "giro" secondi. Quando passa su un giocatore il suo puntino resta "visibile" secondi, fermo dov'era, poi sparisce.
-- EN: the sweep turns once every "giro" seconds; a player it touches shows for "visibile" seconds, frozen where he was.
Radar = { giro = 3.0, visibile = 1.0 }

-- Colori dei puntini.
Puntini = { avversario = '#ff3355', compagno = '#4dff9a', npc = '#ffb020' }

-- Cerchio in basso a sinistra, accanto a cuore e scudo. In pixel come l'HUD di Nexo: sinistra, fondo.
-- massimo = diametro in pixel, parte = quanto puo' occupare al massimo dell'altezza dello schermo.
Cerchio = { sinistra = 302, basso = 36, massimo = 225, parte = 0.20 }

-- Il tasto Z allontana la mappa (il cerchio resta uguale) e dopo "secondi" torna da sola; ognuno cambia il tasto in Impostazioni > Assegnazione tasti > FiveM.
-- normale e lontano = metri di terreno dal centro al bordo. Oltre 260 ai lati compare la mappa meno nitida.
-- EN: Z zooms the map out for "secondi" seconds; normale/lontano = metres from centre to edge.
Zoom = { normale = 120, lontano = 260, secondi = 2.0 }

-- Foto dall'alto in ui/foto: centro in coordinate del gioco e meta' lato in metri. Sono nitide e sfumano ai bordi.
Foto = {
    { file = 'grove', x = 100, y = -1760, meta = 640 },   -- le tre basi della Gang War
    { file = 'legion', x = 195, y = -934, meta = 485 },
    { file = 'sandy', x = 1735, y = 3420, meta = 640 },   -- Zombie
}
-- Sotto c'e' tutta la mappa, meno nitida: il cerchio e' sempre pieno, ovunque si vada. Le foto si rifanno con progetti/minimappa/foto.py.
-- EN: the whole map lies underneath at lower detail, so the circle never shows a cut edge.
Mondo = { file = 'mondo', x = 450, y = 1950, meta = 6100 }
