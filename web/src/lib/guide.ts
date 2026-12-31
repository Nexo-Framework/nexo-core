import { tr } from './i18n';
import type { MenuName } from './types';

/** Dove funziona una voce: ovunque, solo nella lobby, solo in città (Full RP o Semi RP). */
export type Where = 'any' | 'lobby' | 'rp';

export interface GuideItem {
  /** Resta scritto nelle prove salvate e nel registro del server: non cambiarlo. */
  id: string;
  title: string;
  where: Where;
  steps: string[];
  /** serve un secondo giocatore collegato */
  two?: boolean;
  /** cosa manca o non e' ancora fatto, detto chiaro */
  limit?: string;
  /** posto dove il server porta un amministratore (nomi in NuiServer.Places) */
  place?: string;
  /** comando per amministratori; {id} diventa il numero del giocatore */
  command?: { label: string; text: string };
  menu?: { label: string; name: MenuName };
  /** tabella con dati del server sotto i passi */
  table?: 'danno';
}

export interface GuideGroup { title: string; items: GuideItem[] }

/** Tutto quello che c'e' nel server, nell'ordine in cui conviene provarlo. */
export const GUIDE: GuideGroup[] = [
  {
    title: tr('Per cominciare'),
    items: [
      { id: 'personaggio', title: tr('Creare il personaggio'), where: 'any', steps: [tr('Si fa entrando, oppure dal telefono (F3), app Personaggio.'), tr('Prova Tutto a caso, poi Precedente per ritrovare quello di prima.'), tr('Accendi e spegni cappello, occhiali e collana.'), tr('Salva, esci dal server e rientra: deve essere uguale.')] },
      { id: 'citta', title: tr('Entrare in città'), where: 'any', steps: [tr('Premi F4 e scegli Full RP o Semi RP.'), tr('Polizia, case, lavori, garage e negozi sono solo lì: nella lobby non ci sono.'), tr('Per tornare indietro premi di nuovo F4 e scegli Torna alla lobby.')], menu: { label: tr('Apri la scelta della città'), name: 'rp' } },
      { id: 'schermo', title: tr('Soldi, salute, fame e sete a schermo'), where: 'any', steps: [tr('Premi F7: sposti, ingrandisci, ruoti o nascondi ogni pezzo, in una modalità o in tutte.'), tr('Mangia e bevi dall\'inventario: i valori salgono.')] },
      { id: 'pausa', title: tr('Mappa sul tablet'), where: 'any', steps: [tr('Premi M: si apre il tablet con i luoghi della modalità in cui sei.'), tr('Scegli Nexo o Satellite, e i livelli da vedere.'), tr('Tocca un punto e premi Portami qui.'), tr('M oppure ESC, una volta sola, per chiudere.')] },
      { id: 'chat', title: tr('Chat'), where: 'any', steps: [tr('Premi T e scrivi.'), tr('In città ti legge chi è vicino. Con // davanti ti leggono tutti, con /me descrivi un\'azione.')] },
      { id: 'inventario', title: tr('Inventario e oggetti rapidi'), where: 'any', steps: [tr('Premi TAB.'), tr('Trascina un oggetto in un altro posto.'), tr('Usa i primi cinque con i tasti da 1 a 5.')] },
    ],
  },
  {
    title: tr('Telefono'),
    items: [
      { id: 'telefono', title: tr('Aprire il telefono'), where: 'any', steps: [tr('Premi F3.'), tr('In città compaiono più app che nella lobby: Garage, Lavoro, Polizia, Casa e altre.'), tr('Apri ogni app e torna indietro.'), tr('In città, se il server ha lo smartphone di un altro script, F3 apre quello: le app di NEXO (Lavoro, Polizia, Fatture) si aprono con F9.')], menu: { label: tr('Apri il telefono'), name: 'phone' } },
      { id: 'banca', title: tr('Banca'), where: 'any', steps: [tr('Telefono, app Banca.'), tr('Versa una parte dei contanti e poi prelevala.')] },
      { id: 'messaggi', title: tr('Messaggi e rubrica'), where: 'any', two: true, steps: [tr('Telefono, app Messaggi: in alto c\'è il tuo numero.'), tr('Aggiungi l\'altro giocatore nella Rubrica e scrivigli.'), tr('Il messaggio arriva anche se lui è scollegato: lo trova al rientro.')] },
      { id: 'chiamate', title: tr('Chiamate'), where: 'any', two: true, steps: [tr('Dalla chat del telefono premi Chiama.'), tr('All\'altro giocatore arriva lo squillo.')], limit: tr('C\'è solo lo squillo: la voce non è ancora collegata.') },
      { id: 'notifiche', title: tr('Centro notifiche'), where: 'any', steps: [tr('Telefono, app Notifiche.'), tr('Ci trovi stipendi, fatture, multe e messaggi. Segna tutte come lette.')] },
    ],
  },
  {
    title: tr('Negozi e case'),
    items: [
      { id: 'negozio', title: tr('Negozio'), where: 'rp', place: 'negozio', steps: [tr('Vai sul cerchio verde e premi E.'), tr('Compra acqua e panino: i soldi scendono e gli oggetti sono nell\'inventario.')] },
      { id: 'vestiti', title: tr('Negozio di abbigliamento'), where: 'rp', place: 'vestiti', steps: [tr('Premi E: il personaggio viene inquadrato.'), tr('Cambia un capo: lo vedi subito addosso. Se chiudi senza comprare torna quello di prima.'), tr('Compra un capo.')] },
      { id: 'armeria', title: tr('Armeria'), where: 'rp', place: 'armeria', command: { label: tr('Dammi 5.000 $'), text: 'soldi {id} 5000' }, steps: [tr('Premi E e compra una pistola e i colpi.'), tr('Impugnala dall\'inventario e spara: i colpi scendono e l\'arma si consuma.')] },
      { id: 'casa', title: tr('Affittare o comprare casa'), where: 'rp', place: 'casa', command: { label: tr('Dammi 5.000 $'), text: 'soldi {id} 5000' }, steps: [tr('Davanti alla porta premi E e scegli Affitta.'), tr('Premi Entra in casa, apri l\'armadio e mettici un oggetto.'), tr('Esci e rientra: l\'oggetto deve essere ancora lì.')] },
      { id: 'deposito', title: tr('Deposito personale'), where: 'rp', place: 'deposito', steps: [tr('Premi E e sposta un oggetto nel deposito.'), tr('Vai in un altro deposito: il contenuto è lo stesso.')] },
    ],
  },
  {
    title: tr('Auto'),
    items: [
      { id: 'noleggio', title: tr('Noleggiare un\'auto'), where: 'rp', steps: [tr('Telefono, app Noleggio: l\'auto compare e ci sei sopra.')] },
      { id: 'concessionario', title: tr('Comprare un\'auto'), where: 'rp', command: { label: tr('Dammi 20.000 $'), text: 'soldi {id} 20000' }, steps: [tr('Vai al Concessionario Premium (icona sulla mappa): dentro ci sono le auto esposte.'), tr('Avvicinati a un\'auto o al punto verde e premi E: scegli, guardala e compra. La trovi davanti all\'ingresso.'), tr('In alternativa: telefono, app Concessionario. Così finisce nel tuo garage.')] },
      { id: 'garage', title: tr('Garage'), where: 'rp', place: 'garage', steps: [tr('Vai vicino a un garage, telefono, app Garage, Richiama.'), tr('Fai un giro, torna al garage e premi Parcheggia.')] },
      { id: 'sequestro', title: tr('Auto sequestrata'), where: 'rp', place: 'sequestro', steps: [tr('Richiama la tua auto e torna alla lobby lasciandola fuori.'), tr('Rientra in città: nell\'app Garage risulta sequestrata.'), tr('Paga e ritirala.')] },
      { id: 'baule', title: tr('Baule e cruscotto'), where: 'rp', steps: [tr('Dietro all\'auto premi K: si apre il baule.'), tr('Seduto in auto premi TAB: si apre il cruscotto.'), tr('Metti un oggetto, chiudi e riapri.')] },
    ],
  },
  {
    title: tr('Lavori'),
    items: [
      { id: 'lavoro', title: tr('Trovare lavoro'), where: 'rp', place: 'centro', steps: [tr('Al centro impiego premi E e scegli Corriere, Netturbino, Tassista o Meccanico.')] },
      { id: 'turno', title: tr('Fare un turno da corriere'), where: 'rp', place: 'corriere', command: { label: tr('Assumimi come corriere'), text: 'lavoro {id} corriere 0' }, steps: [tr('In sede premi E: inizia il turno e arriva il furgone.'), tr('Segui il percorso, premi E a ogni consegna: ogni consegna viene pagata.'), tr('Torna in sede e chiudi il turno.')] },
      { id: 'taxi', title: tr('Tassista'), where: 'rp', place: 'taxi', command: { label: tr('Assumimi come tassista'), text: 'lavoro {id} taxi 0' }, steps: [tr('Inizia il turno in sede, prendi il cliente e portalo a destinazione.'), tr('La paga dipende dalla strada fatta.')] },
      { id: 'cassa', title: tr('Cassa del lavoro e fatture'), where: 'rp', two: true, place: 'corriere', command: { label: tr('Fammi capo corriere'), text: 'lavoro {id} corriere 2' }, steps: [tr('Telefono, app Lavoro: versa nella cassa e poi preleva.'), tr('Fai una fattura all\'altro giocatore: la trova nell\'app Fatture e la paga.')] },
    ],
  },
  {
    title: tr('Polizia e soccorso'),
    items: [
      { id: 'polizia-turno', title: tr('Diventare poliziotto'), where: 'rp', place: 'police', command: { label: tr('Nominami Commissario'), text: 'lavoro {id} police 2' }, steps: [tr('Fatti nominare: il lavoro è su invito, quindi lo dà un amministratore.'), tr('Alla centrale premi E: inizia il turno e arrivano pistola, manganello e giubbotto.'), tr('Apri nel telefono l\'app Polizia.')], limit: tr('Non ci sono missioni automatiche: la polizia lavora sugli altri giocatori.') },
      { id: 'polizia-arresto', title: tr('Arrestare e scarcerare'), where: 'rp', two: true, steps: [tr('In turno, vai a meno di 6 metri dall\'altro giocatore.'), tr('App Polizia: scegli lui, scrivi i secondi e il motivo, poi Arresta.'), tr('Lui finisce in cella e torna libero da solo a fine tempo.'), tr('Prova anche a scarcerarlo prima.')] },
      { id: 'polizia-multa', title: tr('Fare una multa'), where: 'rp', two: true, steps: [tr('App Polizia: importo e motivo, poi Multa.'), tr('L\'altro giocatore la trova nell\'app Fatture e la paga.')] },
      { id: 'medico', title: tr('Medico e soccorso'), where: 'rp', two: true, place: 'medico', command: { label: tr('Fammi primario'), text: 'lavoro {id} medico 2' }, steps: [tr('Inizia il turno in ospedale.'), tr('L\'altro giocatore scrive /soccorso in chat: ti arriva l\'avviso con la posizione.'), tr('Raggiungilo e curalo, o rialzalo se è a terra.')] },
      { id: 'ospedale', title: tr('Morire in città'), where: 'rp', steps: [tr('Fatti eliminare o cadi dall\'alto.'), tr('Full RP: 30 secondi a terra, poi ospedale. Perdi le armi e metà dei contanti.'), tr('Semi RP: 5 secondi e non perdi oggetti.')] },
    ],
  },
  {
    title: tr('Attività illegali'),
    items: [
      { id: 'raccolta', title: tr('Raccogliere canapa'), where: 'rp', place: 'raccolta', steps: [tr('Premi E e poi Raccogli: ricevi 3 pezzi.'), tr('Dopo 45 secondi puoi farlo di nuovo, fino a 15 pezzi all\'ora.')] },
      { id: 'laboratorio', title: tr('Laboratorio'), where: 'rp', place: 'laboratorio', command: { label: tr('Dammi 3 canapa'), text: 'dai {id} canapa 3' }, steps: [tr('Servono 3 canapa e 10 $.'), tr('Premi E e poi Prepara: dopo 10 secondi hai una bustina.')] },
      { id: 'mercato', title: tr('Mercato nero'), where: 'rp', place: 'mercato', command: { label: tr('Dammi una bustina'), text: 'dai {id} bustina 1' }, steps: [tr('Premi E e vendi la bustina: ti pagano in contanti.')], limit: tr('Furti e rapine non ci sono ancora.') },
    ],
  },
  {
    title: tr('Modalità (F5)'),
    items: [
      { id: 'arena', title: tr('Arena PvP'), where: 'any', two: true, menu: { label: tr('Apri le modalità'), name: 'modes' }, steps: [tr('Premi F5 e scegli Arena.'), tr('Tutti contro tutti: vince chi arriva a 25 eliminazioni.'), tr('In basso a sinistra c\'è la minimappa: il radar mostra gli altri per un secondo a ogni giro. Premi Z per vedere più lontano per 2 secondi.')] },
      { id: 'armipvp', title: tr('Danno delle armi PvP'), where: 'any', two: true, table: 'danno', menu: { label: tr('Apri le modalità'), name: 'modes' }, steps: [tr('Quando colpisci qualcuno in Arena, vicino al punto colpito compare il danno che gli hai fatto: giallo se è in testa, rosso se lo elimini.'), tr('Da lontano, su braccia e gambe il danno è più basso di quello in tabella.')] },
      { id: 'gungame', title: tr('Gungame'), where: 'any', two: true, menu: { label: tr('Apri le modalità'), name: 'modes' }, steps: [tr('Ogni eliminazione ti dà l\'arma successiva.'), tr('Col coltello rubi un livello.')] },
      { id: 'duello', title: tr('Duello'), where: 'any', two: true, menu: { label: tr('Apri le modalità'), name: 'modes' }, steps: [tr('Entrate in coda in due: la partita parte da sola.')] },
      { id: 'drift', title: tr('Drift'), where: 'any', menu: { label: tr('Apri le modalità'), name: 'modes' }, steps: [tr('Derapa senza interrompere: i punti si moltiplicano.'), tr('Backspace rimette l\'auto in pista.'), tr('Tieni premuto Shift per il NOS: si ricarica guidando, più in fretta in derapata.'), tr('In chat scrivi /gara per aprire una gara a checkpoint o entrarci, /gara esci per ritirarti.')] },
      { id: 'moto', title: tr('Moto Sprint e Moto Cross'), where: 'any', menu: { label: tr('Apri le modalità'), name: 'modes' }, steps: [tr('Da F5 scegli Moto Sprint o Moto Cross: in Moto Sprint, appena entri, scegli la pista (Osservatorio, Ponte, Calafia o RB Ring); la cambi con F6 fino alla partenza.'), tr('La gara parte da sola dopo 20 secondi: tre giri in Osservatorio, un giro su Ponte e Calafia, due giri su RB Ring, da soli o in dieci.'), tr('Backspace rimette la moto all\'ultimo checkpoint.'), tr('Dentro Moto Sprint F1 mostra la guida della modalità: piste, marce, frizione e tasti del pad.')] },
      { id: 'gangwar', title: tr('Gang War'), where: 'any', two: true, menu: { label: tr('Apri le modalità'), name: 'modes' }, steps: [tr('Scegli Viola, Verdi o Rossi: ogni gang ha la sua zona nel ghetto.'), tr('Prendi un\'auto alla base: i tuoi tre uomini salgono con te. Elimina chi difende una zona e restaci per conquistarla.'), tr('Premi F3 e apri Auto per chiamare un\'auto.'), tr('Dentro la Gang War F1 mostra la guida della modalità e gli effetti delle uccisioni.')] },
    ],
  },
  {
    title: tr('Amministrazione'),
    items: [
      { id: 'admin', title: tr('Pannello admin'), where: 'any', steps: [tr('Premi F10.'), tr('Guarda giocatori, ban, segnalazioni, accessi e personaggi.'), tr('F11 apre il menu rapido: noclip, segnaposto, cura. Valgono anche i tasti da 1 a 5.')], limit: tr('Si apre solo se il tuo account è amministratore.') },
      { id: 'segnalazioni', title: tr('Segnalazioni dei giocatori'), where: 'any', steps: [tr('In chat scrivi /report e il motivo.'), tr('La segnalazione compare in F10, scheda Segnalazioni. Chiudila.')] },
    ],
  },
];

export type Outcome = 'ok' | 'no';
export type Results = Record<string, { s: Outcome; note?: string }>;
const KEY = 'nexo-guida';

/** Le prove restano salvate nel FiveM del giocatore, come le preferenze. */
export function readResults(): Results {
  try { return JSON.parse(localStorage.getItem(KEY) ?? '{}') as Results; } catch { return {}; }
}
export function writeResults(r: Results): void {
  try { localStorage.setItem(KEY, JSON.stringify(r)); } catch { /* solo per questa sessione */ }
}
