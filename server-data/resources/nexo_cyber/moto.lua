-- Le due moto da sala giochi della Cyber Bar: ognuna e' l'ingresso di una gara. Posizioni lette dalla mappa.
-- Guardando il cabinato: Mirage a sinistra (Moto Sprint), cross a destra (Moto Cross).
-- modo = modalita'; mostra = modello di una moto vera da esporre al suo posto ('' = resta quella della mappa); dietro = metri di arretramento (negativo = piu' avanti).
-- pedana = altezza della pedana del cabinato. ruote, misurate nei modelli: davanti/dietro = raggio, bordo = rialzo della pedana sotto la ruota dietro, alto = altezza di partenza.
-- EN: the bar's two arcade bikes, each one enters a race. mostra = real bike shown instead of the map prop ('' keeps the prop). Wheel sizes keep the tyres on the platform.
Moto = {
    { modo = 'moto', posto = vector3(335.104, -930.284, 28.376), direzione = 89.0, mostra = '', dietro = -0.06,
      pedana = 28.341, ruote = { davanti = 0.314, dietro = 0.332, bordo = 0.022, alto = 0.487 } },
    { modo = 'motocross', posto = vector3(335.126, -928.998, 28.376), direzione = 89.0, mostra = '', dietro = 0.03,
      pedana = 28.341, ruote = { davanti = 0.342, dietro = 0.331, bordo = 0.022, alto = 0.542 } },
}
