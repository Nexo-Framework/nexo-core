-- Misure prese dai modelli della mappa (metri). La facciata guarda a nord: per chi la guarda da fuori la sinistra e' a est (x piu' grande).
-- x = centro, z = centro, largo e alto = grandezza, y = quanto sporge. Dopo una modifica: "restart nexo_internetcafe".
-- EN: sign positions in metres; restart the resource after a change.
Config = {}
Config.Cartelli = {
    -- Banner grande, all'altezza delle finestre sopra l'ingresso. muro = dove finisce lo spessore, contro la facciata.
    { id = 'grande', x = 294.727, z = 32.625, largo = 6.00, alto = 1.50, y = -963.88, muro = -964.04, vede = 90.0 },
    -- Due cartelli sulle vetrine; dentro = il retro, visto dall'interno del locale.
    { id = 'gira', x = 296.825, z = 30.131, largo = 1.36, alto = 0.78, y = -964.335, muro = -964.375, dentro = -964.470, vede = 40.0 },
    { id = 'anelli', x = 292.675, z = 30.131, largo = 1.36, alto = 0.78, y = -964.335, muro = -964.375, dentro = -964.470, vede = 40.0 },
}
-- Adesivi "Free WiFi Inside" della mappa: due fuori e due dentro.
Config.Adesivo = 'moreo_free_wifi'
Config.Adesivi = { vector3(296.792, -964.356, 30.131), vector3(292.666, -964.356, 30.131), vector3(292.791, -964.447, 30.131), vector3(296.927, -964.418, 30.131) }
