-- Dopo una modifica: restart nexo_telefono
-- EN: after a change: restart nexo_telefono
Config = {}

-- Visuale di partenza: 'spalla' (dietro la spalla), 'occhi' (prima persona), 'classica' (di fronte, telefono al centro).
-- Ogni giocatore la cambia con il tasto V a telefono aperto, o con /telefono spalla | occhi | classica
-- EN: starting view: over the shoulder, first person, classic. Players change it with V while the phone is open
Config.Visuale = 'spalla'

-- Telefoni tra cui scegliere con /telefono modello <nome>. Il primo e' quello di partenza.
-- 'nexo' e' il modello di questo modulo: le app sono disegnate sul suo schermo e le dita ci passano davanti.
-- Gli altri sono oggetti di GTA V: non hanno uno schermo utilizzabile, quindi le app stanno in un pannello sopra il telefono.
-- Per aggiungere un tuo modello basta una riga, con la sua risorsa avviata.
-- Facoltativi: pos e rot (posizione in mano), alto e fronte ('x', '-x', 'y', '-y', 'z', '-z'),
-- larghezza e altezza (parte del modello coperta dallo schermo, 1.0 = tutta),
-- schermo (nome del render target: il modello deve contenere la texture script_rt_<nome>), altri (modello in mano agli altri giocatori).
-- EN: phones players can pick with /telefono modello <name>. The first is the default. 'nexo' has a real screen (render target),
-- the others are base game props with the apps on a panel in front of them.
Config.Telefoni = {
    { nome = 'nexo', modello = 'nexo_phone', altri = 'nexo_phone_altri', schermo = 'nexophone', fronte = '-y', alto = 'z', larghezza = 0.9227, altezza = 0.9599 },
    { nome = 'moderno',  modello = 'prop_npc_phone_02' },
    { nome = 'classico', modello = 'prop_npc_phone' },
    { nome = 'ifruit',   modello = 'prop_player_phone_01' },
    { nome = 'scuro',    modello = 'prop_player_phone_02' },
}

-- Il telefono si muove nella mano: il pollice va accanto al cursore senza coprirlo, tocca al clic e si mette da parte quando non serve.
-- Solo con i telefoni che hanno lo schermo vero. Corse massime in metri: su = fuori dalla mano (il pollice arriva piu' in basso),
-- giu = verso il palmo (tienilo piccolo, o il telefono ci entra dentro), lato = di fianco. gradi = quanto si gira
-- il telefono: meglio 0, girandolo si spostano anche i pulsanti sotto il cursore.
-- EN: the phone moves in the hand so the thumb follows the cursor without covering it, and taps on click. Travel in metres:
-- su = out of the hand, giu = towards the palm (keep it small or the phone clips into it), lato = sideways; gradi = phone
-- roll in degrees, best left at 0: turning it also moves the buttons under the cursor
Config.Pollice = { attivo = true, su = 0.026, giu = 0.004, lato = 0.005, gradi = 0.0 }

-- Si cammina e si guida con il telefono aperto | EN: walk and drive while the phone is open
Config.Cammina = true

-- Gli altri giocatori vedono il telefono in mano entro questi metri (0 = no) | EN: others see the phone within this range (0 = off)
Config.VistoDaAltri = 30.0

-- Modalita' in cui il telefono resta solo a schermo, es. { 'arena' } | EN: modes where the phone stays on screen only
Config.ModalitaEscluse = {}

-- Telecamere | EN: cameras
Config.Telecamera = {
    distanza = 0.46,         -- spalla: metri dal telefono | EN: shoulder: metres from the phone
    grandezzaSpalla = 0.66,  -- quanta altezza dello schermo occupa il telefono | EN: share of screen height the phone takes
    grandezzaOcchi = 0.60,
}
