import { tr } from './i18n';
import type { ZombiePart } from './zombieRules';
import type { GearId } from './gearbox';
import { DRIFT_KEYS, DRIFT_RESET, GEAR_KEYS, IPOWER_DIAL, IPOWER_EMP, IPOWER_KEYS, IPOWER_NOS, IPOWER_RESET, RESET_KEY, RIDE_KEYS, type DualKey } from './keys';

/** Una pagina della guida: righe da leggere e, se servono, i comandi con tasto e pulsante. */
export interface ModePage { id: string; title: string; intro: string; steps?: string[]; keys?: DualKey[]; tip?: string; /** scelta, posto e grandezza dei tachimetri del Drift */ dials?: boolean; /** pulsanti del cambio: automatico, manuale, frizione */ gears?: GearId; /** effetto del NOS nel Drift */ nos?: boolean; /** effetti delle uccisioni nella Gang War */ kills?: boolean; /** impostazioni degli Zombie */ zombie?: ZombiePart }
export interface ModeGuideData { title: string; subtitle: string; pages: ModePage[] }

/**
 * Guide di una sola modalità: quando si è lì, F1 mostra solo questa. Per aggiungerne un'altra basta una voce con l'id della modalità.
 * I tasti arrivano da keys.ts, cosi' la guida e il menu di pausa dicono sempre la stessa cosa.
 */
