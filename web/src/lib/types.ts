// Contratti dei messaggi C# -> NUI: devono combaciare con i Json.Obj(...) in src/ (C#).

export type MenuName = 'modes' | 'phone' | 'admin' | 'adminquick' | 'inventory' | 'characters' | 'creator' | 'skin' | 'chat' | 'shop' | 'cloth' | 'armory' | 'dealer' | 'casa' | 'attivita' | 'rp' | 'pause' | 'notify' | 'jobs' | 'guide' | 'aimlab' | 'ipower' | 'pvp' | 'pvpsquadre' | 'motopick' | 'gangpick' | 'radio' | 'mirino' | 'hud' | 'lab' | 'handedit';

export interface HudValues {
  health: number; // 0..100
  armor: number;
  /** colpi nel caricatore, -1 = arma senza colpi */
  clip: number;
  reserve: number;
  inVehicle: boolean;
  speed: number; // km/h
  rpm: number; // 0..100
  gear: number; // 0 = retro, -1 = folle
  /** cambio manuale (Moto Mirage) */
  manual?: boolean;
  /** solo nel Drift: angolo di derapata in gradi e freno a mano tirato */
  angle: number;
  handbrake: boolean;
}

export interface Stats { id: number; cash: number; bank: number; kills: number; deaths: number; mode: string; name: string; xp: number; wins: number; drift: number; food: number; water: number; job: string; msgUnread: number; noticesUnread: number }

export interface Match {
  title: string;
  sub: string;
  /** secondi rimasti, -1 = nessun timer */
  seconds: number;
  rows: { id: number; name: string; value: string }[];
  panel?: GungamePanel | DuelPanel | TurfPanel | null;
}
/** Riquadri propri di una modalità, sopra la classifica. */
export interface GungamePanel { kind: 'gungame'; level: number; max: number; weapon: string; next: string }
/** Gang War: conquista della zona piu' vicina. owner e taker = squadra (0 viola, 1 verde, 2 rosso, -1 nessuna); gang = nome di chi la difende; total = quanti sono, 0 se non ne ha. */
export interface TurfPanel {
  kind: 'gangwar'; zone: string; gang: string; state: 'gang' | 'contest' | 'take' | 'steal' | 'held' | 'home' | 'free';
  owner: number; taker: number; progress: number; left: number; inside: boolean; meters: number; total: number; killed: number; mine: number;
}
/** Scelta della banda nella Gang War (menu "gangpick"). */
export interface GangPickView { mine: number; teams: { id: number; name: string; npc: string; points: number; players: number; zone: string; zones: number }[] }
export interface DuelPanel { kind: 'duel'; mine: number; theirs: number; enemy: string; round: number; to: number }
/** Gara a checkpoint del Drift e gare di moto. I tempi sono in millisecondi, wait in secondi. */
export interface RaceView {
  phase: 'choose' | 'open' | 'grid' | 'run' | 'done';
  wait: number; position: number; racers: number; lap: number; laps: number; checkpoint: number; checkpoints: number; lapMs: number; bestMs: number;
  /** nome della pista (Moto Sprint): Osservatorio, Ponte, Calafia o RB Ring */
  track?: string;
  rows: { id: number; name: string; value: string }[];
}
/** Scelta della moto e della pista di Moto Sprint (menu "motopick"). */
export interface MotoTrackView { id: string; name: string; desc: string; laps: number; recordMs: number; recordName: string }
export interface MotoBikeView { id: string; name: string; desc: string; horses: number; weight: number; top: number; rpm: number }
export interface MotoPickView { tracks: MotoTrackView[]; current: string; bikes?: MotoBikeView[]; bike?: string }
/** NOS 0..100, turbo in pressione, gradi delle gomme (davanti sinistra e destra, dietro sinistra e destra). */
export interface DriftCar { nos: number; boost: boolean; turbo: boolean; tyres: number[] }

