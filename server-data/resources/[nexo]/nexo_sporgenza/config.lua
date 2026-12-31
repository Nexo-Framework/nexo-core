-- Dopo una modifica: restart nexo_sporgenza
-- EN: after a change: restart nexo_sporgenza
Config = {}

-- Modalita' in cui ci si puo' sporgere. '*' = tutte: Config.Modalita = { '*' }
-- EN: modes where leaning works. '*' = all of them
Config.Modalita = { 'arena', 'pvp', 'pvpsquadre' }

-- Quale piega usare, tra quelle in Config.Pieghe. Per provarle in gioco: F8, sporgenza ampia
-- EN: which lean to use. To try one in game: F8, sporgenza ampia
Config.Piega = 'normale'
Config.Pieghe = {
    normale = { dizionario = 'weapons@misc@digi_scanner', sinistra = 'walk_additive_left', destra = 'walk_additive_right' },
    ampia   = { dizionario = 'weapons@pistol_1h@gang',    sinistra = 'walk_additive_left', destra = 'walk_additive_right' },
}

-- Velocita' con cui il corpo si piega e torna dritto (1-16) | EN: lean speed, in and out
Config.Entrata = 8.0
Config.Uscita = 5.0
-- Pausa minima tra una piega e l'altra, in millesimi di secondo | EN: shortest pause between two leans, ms
Config.PausaMs = 120

-- Passo di lato: chi si sporge esce davvero dall'angolo con testa e busto, cosi' gli altri lo vedono e lo colpiscono.
-- Al rilascio torna indietro. Mentre ci si muove con i tasti il passo non parte. metri = 0 lo spegne.
-- EN: side step: whoever leans really leaves the corner with head and chest, and steps back on release. 0 = off
Config.Passo = { metri = 0.5, maxMs = 700 }

-- Telecamera in terza persona mentre ci si sporge (in prima persona segue gia' la testa)
-- EN: third person camera while leaning
Config.Telecamera = {
    attiva = true,
    lato = 0.3,            -- metri di lato oltre il corpo; di piu' si vedrebbe dietro l'angolo restando nascosti | EN: metres beyond the body; more would let you see while hidden
    distanza = 1.7,
    altezza = 0.25,
    altezzaPerno = 0.55,
    campoVisivo = 55.0,
    sensibilita = 8.0,
    tenutaMiraMs = 250,    -- quanto resta ferma la mira dopo aver rilasciato il tasto | EN: aim hold after release
}

-- Il tasto sopra TAB entra ed esce dal riparo di GTA | EN: the key above TAB toggles GTA cover
Config.Riparo = {
    attivo = true,         -- false = Q resta anche il tasto riparo quando non si mira | EN: false = Q still takes cover when not aiming
    impulsoMs = 150,
    pausaMs = 120,
    tentativi = 3,
}
