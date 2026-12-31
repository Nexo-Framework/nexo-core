-- Regole del PvP. I permessi dei singoli giocatori si danno in gioco: F10 > Regole PvP.
-- Dopo una modifica, nella finestra del server: restart nexo_regole_pvp (nessuno viene scollegato).
-- EN: PvP rules. Per-player permissions are set in game: F10 > PvP rules. After a change: restart nexo_regole_pvp.

-- Modalita' in cui valgono. EN: modes where the rules apply.
Modalita = { 'arena', 'gungame', 'duello', 'gangwar', 'pvp', 'pvpsquadre' }

-- false = nel PvP tutti hanno il mirino, tranne quelli a cui lo togli in F10. true = nessuno, tranne chi scegli in F10. L'ottica dei fucili di precisione resta.
-- EN: false = everyone has a crosshair in PvP, except the players you turn it off for. true = nobody, except the players you pick. Sniper scopes stay.
SenzaMirino = false

-- Modalita' senza rinculo: sparando la visuale resta ferma. Per togliere una modalita' cancella il nome; { } = rinculo dappertutto.
-- La dispersione dei colpi (quanto si allargano) non cambia.
-- EN: modes without recoil: the view stays still while shooting. { } = recoil everywhere. Bullet spread does not change.
SenzaRinculo = { 'pvp' }

-- Cosa si confronta con il gioco di riferimento scelto in F10. false = non si guarda.
-- armi = danno, cadenza, rinculo, dispersione e caricatore; grafica = luci e colori (pacchetti grafici).
-- EN: what is compared with the reference game chosen in F10: weapon values, and lights and colours (graphics packs).
Controlla = { armi = true, grafica = true }

-- Correzione di FiveM per chi si muove a scatti (speed boost, strafe): gli altri lo vedono dove e' davvero.
-- EN: FiveM's fix for jerky movement (speed boost, strafe): others see the player where they really are.
CorrezioneScatti = true

-- Velocita' massima a piedi nel PvP, in metri al secondo: mentre si mira e in ogni altro momento. La corsa normale e' circa 7,2.
-- Chi la supera viene rallentato e il server scrive nella sua finestra la velocita' toccata. 0 = nessun limite.
-- EN: top speed on foot in PvP (m/s), while aiming and otherwise; normal sprint is about 7.2. Faster players are slowed and logged. 0 = off.
VelocitaMira = 5.5
VelocitaCorsa = 7.5

-- Niente scatto (MAIUSC) per questi millisecondi dopo una capriola o dopo una mira toccata per meno di MiraRapidaMs. 0 = spento.
-- EN: no sprint for this many ms after a combat roll, or after an aim tap shorter than MiraRapidaMs. 0 = off.
PausaScattoMs = 1000
MiraRapidaMs = 400

-- Armi di GTA controllate, oltre a quelle dell'Arena. EN: GTA weapons checked, besides the Arena ones.
Armi = {
    'WEAPON_PISTOL', 'WEAPON_COMBATPISTOL', 'WEAPON_APPISTOL', 'WEAPON_PISTOL50', 'WEAPON_HEAVYPISTOL', 'WEAPON_REVOLVER',
    'WEAPON_MICROSMG', 'WEAPON_SMG', 'WEAPON_ASSAULTSMG', 'WEAPON_COMBATPDW', 'WEAPON_ASSAULTRIFLE', 'WEAPON_CARBINERIFLE',
    'WEAPON_SPECIALCARBINE', 'WEAPON_BULLPUPRIFLE', 'WEAPON_PUMPSHOTGUN', 'WEAPON_ASSAULTSHOTGUN', 'WEAPON_COMBATMG',
    'WEAPON_MARKSMANRIFLE', 'WEAPON_SNIPERRIFLE', 'WEAPON_HEAVYSNIPER',
}