export type NoticeKind = 'info' | 'ok' | 'warn' | 'error' | 'money';
export interface Notice { key: number; kind: NoticeKind; text: string; ms: number; leaving: boolean }
export interface Kill { key: number; killer: string | null; victim: string; weapon: string; head?: boolean; killerId: number; victimId: number }
export type AnnounceKind = 'info' | 'enter' | 'win' | 'lose' | 'record' | 'level';
export interface Announce { key: number; title: string; sub: string; ms: number; kind: AnnounceKind }
export interface Welcome { name: string; xp: number; kills: number; deaths: number; wins: number; drift: number; rank: number; of: number }
export interface Drift { score: number; mult: number; active: boolean }

export interface Mode { id: string; label: string; desc: string; max: number; players: number }
export interface ModesResult { current: string; modes: Mode[] }
export interface AdminPlayer { id: number; name: string; ping: number; mode: string; money: number; /** '' = nessun lavoro */ job?: string; grade?: number }
/** Lavoro di lavori.cfg; i gradi sono in ordine, da 0. */
export interface AdminJob { id: string; label: string; grades: string[] }

/** I campi facoltativi arrivano solo per gli oggetti aggiunti da altri script: quelli di casa sono in items.ts. */
export interface ItemStack { name: string; count: number; label?: string; grams?: number; usable?: boolean; about?: string; image?: string; weapon?: boolean; /** non ancora guardato (scoperta graduale): millisecondi che ci vogliono */ hidden?: number; /** 0..100, solo per gli oggetti che si consumano */ wear?: number }
export interface Bag {
  slots: (ItemStack | null)[];
  grams: number;
  maxGrams: number;
  /** come si danno gli oggetti qui: a mano (Full RP), più insieme (Semi RP), null = non si può */
  give?: 'hand' | 'many' | null;
  /** true = quello che si getta resta a terra e si raccoglie; false = sparisce */
  ground?: boolean;
  /** oggetto tenuto in mano (Full RP) */
  hand?: ItemStack | null;
  /** grammi che reggono le sole Tasche, 0 = conta solo il peso totale */
  pocketGrams?: number;
  /** solo nel laboratorio della lobby: che cosa è acceso, e se può aprire l'editor degli oggetti in mano */
  lab?: { discover: boolean; pockets: boolean; editor: boolean };
  /** deposito, baule o cruscotto aperto accanto alla borsa; temporary = il contenuto sparisce con l'auto */
  box?: { label: string; temporary: boolean; slots: (ItemStack | null)[]; grams: number; maxGrams: number } | null;
}

export interface Character { slot: number; name: string; cash: number; bank: number; kills: number; deaths: number; xp: number; look: string }
export interface CharList { max: number; look: string | null; first: string | null; last: string | null; maleLook: string; femaleLook: string; slots: (Character | null)[] }

export interface ChatLine { key: number; from: string; id: number; admin: boolean; text: string; at: number; kind: 'all' | 'near' | 'me' | 'do' | 'try' | 'dice' | 'ooc' | 'job' | 'system' }

export interface JobGrade { name: string; wage: number; bonus: number; needs: number }
export interface Job { id: string; label: string; desc: string; open: boolean; kind: 'consegne' | 'corse' | 'interventi' | 'libero'; pay: number; km: number; end: number; workers: number; every: number; cassa: boolean; cashGrade: number; salary: boolean; grades: JobGrade[] }
export interface JobsResult { rp: boolean; near: boolean; duty: boolean; job: string | null; grade: number; done: number; boss: boolean; stash: boolean; jobs: Job[] }

export interface LedgerRow { seq: number; time: number; when: string; who: string; account: string; amount: number; after: number; why: string; other: string }
export interface SocietyMember { id: number; name: string; grade: number; gradeName: string; duty: boolean; near: boolean }
export interface SocietyInfo {
  open: boolean; why: string | null; job: string; jobLabel: string; cassa: boolean; grade: number; gradeName: string;
  cashGrade: number; cashGradeName: string; canManage: boolean; duty: boolean; canDeposit: boolean;
  balance: number | null; money: number; ledger: LedgerRow[]; members: SocietyMember[];
}
export interface InvoiceInfo {
  id: number; debtor: string; issuerJob: string; issuerLabel: string; issuer: string; amount: number; reason: string;
  created: number; due: number; state: 'open' | 'paid' | 'expired'; paidAt: number; paidBy: string;
}
export interface InvoiceList { money: number; cash: number; bank: number; openTotal: number; invoices: InvoiceInfo[] }

