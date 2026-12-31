-- Mappa sul tablet. Dopo una modifica: "restart nexo_mappa" nella console.
-- EN: map tablet. After a change run "restart nexo_mappa" in the server console.
Config = {}

-- Tasto di partenza; ognuno lo cambia in Impostazioni > Assegnazione tasti > FiveM. | EN: default key.
Config.Tasto = 'M'

-- Locali messi da noi, visibili in lobby, Full RP e Semi RP. Tipi: vedi web/mappa/tipi.ts.
-- EN: our own venues, shown in lobby and RP.
Config.Locali = {
    -- { t = 'locale', it = 'Cyber Bar', en = 'Cyber Bar', x = 334.6, y = -910.1 },
    -- { t = 'locale', it = 'Internet Coffee', en = 'Internet Coffee', x = 294.7, y = -964.4 },
    { t = 'ospedale', it = 'Ospedale Pillbox', en = 'Pillbox Hospital', x = 298.3, y = -584.5 },
}

-- Chi puo' creare zone di emergenza (solo in servizio): nome del lavoro in lavori.cfg = nome mostrato sulla mappa.
-- Se un giorno aggiungi altri corpi (BCSO, SASPA, USAF...) basta una riga con il nome del loro lavoro.
-- EN: jobs allowed to create emergency zones while on duty.
Config.Enti = {
    police = 'LSPD',
    medico = 'EMS',
}
Config.Zone = { massimo = 12, perPersona = 3, raggio = { 30, 600 }, minuti = { 5, 60 } }

-- Tablet in mano (non in auto ne' in acqua). | EN: hand-held tablet.
Config.Tablet = {
    modello = 'prop_cs_tablet',
    diz = 'amb@code_human_in_bus_passenger_idles@female@tablet@base', clip = 'base',
    osso = 60309, pos = { 0.03, 0.002, -0.0 }, rot = { 10.0, 160.0, 0.0 },
}