export const MODE_GUIDES: Record<string, ModeGuideData> = {
  drift: {
    title: 'Drift',
    subtitle: tr('Cambio manuale, tachimetri e NOS'),
    pages: [
      {
        id: 'cambio', title: tr('Cambio marce'),
        intro: tr('Le auto partono in automatico. In manuale frizione, marce e motore sono simulati come in un\'auto vera.'),
        gears: 'drift',
        keys: DRIFT_KEYS.filter((_, i) => i !== 1),
        steps: [
          tr('Per passare al manuale premi U, o tieni premuto B sul pad per mezzo secondo.'),
          tr('Si parte in folle (N). Tira la frizione, metti la prima, dai gas e lascia la frizione piano.'),
          tr('Se ti fermi con una marcia dentro senza frizione il motore si spegne. Per riaccenderlo tira la frizione e dai gas.'),
          tr('La retromarcia (R) sta sotto la folle e si mette solo quasi da fermi: poi si va indietro con il gas.'),
          tr('Colpo di frizione: in curva tieni il gas, tira la frizione un attimo e lasciala di colpo. Le ruote dietro pattinano e la coda parte.'),
          tr('Frizione: no = le marce le cambi sempre tu, ma senza premere niente altro. L\'auto parte in prima, il motore non si spegne e LT, o il pedale del volante, frena.'),
          tr('Per cambiare auto scrivi in chat /auto massacro2, dominator2, gauntlet2 o buffalo3: sono le auto da gara.'),
        ],
        tip: tr('Sul pad in manuale LB è la marcia giù, quindi il NOS passa su A.'),
      },
      {
        id: 'tachimetri', title: tr('Tachimetri'),
        intro: tr('Scegli il tachimetro e mettilo dove vuoi: ognuno ha il suo posto e la sua grandezza, e il gioco li ricorda.'),
        dials: true,
        keys: [DRIFT_KEYS[1]],
        steps: [
          tr('Premi J, o tieni premuta la freccia su del pad, per passare al prossimo.'),
        ],
        tip: tr('Nei primi quattro sotto ci sono punti, angolo, NOS, temperatura delle gomme e quanto premi frizione, freno e gas.'),
      },
      {
        id: 'nos', title: tr('Effetti NOS'),
        intro: tr('Scegli cosa esce dagli scarichi quando usi il NOS. Ogni effetto ha la sua grandezza e il suo colore, e il gioco li ricorda.'),
        nos: true,
        tip: tr('La prova si vede solo se sei alla guida.'),
      },
      {
        id: 'comandi', title: tr('Tutti i comandi'),
        intro: tr('Tasti di fabbrica, per tastiera e per pad.'),
        keys: [...RIDE_KEYS, { label: 'NOS', keys: ['SHIFT'], pad: ['LB'], hold: true, padHold: true }, ...DRIFT_KEYS, DRIFT_RESET],
      },
    ],
  },
  ipower: {
    title: 'iPower',
    subtitle: tr('Sfide, energia, cambio manuale, tachimetri e NOS'),
    pages: [
      {
        id: 'sfide', title: tr('Le sfide'),
        intro: tr('Entri e hai già un\'auto. Con F6 scegli la sfida: se non aspetta nessuno parti subito contro i bot.'),
        steps: [
          tr('Duello a round: fino in fondo alla pista e ritorno, vince chi arriva a 2 manche.'),
          tr('Inseguimento: uno scappa e l\'altro deve stargli addosso per 3 secondi, poi ci si scambia.'),
          tr('Demolizione: sperona gli altri e resta nel cerchio, vince l\'ultima auto in piedi.'),
          tr('Gara a RB Ring: due giri del circuito passando nei cancelli al neon, da 2 a 8 auto. Da soli corri contro tre bot.'),
        ],
        keys: [IPOWER_RESET],
      },
      {
        id: 'energia', title: tr('Energia ed EMP'),
        intro: tr('L\'energia si carica sopra i 110 km/h o derapando. La barra è in basso a destra.'),
        steps: [
          tr('Da metà barra puoi lanciare l\'impulso EMP: chi è entro 25 metri resta col motore spento per 3 secondi.'),
          tr('A barra piena parte l\'Overcharge: per 10 secondi il motore spinge il 45% in più.'),
        ],
      },
      {
        id: 'cambio', title: tr('Cambio marce'),
        intro: tr('Le auto partono in automatico. In manuale cambi tu, con la frizione o senza.'),
        gears: 'ipower',
        keys: IPOWER_KEYS,
        steps: [
          tr('Gli stessi pulsanti sono nel menu F6. Il gioco ricorda la scelta.'),
          tr('Senza frizione cambi solo con marcia su e marcia giù: l\'auto parte già in prima e il motore non si spegne.'),
          tr('Senza frizione LT, o il pedale del volante che gli hai dato, resta il freno.'),
          tr('Con la frizione tirala per cambiare e lasciala piano per partire, come nel Drift.'),
        ],
      },
      {
        id: 'tachimetri', title: tr('Tachimetri'),
        intro: tr('Gli stessi del Drift: quello che scegli qui, con posto e grandezza, vale in tutte e due le modalità.'),
        dials: true,
        keys: [IPOWER_DIAL],
      },
      {
        id: 'nos', title: 'NOS',
        intro: tr('Il NOS spinge finché lo tieni premuto. Si ricarica guidando, di più in derapata, ed è pieno a ogni partenza.'),
        nos: true,
        keys: [IPOWER_NOS],
        steps: [
          tr('Non parte in griglia, col motore spento da un EMP, in folle o in retromarcia.'),
          tr('I bot non lo usano.'),
        ],
        tip: tr('Effetto, grandezza e colore sono gli stessi del Drift. La prova si vede solo se sei alla guida.'),
      },
      {
        id: 'comandi', title: tr('Tutti i comandi'),
        intro: tr('Tasti di fabbrica, per tastiera e per pad.'),
        keys: [...RIDE_KEYS, IPOWER_NOS, IPOWER_EMP, IPOWER_DIAL, ...IPOWER_KEYS, IPOWER_RESET],
      },
    ],
  },
  gangwar: {
    title: 'Gang War',
    subtitle: tr('Gang, uomini, auto, armi ed effetti'),
    pages: [
      {
        id: 'partita', title: tr('Come si gioca'),
        intro: tr('Viola, Verdi e Rossi: vince la gang che arriva prima a 300 punti.'),
        steps: [
          tr('Appena entri scegli la gang; con F6 la cambi quando vuoi. I Viola stanno a Grove Street, i Verdi a Chamberlain Hills, i Rossi a Rancho.'),
          tr('Dieci uomini armati difendono ogni zona. Se ti vedono ti corrono addosso, anche fuori dal cerchio. Il radar mostra i nemici in arancione.'),
          tr('Quando li hai eliminati tutti, resta 20 secondi nella zona senza avversari per conquistarla. Le zone prese agli altri danno punti da sole.'),
          tr('Ogni giocatore eliminato dà 2 punti, ogni uomo delle altre gang ne dà 1.'),
          tr('Dopo tre minuti, se non c\'è nessun nemico vicino, la gang si riprende la sua zona.'),
          tr('Quando muori la cam ti mostra chi ti ha eliminato, con che arma e da che distanza.'),
        ],
      },
      {
        id: 'uomini', title: tr('Uomini e auto'),
        intro: tr('Tre uomini della tua gang vengono con te dappertutto.'),
        steps: [
          tr('Ti seguono a piedi, salgono nella tua auto, sparano dal finestrino e scendono con te.'),
          tr('Attaccano da soli i nemici che vedono. Chi eliminano conta per te.'),
          tr('Se cadono ne arrivano altri dopo un minuto nella tua zona, oppure quando ricompari.'),
          tr('Alla base ci sono tre auto della tua gang: presa una, dopo 30 secondi ne arriva un\'altra. Puoi anche chiamarne una con F3, app Auto.'),
          tr('Se siete più di 8 in partita gli uomini sono due a testa, oltre i 12 uno.'),
        ],
      },
      {
        id: 'armi', title: tr('Armi'),
        intro: tr('Hai tutte le armi, divise per tipo.'),
        keys: [{ label: tr('Ruota delle armi'), keys: ['TAB'], pad: ['LB'], hold: true, padHold: true }],
        steps: [
          tr('Tieni premuto TAB, punta un tipo col mouse e gira la rotella per cambiare arma. Lascia TAB per prenderla.'),
          tr('Dal pad: punta con la levetta destra e cambia con le frecce a sinistra e a destra.'),
          tr('Le armi dello stesso tipo usano le stesse munizioni. Granate e razzi sono pochi: tornano pieni quando ricompari.'),
        ],
      },
      {
        id: 'uccisioni', title: tr('Effetti uccisioni'),
        intro: tr('Scegli cosa succede al corpo di chi elimini. Lo vedono tutti quelli vicini.'),
        kills: true,
      },
    ],
  },
  survival: {
    title: 'Zombie',
    subtitle: tr('Ondate, personaggi, boss, radar e impostazioni'),
    pages: [
      {
        id: 'partita', title: tr('Come si gioca'),
        intro: tr('Resistete alle ondate tutti insieme. Fra compagni non ci si ferisce.'),
        steps: [
          tr('La prima ondata è di zombie semplici. Dalla seconda arrivano personaggi diversi, mescolati fra loro.'),
          tr('Finiti gli zombie arriva la Tarantula. Quando cade, l\'ondata è superata e dopo 10 secondi ne parte un\'altra.'),
          tr('Se cadi rientri all\'ondata dopo. Se cadete tutti si ricomincia dalla prima.'),
          tr('A ogni ondata tornano piene vita, giubbotto e munizioni, e le armi migliorano alla 3, alla 5, alla 8 e alla 12.'),
        ],
        tip: tr('Le impostazioni valgono per tutti e restano salvate. Le cambia solo chi gestisce il server.'),
      },
      {
        id: 'personaggi', title: tr('Personaggi'),
        intro: tr('Quattro categorie, dalla più debole alla più forte. Scegli quanti ne arrivano e quanto sono forti.'),
        zombie: 'tipi',
      },
      {
        id: 'ondate', title: tr('Ondate'),
        intro: tr('Quanti zombie arrivano e quando tocca ai soli Armadillo. La prima ondata resta sempre com\'è.'),
        zombie: 'ondate',
      },
      {
        id: 'boss', title: tr('Boss Tarantula'),
        intro: tr('Chiude ogni ondata. Da lontano accelera, da vicino salta addosso.'),
        zombie: 'boss',
      },
      {
        id: 'radar', title: tr('Radar e zombie persi'),
        intro: tr('Gli zombie sono i puntini arancioni sulla minimappa. Quelli lontani restano sul bordo, dalla parte giusta.'),
        zombie: 'radar',
        steps: [
          tr('Il puntino compare quando la linea del radar ci passa sopra. Con Z la mappa si allontana per due secondi.'),
          tr('Uno zombie bloccato, che gira a vuoto o caduto sotto la mappa torna vicino a voi da solo, con la vita che aveva.'),
        ],
      },
      {
        id: 'armi', title: tr('Armi'),
        intro: tr('Le stesse per tutti, più forti andando avanti.'),
        keys: [{ label: tr('Ruota delle armi'), keys: ['TAB'], pad: ['LB'], hold: true, padHold: true }],
        steps: [
          tr('Il Taiko Hammer è l\'arma da mischia: non finisce mai i colpi.'),
          tr('Il Death Eater è il fucile a pompa: usalo da vicino, contro i più resistenti.'),
          tr('Dall\'ondata 5 c\'è la mitraglietta, dalla 8 il fucile d\'assalto, dalla 12 la carabina.'),
        ],
      },
    ],
  },
  moto: {
    title: 'Moto Sprint',
    subtitle: tr('Gare in moto: scelta della moto, marce, freni e piste'),
    pages: [
      {
        id: 'marce', title: tr('Cambio marce'),
        intro: tr('Tutte le moto hanno 6 marce. Puoi lasciarle cambiare da sole o cambiarle tu.'),
        gears: 'moto',
        keys: GEAR_KEYS,
        steps: [
          tr('Per passare da automatico a manuale premi U, o tieni premuto B sul pad per mezzo secondo. Allo stesso modo torni in automatico.'),
          tr('Il gioco ricorda la scelta anche quando rientri.'),
          tr('Sul cruscotto N vuol dire folle: da fermi si parte da lì. Il pedale a sinistra si muove a ogni cambiata.'),
          tr('Per cambiare tira la frizione, scegli la marcia e lasciala. Dal pad: tira LT, premi RB per salire o LB per scendere, poi lascia LT.'),
          tr('Ogni moto ha le sue marce e i suoi giri. Al limitatore le luci lampeggiano e il motore smette di spingere: è ora di salire.'),
          tr('Se scali troppo presto la marcia non entra e senti un suono di errore.'),
          tr('Frizione: no = le marce le cambi sempre tu, ma senza premere niente altro. La moto parte in prima, il motore non si spegne e LT, o il pedale del volante, frena con tutte e due le ruote.'),
        ],
        tip: tr('Il cambio manuale funziona solo sulle moto di Moto Sprint.'),
      },
      {
        id: 'frizione', title: tr('Frizione e impennata'),
        intro: tr('La frizione stacca il motore dalla ruota. Serve per partire, per cambiare marcia e per fermarsi senza spegnere la moto.'),
        keys: [GEAR_KEYS[3], GEAR_KEYS[5], GEAR_KEYS[4]],
        steps: [
          tr('Partenza: tira la frizione, metti la prima, dai un po\' di gas e lascia la frizione piano.'),
          tr('Se la lasci di colpo senza gas, o ti fermi con una marcia dentro, il motore si spegne.'),
          tr('Per riaccenderlo tira la frizione e dai gas per un attimo.'),
          tr('Sul pad frizione, freni e gas sentono quanto premi. Leve e pedali sul cruscotto si muovono con te.'),
          tr('Impennata con la frizione: in manuale tieni la frizione, apri il gas per far salire i giri, poi lascia la frizione di colpo.'),
          tr('Impennata col peso: apri il gas e tira indietro, CTRL sinistro da tastiera o levetta sinistra indietro sul pad.'),
          tr('Per far scendere la ruota chiudi il gas o tocca il freno dietro.'),
          tr('Se la moto si alza troppo il gas si riduce da solo.'),
        ],
      },
      {
        id: 'freni', title: tr('Due freni'),
        intro: tr('In manuale ogni ruota ha il suo freno, come su una moto vera.'),
        keys: [GEAR_KEYS[4], GEAR_KEYS[5]],
        steps: [
          tr('Il freno davanti è quello che ferma la moto: frena più del doppio, abbassa il muso e a fondo può alzare la ruota dietro.'),
          tr('In piega il freno davanti tiene meno: frena prima della curva, con la moto dritta.'),
          tr('Il freno dietro frena poco e serve a correggere. Premuto a fondo blocca la ruota e la moto scoda.'),
          tr('Per fermarti forte usa tutti e due: tanto davanti e un filo dietro.'),
        ],
        tip: tr('Sul pad la levetta va su o giù, quindi si usa un freno alla volta. In automatico il freno normale agisce su tutte e due le ruote.'),
      },
      {
        id: 'moto', title: tr('Le moto'),
        intro: tr('Scegli la moto nello stesso menu della pista. Il gioco ricorda l\'ultima che hai preso.'),
        steps: [
          tr('Moto Mirage: equilibrata, 300 km/h.'),
          tr('Nexo N6 Pista: la più precisa e quella che frena meglio, 306 km/h.'),
          tr('Nexo N6 Strada: marce corte, pronta e facile da impennare, 290 km/h.'),
          tr('Nexo N6 Agile: 600 leggera e agile, va tenuta alta di giri, 270 km/h.'),
          tr('Nexo N6 Turbo: la più potente, 330 km/h, ma in curva pesa.'),
        ],
        tip: tr('Cambi moto con F6 prima della partenza o dopo l\'arrivo. In gara resta quella con cui sei partito.'),
      },
      {
        id: 'comandi', title: tr('Tutti i comandi'),
        intro: tr('Tasti di fabbrica, per tastiera e per pad.'),
        keys: [...RIDE_KEYS, ...GEAR_KEYS, RESET_KEY],
        tip: tr('Sul pad in manuale LT diventa la frizione e RB la marcia su: i due freni passano sulla levetta destra, giù dietro e su davanti. Di lato la levetta muove ancora la telecamera. Nomi dei pulsanti Xbox. Su PlayStation: A è Croce, B è Cerchio, X è Quadrato, LB è L1, RB è R1, LT è L2, RT è R2.'),
      },
      {
        id: 'piste', title: tr('Piste'),
        intro: tr('Le piste sono quattro. La scegli appena entri e la cambi con F6 finché la gara non parte.'),
        steps: [
          tr('Osservatorio: curve veloci sulle colline di Vinewood, 3 giri.'),
          tr('Ponte: autostrada costiera e ponte di Cassidy Creek fino a Paleto Bay, 1 giro.'),
          tr('Calafia: dalla Route 68 al Calafia Bridge e poi il lago, 1 giro.'),
          tr('RB Ring: il circuito con salite, staccate e il lungo rettilineo, 2 giri.'),
        ],
        tip: tr('Dal pad: tieni premuta la freccia giù, scegli Menu della modalità con la levetta destra e lascia.'),
      },
      {
        id: 'gara', title: tr('Gara e checkpoint'),
        intro: tr('Scelta la pista, la gara parte dopo 20 secondi. Si corre da soli o fino a dieci piloti.'),
        steps: [
          tr('Passa nei cancelli al neon, uno dopo l\'altro: se ne salti uno devi tornare indietro.'),
          tr('Il cancello acceso è il prossimo, quello dietro è il successivo. Le frecce indicano da che parte si gira.'),
          tr('Il cancello a scacchi è il traguardo.'),
          tr('Se stai dietro a un\'altra moto prendi la scia e vai più forte.'),
          tr('Chi entra a gara iniziata prova la pista e parte alla prossima.'),
        ],
      },
      {
        id: 'ripartenza', title: tr('Cadute e ripartenza'),
        intro: tr('Se cadi o finisci fuori strada puoi ripartire dall\'ultimo checkpoint preso.'),
        keys: [RESET_KEY],
        steps: [
          tr('Il tempo della gara continua a scorrere.'),
          tr('Puoi farlo una volta ogni 3 secondi, ma non mentre aspetti il via.'),
        ],
        tip: tr('VISUALE è il pulsante che cambia telecamera, a sinistra di START: con un tocco cambia visuale, tenuto premuto rimette la moto.'),
      },
      {
        id: 'tempi', title: tr('Tempi e record'),
        intro: tr('Ogni pista ha il suo record e la sua classifica dei giri migliori.'),
        steps: [
          tr('Durante la gara vedi posizione, giro, tempo e checkpoint.'),
          tr('I cinque giri migliori di ogni pista sono sul cartellone della Cyber Bar.'),
          tr('Per uscire premi F5 e scegli un\'altra modalità.'),
        ],
      },
    ],
  },
};