export interface BanInfo { license: string; reason: string; created: number; when: string; expires: number; expiresWhen: string; permanent: boolean; by: string }
export interface BanList { now: number; bans: BanInfo[] }
export interface AllowedInfo { id: string; name: string; by: string; when: string }
/** enabled = la lista è accesa in sicurezza.cfg; rules = cosa serve per entrare */
export interface AllowedList { enabled: boolean; rules: string; allowed: AllowedInfo[] }
export interface ActionInfo { seq: number; time: number; when: string; who: string; action: string; detail: string }
export interface AccessInfo { seq: number; time: number; when: string; license: string; name: string; result: string; detail: string }
export interface RecentCharInfo { seq: number; time: number; when: string; cid: string; name: string; license: string; slot: number }
export interface ReportInfo { id: number; reporterCid: string; reporterName: string; text: string; created: number; when: string; state: 'open' | 'closed'; closedBy: string; closedAt: number; closedWhen: string; note: string }
/** Note scritte dai giocatori nella guida (F10 > Note). */
export type FeedbackKind = 'ok' | 'no' | 'idea';
export interface FeedbackList {
  total: number;
  file: string;
  rows: { id: number; name: string; kind: FeedbackKind; topic: string; text: string; when: string; state: 'open' | 'done' }[];
  topics: { id: string; ok: number; no: number }[];
}
export interface ReportList { open: number; reports: ReportInfo[] }
/** Scheda Risorse dell'F10 (admin:resources / admin:resource). */
export interface ResourceInfo { name: string; state: string; protected: boolean }
/** Aggiornamento a server acceso (ench_aggiorna): alive = chi copia i file risponde, ready = c'è un pacchetto da applicare. */
export interface UpdateState { alive: boolean; ready: boolean; busy: boolean; last: string; ok: boolean }
export interface ResourcesList { resources: ResourceInfo[]; update: UpdateState | null }
/** Scheda Server dell'F10 (admin:server / admin:weather / admin:spawn). */
export interface SpawnPoint { x: number; y: number; z: number; h: number }
export interface SpawnGroup { id: string; name: string; kind: 'single' | 'list' | 'fixed'; min: number; points: SpawnPoint[] }
export interface SpawnMode { id: string; label: string; resource: string; live: boolean; groups: SpawnGroup[] }
export interface ServerState { undo: string; weather: string; weathers: string[]; /** secondi di gioco dalla mezzanotte */ clock: number; clockRuns: boolean; modes: SpawnMode[] }

export interface PoliceTarget { id: number; name: string; distance: number; near: boolean; jailed: boolean; jailLeft: number; canRelease: boolean }
export interface PoliceInfo { open: boolean; why: string | null; duty: boolean; job: string; jobLabel: string; jailed: boolean; jailLeft: number; jailTotal: number; jailReason: string; near: PoliceTarget[] }

