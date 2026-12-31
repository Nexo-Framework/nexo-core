-- Mezzi di GTA con la livrea Nexo 6. disegno = texture in stream/nexo_livree.ytd; al_posto_di = texture del mezzo che viene coperta, nei suoi file del gioco.
-- Il file del gioco non cambia: la sostituzione la vede solo chi e' in una di queste modalita'. Dopo una modifica: restart nexo_livree.
-- EN: GTA vehicles wearing the Nexo 6 livery. The game's own texture is covered at runtime, only in these modes; no game file is changed or shipped.
Config = {}
Config.Modi = { drift = true, ipower = true, moto = true, motocross = true }
Config.Vernice = { 14, 22, 44 } -- colore delle parti senza livrea. EN: paint of the parts outside the livery.
Config.Mezzi = {
    { modello = 'bati2', disegno = 'bati2', al_posto_di = { 'bati_sign_1', 'bati_sign_2', 'bati_sign_3', 'bati_sign_4' } },
    { modello = 'sanchez', disegno = 'sanchez', al_posto_di = { 'sanchez_sign_1', 'sanchez_sign_2', 'sanchez_sign_3', 'sanchez_sign_4', 'sanchez_sign_5' } },
    { modello = 'massacro2', disegno = 'massacro2', al_posto_di = { 'massacro2_livery' } },
    { modello = 'jester2', disegno = 'jester2', al_posto_di = { 'jester2_liveries2' } },
    { modello = 'dominator2', disegno = 'dominator2', al_posto_di = { 'dominator2_livery' } },
    { modello = 'gauntlet2', disegno = 'gauntlet2', al_posto_di = { 'gauntlet2_livery' } },
    { modello = 'buffalo3', disegno = 'buffalo3', al_posto_di = { 'buffalo_livery' } },
}
