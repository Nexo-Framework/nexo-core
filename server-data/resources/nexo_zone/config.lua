-- Zone verdi: dentro non si picchia, non si spara e le armi non si estraggono. Dopo una modifica: "restart nexo_zone" nella console.
-- EN: safe zones, no punching, shooting or drawing weapons inside. After a change run "restart nexo_zone".
Config = {}

-- Modalita' in cui valgono. | EN: modes they apply to.
Config.Modi = { rpfull = true, rpsemi = true }

-- Ogni zona e' un rettangolo: centro, lungo (est-ovest) e largo (nord-sud) in metri, gradi di rotazione, altezza da basso a alto.
-- Le misure vengono dagli interni veri delle mappe, piu' qualche metro intorno. Per una zona nuova copia una riga; per toglierla metti -- davanti.
-- EN: each zone is a box: centre, length, width, rotation in degrees, bottom and top height. Copy a line to add one.
Config.Zone = {
    { nome = 'Ospedale Pillbox', en = 'Pillbox Hospital', x = 335.84, y = -580.62, lungo = 78.0, largo = 75.0, gradi = -20.0, basso = 25.0, alto = 82.0 },
    -- { nome = 'Internet Coffee', en = 'Internet Coffee', x = 297.30, y = -973.45, lungo = 20.8, largo = 26.1, gradi = 0.0, basso = 26.0, alto = 36.0 },
    -- { nome = 'Cyber Bar', en = 'Cyber Bar', x = 332.15, y = -920.50, lungo = 51.7, largo = 46.6, gradi = 0.0, basso = 25.0, alto = 38.0 },
}

-- Rettangolo verde sulla mappa. | EN: green area on the map.
Config.Mappa = true