export interface BoardRow { name: string; value: number; level: number }
export interface Boards { xp: BoardRow[]; kills: BoardRow[]; wins: BoardRow[]; drift: BoardRow[] }
export interface ShopResult { open: boolean; why: string | null; money: number; items: { name: string; price: number }[] }
/** Negozio di abbigliamento (M5): tipi derivati da Look, modello e variante vengono dal personaggio. */
export interface ClothSlot { id: string; label: string; index: number; prop: boolean; none: boolean; price: number }
export interface ClothResult { open: boolean; why: string | null; money: number; look: string; slots: ClothSlot[] }
/** Armeria (M5): licensed = false se serve il porto d'armi (convar ench_gun_license) e il lavoro non lo dà. */
export interface ArmoryItem { name: string; price: number; weapon: boolean }
export interface ArmoryResult { open: boolean; why: string | null; money: number; licenseOn: boolean; licensed: boolean; items: ArmoryItem[] }
/** Abitazioni (M6): contratto del personaggio, case in catalogo e stato dell'istanza. */
export interface HouseContractInfo { id: string; label: string; state: 'rented' | 'owned'; since: number; until: number; left: number; rent: number; buy: number; days: number; inside: boolean }
export interface HouseInfo { id: string; label: string; rent: number; buy: number; days: number; mine: boolean; occupied: boolean; near: boolean; inside: boolean }
export interface HouseResult { open: boolean; why: string | null; money: number; inside: string; mine: HouseContractInfo | null; houses: HouseInfo[] }
/** Telefono (M7): messaggi, rubrica, notifiche. Il numero di un personaggio è il suo codice (es. ABC12345). */
export interface ChatSummary { cid: string; name: string; last: string; time: number; unread: number }
export interface InboxResult { me: string; unread: number; chats: ChatSummary[] }
export interface PhoneMessage { id: number; from: string; to: string; text: string; time: number; read: boolean }
export interface ChatResult { me: string; other: string; name: string; messages: PhoneMessage[] }
export interface ContactInfo { cid: string; name: string; online: boolean }
export interface ContactList { me: string; contacts: ContactInfo[] }
export interface PhoneNotice { id: number; time: number; when: string; kind: string; text: string; read: boolean }
export interface NoticeList { unread: number; notices: PhoneNotice[] }
/** Criminalità e attività (M8): raccolta con cooldown e tetto, stazioni di preparazione, mercato nero. */
export interface CraftInputInfo { item: string; label: string; need: number; have: number }
export interface CraftRecipe { id: string; name: string; seconds: number; cost: number; inputs: CraftInputInfo[]; output: { item: string; label: string; qty: number }; can: boolean; why: string | null }
export interface HarvestInfo { item: string; label: string; quantity: number; cooldownLeft: number; capLeft: number; have: number }
export interface SellInfo { item: string; label: string; price: number; have: number; can: boolean }
export interface CrimCrafting { id: string; name: string; left: number }
export interface CrimSpot { id: string; kind: string; name: string }
export interface CrimResult { open: boolean; why: string | null; money: number; spot: CrimSpot | null; crafting: CrimCrafting | null; harvest: HarvestInfo | null; recipes: CraftRecipe[]; sell: SellInfo[] }

/** App del telefono registrata da un altro script (export RegisterPhoneApp). modes vuoto = in tutte le modalità. */
export interface PhoneApp { id: string; label: string; icon: string; color: string; rpc: string; modes: string }
/** Risposta generica di un'app esterna: righe etichetta/valore e/o testo. */
export interface PhoneAppResult { title?: string; text?: string; rows?: { label: string; value: string }[] }

export type VehicleState = 'parked' | 'out' | 'impounded';
export interface VehicleInfo {
  plate: string; model: string; name: string; brand: string; category: string; state: VehicleState;
  garage: string; garageLabel: string; color1: number; color2: number; price: number; bought: number;
  fee: number; reason: string; resale: number;
}
export interface GarageInfo { id: string; label: string; parked: number; slots: number; near: boolean }
export interface GarageResult {
  open: boolean; why: string | null; money: number; nearGarage: string | null; used: number; max: number;
  garages: GarageInfo[]; impounds: { id: string; label: string; fee: number }[]; cars: VehicleInfo[];
}
export interface DealerItem { model: string; name: string; brand: string; category: string; type: string; price: number; color1: number; color2: number }
export interface DealerResult { open: boolean; why: string | null; money: number; used: number; max: number; full: boolean; items: DealerItem[] }

/** Pannello admin: permessi dello staff (RPC admin:me e admin:staff). */
export interface AdminMe { owner: boolean; perms: string[]; all: boolean; noclip: boolean }
export interface StaffMember { license: string; name: string; perms: string[]; all: boolean; by: string; since: number; when: string; online: boolean; id: number }
export interface StaffOnline { id: number; name: string; license: string; role: 'owner' | 'staff' | ''; perms: string[]; all: boolean }
export interface StaffState { staff: StaffMember[]; online: StaffOnline[] }
