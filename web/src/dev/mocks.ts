import type { ItemStack } from '../lib/types';
import { debugMessage, mockNuiCallback } from '../lib/nui';
import { useUi } from '../store/ui';

// Simula il gioco con `npm run dev`. Menu dall'URL: ?menu=modes | phone | admin
mockNuiCallback('rpc:modes:list', () => ({
  current: 'lobby',
  modes: [
    { id: 'arena', label: 'Arena PvP', desc: 'Tutti contro tutti. Vince chi arriva a 25 eliminazioni.', max: 24, players: 6 },
    { id: 'gungame', label: 'Gungame', desc: "Ogni eliminazione ti dà l'arma successiva. Col coltello rubi un livello.", max: 24, players: 3 },
    { id: 'drift', label: 'Drift', desc: "Guida libera all'aeroporto. Derapa a lungo per moltiplicare i punti.", max: 24, players: 0 },
    { id: 'gangwar', label: 'Gang War', desc: 'Viola contro Verdi. Conquista e difendi le tre zone.', max: 32, players: 8 },
    { id: 'rpfull', label: 'Full RP', desc: '', max: 48, players: 5 },
    { id: 'rpsemi', label: 'Semi RP', desc: '', max: 48, players: 9 },
    { id: 'duello', label: 'Duello', desc: 'Uno contro uno al meglio di 5 round. Entri in coda e parte da solo.', max: 32, players: 2 },
  ],
}));
const MENU_SCENE: Record<string, string> = { rp: 'rp', shop: 'shop', jobs: 'jobs', modes: 'modes', phone: 'phone', guide: 'guide' };
mockNuiCallback('open', (d) => { const s = MENU_SCENE[(d as { menu: string }).menu]; if (s) location.hash = s; return {}; });
mockNuiCallback('rpc:modes:set', (d) => { const s = (d as { s: string }).s; location.hash = s === 'lobby' ? 'lobby' : s === 'drift' ? 'drift' : s.startsWith('rp') ? 'city' : 'enter'; return {}; });
const row = (name: string, value: number, level: number) => ({ name, value, level });
export const boards = {
  xp: [row('Marco Ferri', 21400, 12), row('Tony Marini', 9120, 8), row('Giulia Neri', 7300, 7), row('Sara Conti', 4100, 5), row('Kevin Bassi', 1250, 2)],
  kills: [row('Marco Ferri', 204, 12), row('Giulia Neri', 71, 7), row('Tony Marini', 31, 8), row('Kevin Bassi', 9, 2)],
  wins: [row('Marco Ferri', 11, 12), row('Tony Marini', 4, 8), row('Giulia Neri', 3, 7)],
  drift: [row('Giulia Neri', 9310, 7), row('Tony Marini', 7725, 8), row('Sara Conti', 2480, 5)],
};
mockNuiCallback('rpc:boards', () => boards);
mockNuiCallback('rpc:rp:rent', () => ({}));
mockNuiCallback('rpc:guide:info', () => ({ admin: true, go: true }));
const mockNotes = [
  { id: 4, name: 'Giulia Neri', kind: 'idea', topic: '', text: 'Vorrei poter cambiare il colore della macchina dal garage.', when: '2026-01-01 10:12:00', state: 'open' },
  { id: 3, name: 'Marco Ferri', kind: 'no', topic: 'casa', text: "Entro in casa ma l'armadio non si apre.", when: '2026-01-01 10:08:00', state: 'open' },
  { id: 2, name: 'Tony Marini', kind: 'ok', topic: 'negozio', text: '', when: '2026-01-01 10:05:00', state: 'open' },
  { id: 1, name: 'Sara Conti', kind: 'no', topic: 'garage', text: 'Auto sparita dopo il parcheggio.', when: '2026-01-01 09:40:00', state: 'done' },
];
mockNuiCallback('rpc:admin:feedback', (d) => { const k = (d as { s: string }).s; return { total: 4, file: 'data/note_giocatori.csv', rows: mockNotes.filter((r) => !k || r.kind === k).map((r) => ({ ...r })), topics: [{ id: 'casa', ok: 1, no: 2 }, { id: 'garage', ok: 0, no: 1 }, { id: 'negozio', ok: 3, no: 0 }] }; });
mockNuiCallback('rpc:admin:feedbackDone', (d) => { const r = mockNotes.find((x) => x.id === (d as { n: number }).n); if (r) r.state = r.state === 'open' ? 'done' : 'open'; return {}; });
mockNuiCallback('rpc:guide:mark', () => ({}));
mockNuiCallback('rpc:guide:idea', () => ({}));
// Esempio di app esterna del telefono (RegisterPhoneApp + una RPC del suo RpcHost).
mockNuiCallback('rpc:phone:apps', () => [{ id: 'esempio', label: 'Esempio', icon: 'job', color: 'sky', rpc: 'esempio:stato', modes: '' }]);
mockNuiCallback('rpc:esempio:stato', () => ({ title: 'App di esempio', text: 'Aggiunta da un altro script con RegisterPhoneApp.', rows: [{ label: 'Stato', value: 'Funziona' }] }));
// Garage e concessionario (RP) per l'anteprima del telefono.
const garageCars = [
  { plate: 'NX7K2M9Q', model: 'sultan', name: 'Sultan', brand: 'Karin', category: 'sportive', state: 'parked', garage: 'centro', garageLabel: 'Garage Centro', color1: 0, color2: 0, price: 32000, bought: 1700000000, fee: 0, reason: '', resale: 19200 },
  { plate: 'NX4A8B2C', model: 'asea', name: 'Asea', brand: 'Declasse', category: 'berline', state: 'impounded', garage: 'centro', garageLabel: 'Garage Centro', color1: 0, color2: 0, price: 7500, bought: 1700000000, fee: 50, reason: 'distrutta', resale: 4500 },
];
mockNuiCallback('rpc:garage:list', () => ({
  open: true, why: null, money, nearGarage: 'centro', used: 2, max: 4,
  garages: [{ id: 'centro', label: 'Garage Centro', parked: 2, slots: 6, near: true }, { id: 'aeroporto', label: 'Garage Aeroporto', parked: 0, slots: 4, near: false }],
  impounds: [{ id: 'comunale', label: 'Deposito Comunale', fee: 500 }], cars: garageCars.map((c) => ({ ...c })),
}));
mockNuiCallback('rpc:garage:summon', () => ({ open: true, why: null, money, nearGarage: 'centro', used: 2, max: 4, garages: [{ id: 'centro', label: 'Garage Centro', parked: 1, slots: 6, near: true }], impounds: [], cars: garageCars.map((c) => ({ ...c, state: c.state === 'parked' ? 'out' : c.state })) }));
mockNuiCallback('rpc:dealer:list', () => ({
  open: true, why: null, money, used: 2, max: 4, full: false,
  items: [{ model: 'asea', name: 'Asea', brand: 'Declasse', category: 'berline', type: 'automobile', price: 7500, color1: 0, color2: 0 }, { model: 'sultan', name: 'Sultan', brand: 'Karin', category: 'sportive', type: 'automobile', price: 32000, color1: 0, color2: 0 }],
}));
mockNuiCallback('rpc:dealer:buy', () => ({ open: true, why: null, money: money - 7500, used: 3, max: 4, full: false, items: [{ model: 'asea', name: 'Asea', brand: 'Declasse', category: 'berline', type: 'automobile', price: 7500, color1: 0, color2: 0 }, { model: 'sultan', name: 'Sultan', brand: 'Karin', category: 'sportive', type: 'automobile', price: 32000, color1: 0, color2: 0 }] }));
const jobs = { rp: true, near: true, duty: false, job: 'taxi' as string | null, grade: 0, done: 13, boss: false, stash: true, jobs: [
  ['corriere', 'Corriere', 'Porta i pacchi ai negozi, poi torna in deposito.', true, 'consegne', 140, 0, 240, 'Apprendista', 'Corriere', 'Capo corriere', 25, 100],
  ['netturbino', 'Netturbino', 'Svuota i cassonetti del quartiere.', true, 'consegne', 90, 0, 300, 'Aiutante', 'Netturbino', 'Caposquadra', 40, 150],
  ['taxi', 'Tassista', 'Carica i clienti e portali a destinazione.', true, 'corse', 120, 110, 0, 'Principiante', 'Tassista esperto', 'Responsabile', 20, 80],
  ['meccanico', 'Meccanico', 'Raggiungi le auto in panne e rimettile in strada.', true, 'interventi', 260, 0, 0, 'Apprendista', 'Meccanico', 'Capofficina', 20, 80],
  ['medico', 'Medico', 'Soccorri i feriti e rialza i giocatori a terra.', false, 'interventi', 300, 0, 0, 'Tirocinante', 'Medico', 'Primario', 25, -1],
].map(([id, label, desc, open, kind, pay, km, end, a, b, c, n1, n2], i) => ({ id, label, desc, open, kind, pay, km, end, workers: [2, 0, 1, 1, 3][i], every: 600, cassa: true, cashGrade: 2, salary: true, grades: [{ name: a, wage: 30, bonus: 0, needs: 0 }, { name: b, wage: 45, bonus: 10, needs: n1 }, { name: c, wage: 60, bonus: 25, needs: n2 }] })) };
mockNuiCallback('rpc:jobs:list', () => ({ ...jobs }));
// Cassa del lavoro e fatture (M3) per l'anteprima.
let socLedger = [
  { seq: 2, time: 1700000000, when: '2026-01-01 12:00:00', who: 'ABC12345', account: 'society:taxi', amount: 500, after: 1500, why: 'Versamento cassa', other: 'taxi' },
  { seq: 1, time: 1699990000, when: '2026-01-01 09:00:00', who: 'ABC12345', account: 'society:taxi', amount: 1000, after: 1000, why: 'Versamento cassa', other: 'taxi' },
];
const society = () => ({ open: true, why: null, job: 'taxi', jobLabel: 'Tassista', cassa: true, grade: 2, gradeName: 'Responsabile', cashGrade: 2, cashGradeName: 'Responsabile', canManage: true, duty: true, canDeposit: true, balance: 1500, money, ledger: socLedger, members: [{ id: 2, name: 'Marco Rossi', grade: 1, gradeName: 'Tassista esperto', duty: true, near: true }] });
mockNuiCallback('rpc:society:info', society);
mockNuiCallback('rpc:society:deposit', (d) => { const n = (d as { n: number }).n; if (n > 0) { socLedger = [{ seq: (socLedger[0]?.seq ?? 0) + 1, time: 1700000000, when: '', who: 'ABC12345', account: 'society:taxi', amount: n, after: 1500 + n, why: 'Versamento cassa', other: 'taxi' }, ...socLedger]; } return { ...society(), balance: 1500 + n }; });
mockNuiCallback('rpc:society:withdraw', (d) => { const n = (d as { n: number }).n; return { ...society(), balance: Math.max(0, 1500 - n), ledger: socLedger }; });
let invoices = [
  { id: 2, debtor: 'ABC12345', issuerJob: 'taxi', issuerLabel: 'Tassista', issuer: 'ABC12345', amount: 250, reason: 'Multa divise', created: 1700000000, due: 1700604800, state: 'open', paidAt: 0, paidBy: '' },
  { id: 1, debtor: 'ABC12345', issuerJob: '', issuerLabel: 'Sistema', issuer: '', amount: 120, reason: 'Pedaggio', created: 1699000000, due: 1699604800, state: 'paid', paidAt: 1699500000, paidBy: 'ABC12345' },
];
const billList = () => ({ money, cash: 12450, bank: 5000, openTotal: invoices.filter((i) => i.state !== 'paid').reduce((s, i) => s + i.amount, 0), invoices });
mockNuiCallback('rpc:invoice:list', billList);
mockNuiCallback('rpc:invoice:pay', (d) => { const id = (d as { n: number }).n; invoices = invoices.map((i) => (i.id === id ? { ...i, state: 'paid', paidAt: 1700000100, paidBy: 'ABC12345' } : i)); money = Math.max(0, money - (invoices.find((i) => i.id === id)?.amount ?? 0)); return billList(); });
mockNuiCallback('rpc:invoice:create', () => ({ id: 3, due: 1700604800 }));
// Polizia e soccorso (M4) per l'anteprima del telefono.
let policeMock = { open: true, why: null, duty: true, job: 'police', jobLabel: 'Polizia', jailed: false, jailLeft: 0, jailTotal: 0, jailReason: '', near: [{ id: 2, name: 'Marco Rossi', distance: 3, near: true, jailed: false, jailLeft: 0, canRelease: false }] };
mockNuiCallback('rpc:police:info', () => policeMock);
mockNuiCallback('rpc:police:arrest', () => { policeMock = { ...policeMock, near: [{ ...policeMock.near[0], jailed: true, jailLeft: 300 }] }; return policeMock; });
mockNuiCallback('rpc:police:release', () => { policeMock = { ...policeMock, near: [{ ...policeMock.near[0], jailed: false, jailLeft: 0 }] }; return policeMock; });
mockNuiCallback('rpc:police:fine', () => policeMock);
mockNuiCallback('rpc:ems:call', () => ({}));
// Abbigliamento e armeria (M5) per l'anteprima.
const clothSlots = [
  { id: 'maglia', label: 'Maglia o giacca', index: 63, prop: false, none: false, price: 25 },
  { id: 'sotto', label: 'Sotto la giacca', index: 61, prop: false, none: false, price: 12 },
  { id: 'braccia', label: 'Braccia', index: 53, prop: false, none: false, price: 10 },
  { id: 'pantaloni', label: 'Pantaloni', index: 55, prop: false, none: false, price: 30 },
  { id: 'scarpe', label: 'Scarpe', index: 57, prop: false, none: false, price: 45 },
  { id: 'collane', label: 'Collane e sciarpe', index: 59, prop: false, none: false, price: 20 },
  { id: 'cappello', label: 'Cappello', index: 65, prop: true, none: true, price: 15 },
  { id: 'occhiali', label: 'Occhiali', index: 67, prop: true, none: true, price: 15 },
];
const clothLook = () => Array.from({ length: 69 }, (_, i) => (i === 25 ? 0 : i === 53 || i === 55 || i === 57 || i === 61 || i === 63 ? 0 : i >= 65 ? -1 : i >= 29 && i < 53 ? -1 : 0)).join(',');
mockNuiCallback('rpc:cloth:list', () => ({ open: true, why: null, money, look: clothLook(), slots: clothSlots }));
mockNuiCallback('rpc:cloth:buy', () => ({ open: true, why: null, money: money - 150, look: clothLook(), slots: clothSlots }));
mockNuiCallback('rpc:cloth:buyAll', () => ({ open: true, why: null, money: money - 430, look: clothLook(), slots: clothSlots }));
mockNuiCallback('rpc:armory:list', () => ({
  open: true, why: null, money, licenseOn: true, licensed: false,
  items: [{ name: 'pistol', price: 1500, weapon: true }, { name: 'ammo', price: 30, weapon: false }, { name: 'repairkit', price: 80, weapon: false }, { name: 'smg', price: 6000, weapon: true }],
}));
mockNuiCallback('rpc:armory:buy', (d) => ({ open: true, why: null, money: money - ((d as { n: number }).n || 1) * 30, licenseOn: true, licensed: false, items: [{ name: 'pistol', price: 1500, weapon: true }, { name: 'ammo', price: 30, weapon: false }] }));
// Casa (M6) per l'anteprima del telefono e del pannello.
const casaMine = { id: 'bilocale', label: 'Bilocale a Vespucci', state: 'rented', since: 1700000000, until: 1700604800, left: 200000, rent: 200, buy: 55000, days: 7, inside: false };
const casaList = [
  { id: 'monolocale', label: 'Monolocale a Strawberry', rent: 75, buy: 30000, days: 3, mine: false, occupied: true, near: false, inside: false },
  { id: 'bilocale', label: 'Bilocale a Vespucci', rent: 200, buy: 55000, days: 7, mine: true, occupied: false, near: true, inside: false },
  { id: 'attico', label: 'Attico a Del Perro', rent: 600, buy: 0, days: 7, mine: false, occupied: false, near: false, inside: false },
  { id: 'villetta', label: 'Villetta a Rockford Hills', rent: 450, buy: 150000, days: 7, mine: false, occupied: false, near: false, inside: false },
];
mockNuiCallback('rpc:casa:info', () => ({ open: true, why: null, money, inside: '', mine: casaMine, houses: casaList }));
mockNuiCallback('rpc:casa:affitta', () => ({ open: true, why: null, money: money - 200, inside: '', mine: casaMine, houses: casaList }));
mockNuiCallback('rpc:casa:compra', () => ({ open: true, why: null, money: money - 55000, inside: '', mine: { ...casaMine, state: 'owned', left: 0, until: 0 }, houses: casaList }));
mockNuiCallback('rpc:casa:entra', () => ({ open: true, why: null, money, inside: 'bilocale', mine: { ...casaMine, inside: true }, houses: casaList.map((h) => h.id === 'bilocale' ? { ...h, inside: true } : h) }));
mockNuiCallback('rpc:casa:esci', () => ({ open: true, why: null, money, inside: '', mine: casaMine, houses: casaList }));
mockNuiCallback('rpc:casa:armadio', () => ({}));
// Telefono (M7): messaggi, rubrica, notifiche per l'anteprima.
const demoChat = (me: string, other: string, name: string) => ({
  me, other, name,
  messages: [
    { id: 1, from: other, to: me, text: 'Ciao, ci vediamo stasera in centro?', time: 1700000000, read: true },
    { id: 2, from: me, to: other, text: 'Va bene, alle 21 davanti al negozio.', time: 1700000060, read: true },
  ],
});
let demoContacts = [
  { cid: 'MRX88231', name: 'Marco Rossi', online: true },
  { cid: 'GNR55209', name: 'Giulia Neri', online: false },
];
let demoNotices = [
  { id: 3, time: 1700000300, when: '2023-11-14 22:00:00', kind: 'info', text: 'Messaggio da Marco Rossi: Ci vediamo stasera?', read: false },
  { id: 2, time: 1700000200, when: '2023-11-14 21:00:00', kind: 'warn', text: 'Nuova fattura #2: $ 250 — Multa divise', read: false },
  { id: 1, time: 1700000100, when: '2023-11-14 20:00:00', kind: 'money', text: '+$ 45  Stipendio', read: true },
];
mockNuiCallback('rpc:msg:inbox', () => ({ me: 'ABC12345', unread: 1, chats: [{ cid: 'MRX88231', name: 'Marco Rossi', last: 'Va bene, alle 21 davanti al negozio.', time: 1700000060, unread: 1 }] }));
mockNuiCallback('rpc:msg:chat', (d) => demoChat('ABC12345', String((d as { s: string }).s || 'MRX88231'), 'Marco Rossi'));
mockNuiCallback('rpc:msg:send', (d) => {
  const s = String((d as { s: string }).s ?? '|');
  const other = s.split('|')[0];
  const text = s.slice(other.length + 1);
  const base = demoChat('ABC12345', other, 'Marco Rossi');
  return { ...base, messages: [...base.messages, { id: 3, from: 'ABC12345', to: other, text, time: 1700000120, read: true }] };
});
mockNuiCallback('rpc:contact:list', () => ({ me: 'ABC12345', contacts: demoContacts }));
mockNuiCallback('rpc:contact:add', (d) => {
  const p = String((d as { s: string }).s ?? '').split('|');
  if (p[0]) demoContacts = [...demoContacts.filter((c) => c.cid !== p[0]), { cid: p[0], name: p[1] || p[0], online: false }];
  return { me: 'ABC12345', contacts: demoContacts };
});
mockNuiCallback('rpc:contact:remove', (d) => {
  const cid = String((d as { s: string }).s ?? '');
  demoContacts = demoContacts.filter((c) => c.cid !== cid);
  return { me: 'ABC12345', contacts: demoContacts };
});
mockNuiCallback('rpc:phone:call', () => ({}));
mockNuiCallback('rpc:phone:notices', () => ({ unread: demoNotices.filter((n) => !n.read).length, notices: demoNotices }));
mockNuiCallback('rpc:phone:noticesRead', (d) => {
  const id = Number((d as { n: number }).n) || 0;
  demoNotices = demoNotices.map((n) => (id === 0 || n.id === id ? { ...n, read: true } : n));
  return { unread: demoNotices.filter((n) => !n.read).length, notices: demoNotices };
});
// Attività (M8) per l'anteprima del pannello.
const crimRecipe = { id: 'bustina', name: 'Bustina pronta', seconds: 10, cost: 10, inputs: [{ item: 'canapa', label: 'Canapa', need: 3, have: 5 }], output: { item: 'bustina', label: 'Bustina pronta', qty: 1 }, can: true, why: null };
const crimBase = () => ({ open: true, why: null, money, crafting: null, harvest: null, recipes: [], sell: [] });
mockNuiCallback('rpc:crim:list', () => ({ ...crimBase(), spot: { id: 'laboratorio_rivera', kind: 'stazione', name: 'Laboratorio Rivera' }, recipes: [crimRecipe] }));
mockNuiCallback('rpc:crim:raccogli', () => ({ ...crimBase(), spot: { id: 'piantagione_nord', kind: 'raccolta', name: 'Piantagione Nord' }, harvest: { item: 'canapa', label: 'Canapa', quantity: 3, cooldownLeft: 45, capLeft: 12, have: 8 } }));
mockNuiCallback('rpc:crim:prepara', () => ({ ...crimBase(), spot: { id: 'laboratorio_rivera', kind: 'stazione', name: 'Laboratorio Rivera' }, crafting: { id: 'bustina', name: 'Bustina pronta', left: 10 }, recipes: [crimRecipe] }));
mockNuiCallback('rpc:crim:vendi', () => ({ ...crimBase(), money: money + 75, spot: { id: 'mercatino', kind: 'mercato', name: 'Mercato nero' }, sell: [{ item: 'bustina', label: 'Bustina pronta', price: 75, have: 2, can: true }] }));
mockNuiCallback('rpc:jobs:take', (d) => { Object.assign(jobs, { job: (d as { s: string }).s, grade: 0, done: 0, duty: false }); return { ...jobs }; });
mockNuiCallback('rpc:jobs:quit', () => { Object.assign(jobs, { job: null, grade: 0, done: 0, duty: false }); return { ...jobs }; });
mockNuiCallback('rpc:jobs:duty', () => { jobs.duty = !jobs.duty; return { ...jobs }; });
let money = 17450;
const PRICE: Record<string, number> = { water: 1, bread: 2, apple: 1, medkit: 40, backpack: 60, knife: 30, bat: 20, pistol: 400, ammo: 15, repairkit: 30 };
mockNuiCallback('rpc:shop:list', () => ({ open: true, why: null, money, items: Object.entries(PRICE).map(([name, price]) => ({ name, price })) }));
mockNuiCallback('rpc:shop:buy', (d) => { const { s, n } = d as { s: string; n: number }; money -= PRICE[s] * n; return { money }; });
mockNuiCallback('rpc:admin:players', () => ({
  players: ['Nico', 'Marco_Rossi', 'Giulia', 'Kevin'].map((name, i) => ({ id: i + 1, name, ping: 20 + i * 31, mode: ['lobby', 'arena', 'drift', 'arena'][i], money: 5500 + i * 1200 })),
}));

// Moderazione (M9) per l'anteprima del pannello admin.
let mockBans = [{ license: 'license:abc123', reason: 'Comportamento scorretto', created: 1700000000, when: '2026-01-01 10:00:00', expires: 1700604800, expiresWhen: '2026-01-08 10:00:00', permanent: false, by: 'admin' }];
mockNuiCallback('rpc:admin:bans', () => ({ now: 1700000000, bans: mockBans }));
mockNuiCallback('rpc:admin:ban', () => ({ now: 1700000000, bans: mockBans }));
mockNuiCallback('rpc:admin:unban', (d) => { mockBans = mockBans.filter((b) => b.license !== (d as { s: string }).s); return { now: 1700000000, bans: mockBans }; });
const mockReports = [{ id: 1, reporterCid: 'ABC12345', reporterName: 'Tony Marini', text: 'Un giocatore usa veicoli senza permesso in piazza.', created: 1700000000, when: '2026-01-01 10:00:00', state: 'open', closedBy: '', closedAt: 0, closedWhen: '', note: '' }];
mockNuiCallback('rpc:admin:reports', () => ({ open: mockReports.filter((r) => r.state === 'open').length, reports: mockReports }));
mockNuiCallback('rpc:admin:reportClose', (d) => { const r = mockReports.find((x) => x.id === (d as { n: number }).n); if (r) { r.state = 'closed'; r.closedBy = 'ABC12345'; r.closedWhen = '2026-01-01 10:05:00'; } return { open: mockReports.filter((r) => r.state === 'open').length, reports: mockReports }; });
let mockAllowed = [{ id: 'license:ok', name: 'Marco_Rossi', by: 'ABC12345', when: '2026-01-01 09:00:00' }];
const allowedList = () => ({ enabled: true, rules: 'licenza Rockstar + lista approvati', allowed: mockAllowed });
mockNuiCallback('rpc:admin:allowed', allowedList);
mockNuiCallback('rpc:admin:allow', (d) => { const [id, name = ''] = (d as { s: string }).s.split('|'); mockAllowed = [{ id, name, by: 'ABC12345', when: '2026-01-01 10:00:00' }, ...mockAllowed.filter((a) => a.id !== id)]; return allowedList(); });
mockNuiCallback('rpc:admin:disallow', (d) => { mockAllowed = mockAllowed.filter((a) => a.id !== (d as { s: string }).s); return allowedList(); });
mockNuiCallback('rpc:admin:log', () => [
  { seq: 9, time: 1700000000, when: '2026-01-01 10:00:00', who: 'ABC12345', action: 'guardia:creazione', detail: 'Kevin (id 4) ha creato un modello vietato: rhino [solo avviso]' },
]);
mockNuiCallback('rpc:admin:history', () => [
  { seq: 3, time: 1700000100, when: '2026-01-01 10:01:40', license: 'license:4f2a91c07be1', name: 'Luca_Neri', result: 'denied', detail: 'non approvato' },
  { seq: 2, time: 1700000000, when: '2026-01-01 10:00:00', license: 'license:abc123', name: 'Tony Marini', result: 'banned', detail: 'Comportamento scorretto' },
  { seq: 1, time: 1699990000, when: '2026-01-01 08:00:00', license: 'license:ok', name: 'Marco_Rossi', result: 'ok', detail: '' },
]);
mockNuiCallback('rpc:admin:characters', () => [{ seq: 1, time: 1700000000, when: '2026-01-01 10:00:00', cid: 'ABC12345', name: 'Tony Marini', license: 'license:ok', slot: 0 }]);
let mockResources = [
  { name: 'ench_core', state: 'started', protected: true },
  { name: 'ench_nui', state: 'started', protected: true },
  { name: 'ench_arena', state: 'started', protected: false },
  { name: 'ench_drift', state: 'stopped', protected: false },
];
mockNuiCallback('rpc:admin:resources', () => ({ resources: mockResources }));
mockNuiCallback('rpc:admin:resource', (d) => {
  const [action, name] = (d as { s: string }).s.split('|');
  mockResources = mockResources.map((r) => (r.name === name ? { ...r, state: action === 'stop' ? 'stopped' : 'started' } : r));
  return { resources: mockResources };
});
mockNuiCallback('rpc:admin:command', (d) => ({ output: 'modalità: Arena, Gungame, Duello, Drift\n1 Nico | Tony Marini | lobby | vivo=True\n(' + (d as { s: string }).s + ')' }));
const mockServer = {
  undo: '',
  weather: 'EXTRASUNNY',
  weathers: ['EXTRASUNNY', 'CLEAR', 'NEUTRAL', 'SMOG', 'FOGGY', 'OVERCAST', 'CLOUDS', 'CLEARING', 'RAIN', 'THUNDER', 'SNOW', 'BLIZZARD', 'SNOWLIGHT', 'XMAS', 'HALLOWEEN'],
  modes: [
    { id: 'lobby', label: 'Lobby', resource: '', live: true, groups: [{ id: 'spawn', name: 'Punto di partenza', kind: 'single', min: 0, points: [{ x: -1037.7, y: -2737.8, z: 20.2, h: 327 }] }] },
    { id: 'studio', label: 'Stanza personaggi', resource: '', live: true, groups: [{ id: 'spawn', name: 'Stanza personaggi', kind: 'single', min: 0, points: [{ x: 402.9, y: -996.8, z: -99, h: 180 }] }] },
    { id: 'rp', label: 'Full RP / Semi RP', resource: 'ench_rp', live: false, groups: [{ id: 'arrivo', name: 'Arrivo', kind: 'single', min: 0, points: [{ x: 195.2, y: -933.8, z: 30.7, h: 140 }] }, { id: 'ospedale', name: 'Ospedale', kind: 'single', min: 0, points: [{ x: 298.6, y: -584.5, z: 43.3, h: 70 }] }] },
    { id: 'arena', label: 'Arena', resource: 'ench_arena', live: false, groups: [{ id: '0', name: 'Grove Street', kind: 'list', min: 1, points: [{ x: 85.9, y: -1959.3, z: 21.1, h: 320 }, { x: 114.3, y: -1961, z: 21.3, h: 25 }] }] },
    { id: 'duello', label: 'Duello', resource: 'ench_duel', live: false, groups: [{ id: '0', name: 'Pista di Sandy Shores', kind: 'fixed', min: 0, points: [{ x: 1700, y: 3252, z: 41, h: 285 }, { x: 1745, y: 3264, z: 41.1, h: 105 }] }] },
    { id: 'gangwar', label: 'Gang War', resource: 'ench_gangwar', live: false, groups: [{ id: '0', name: 'Base Viola', kind: 'single', min: 0, points: [{ x: -14, y: -1441, z: 31.1, h: 180 }] }, { id: '1', name: 'Base Verdi', kind: 'single', min: 0, points: [{ x: 1138, y: -985, z: 46.1, h: 280 }] }] },
  ],
};
mockNuiCallback('rpc:admin:server', () => mockServer);
mockNuiCallback('rpc:admin:weather', (d) => { mockServer.weather = (d as { s: string }).s; return mockServer; });
mockNuiCallback('rpc:admin:spawn', (d) => { const [op, mode] = (d as { s: string }).s.split('|'); return Object.assign(mockServer, { undo: op === 'undo' ? '' : mode }); });
const staffAll = ['giocatori', 'economia', 'teletrasporto', 'noclip', 'moderazione', 'segnalazioni', 'accessi', 'note', 'comandi', 'risorse', 'server', 'permessi'];
let mockNoclip = false;
let mockStaff = [{ license: 'license:ok', name: 'Marco_Rossi', perms: ['giocatori', 'teletrasporto', 'segnalazioni'], all: false, by: 'ABC12345', since: 1700000000, when: '2026-01-01 10:00:00', online: true, id: 2 }];
const mockStaffState = () => ({
  staff: mockStaff,
  online: [
    { id: 1, name: 'Tony Marini', license: 'license:admin', role: 'owner', perms: staffAll, all: true },
    { id: 2, name: 'Marco_Rossi', license: 'license:ok', role: 'staff', perms: mockStaff.find((s) => s.license === 'license:ok')?.perms ?? [], all: false },
    { id: 3, name: 'Giulia', license: 'license:giulia', role: '', perms: [], all: false },
  ],
});
mockNuiCallback('rpc:admin:me', () => ({ owner: true, perms: staffAll, all: true, noclip: mockNoclip }));
mockNuiCallback('rpc:admin:noclip', () => ({ on: (mockNoclip = !mockNoclip) }));
mockNuiCallback('rpc:admin:tp', () => ({}));
mockNuiCallback('rpc:admin:back', () => ({}));
mockNuiCallback('waypoint', () => ({ ok: true, x: 215.0, y: -810.0, z: 30.7 }));
mockNuiCallback('rpc:admin:staff', () => mockStaffState());
mockNuiCallback('rpc:admin:staffSet', (d) => {
  const [license, packed] = (d as { s: string }).s.split('|');
  const online = mockStaffState().online.find((o) => o.license === license);
  const perms = packed === '*' ? staffAll : packed.split(',').filter(Boolean);
  const entry = { license, name: online?.name ?? 'Giocatore', perms, all: packed === '*', by: 'ABC12345', since: 1700000000, when: '2026-01-01 10:00:00', online: !!online, id: online?.id ?? 0 };
  mockStaff = [...mockStaff.filter((s) => s.license !== license), entry];
  return mockStaffState();
});
mockNuiCallback('rpc:admin:staffRemove', (d) => { mockStaff = mockStaff.filter((s) => s.license !== (d as { s: string }).s); return mockStaffState(); });

const MALE = [0, 21, 0, 50, 50, ...Array(20).fill(0), 2, 0, 0, 0, -1, 100, 0, -1, 100, 0, 0, 100, 0, ...Array(5).fill([-1, 100, 0]).flat(), 0, 0, 1, 0, 1, 0, 0, 0, 15, 0, 0, 0, -1, 0, -1, 0];
const FEMALE = MALE.map((v, i) => (i === 0 ? 1 : i === 25 ? 4 : v));
const chars = [
  { slot: 0, name: 'Tony Marini', cash: 12450, bank: 5000, kills: 31, deaths: 12, xp: 9120, look: MALE.join(',') },
  { slot: 1, name: 'Sara Conti', cash: 820, bank: 9300, kills: 8, deaths: 15, xp: 4100, look: FEMALE.join(',') },
  null,
];
mockNuiCallback('rpc:char:list', () => ({ max: 3, look: chars[0]!.look, first: 'Tony', last: 'Marini', maleLook: MALE.join(','), femaleLook: FEMALE.join(','), slots: chars }));
mockNuiCallback('rpc:char:play', () => { location.hash = 'game'; return {}; });
mockNuiCallback('rpc:char:create', () => { location.hash = 'game'; return {}; });
mockNuiCallback('rpc:char:edit', () => { location.hash = 'creator'; return {}; });
mockNuiCallback('rpc:char:skin', () => { location.hash = 'game'; return {}; });
mockNuiCallback('rpc:char:switch', () => { location.hash = 'characters'; return {}; });
mockNuiCallback('look', (d) => { window.dispatchEvent(new CustomEvent('dev-look', { detail: (d as { look: string }).look })); return { ok: true }; });
mockNuiCallback('camera', (d) => { window.dispatchEvent(new CustomEvent('dev-camera', { detail: (d as { part: string }).part })); return { ok: true }; });

const slots: (ItemStack | null)[] = Array(40).fill(null);
[['phone', 1], ['water', 3], ['bread', 3], ['medkit', 1], ['apple', 6]].forEach(([name, count], i) => (slots[i] = { name: name as string, count: count as number }));
slots[8] = { name: 'backpack', count: 1 };
slots[9] = { name: 'lockpick', count: 2, label: 'Grimaldello', grams: 160, usable: true, about: 'Oggetto aggiunto da un altro script. Per aprire le serrature.' };
slots[10] = { name: 'knife', count: 1, wear: 38 };
slots[11] = { name: 'repairkit', count: 1 };
const G: Record<string, number> = { water: 500, bread: 300, apple: 200, medkit: 1200, phone: 200, backpack: 2000, bat: 1000, knife: 300, repairkit: 800, pistol: 1100, ammo: 400 };
const fill = (n: number, items: ItemStack[]) => { const l: (ItemStack | null)[] = Array(n).fill(null); items.forEach((x, i) => (l[i] = x)); return l; };
const boxes = {
  trunk: { label: 'Baule', temporary: false, maxGrams: 80000, slots: fill(30, [{ name: 'bread', count: 12 }, { name: 'medkit', count: 4 }, { name: 'bat', count: 1, wear: 82 }, { name: 'tanica', count: 2, label: 'Tanica', grams: 9000, about: '' }]) },
  deposit: { label: 'Deposito personale', temporary: false, maxGrams: 100000, slots: fill(40, [{ name: 'pistol', count: 1, wear: 12 }, { name: 'ammo', count: 10 }, { name: 'ammo', count: 6 }, { name: 'water', count: 20 }]) },
};
let open: keyof typeof boxes | null = null;
const weigh = (l: (ItemStack | null)[]) => l.reduce((s, x) => s + (x ? (x.grams ?? G[x.name] ?? 0) * x.count : 0), 0);
mockNuiCallback('rpc:jobs:stash', () => { location.hash = 'deposit'; return {}; });
mockNuiCallback('rpc:inv:put', (d) => {
  const [a, i, b, j, n, name] = (d as { s: string }).s.split('|');
  const list = (x: string) => (x === 'b' || !open ? slots : boxes[open].slots);
  const [from, to] = [list(a), list(b)];
  const item = from[+i]!;
  const count = +n || item.count;
  const at = +j >= 0 ? +j : Math.max(to.findIndex((x) => x?.name === name), to.findIndex((x, k) => !x && to.findIndex((y) => y?.name === name) < 0 && k >= 0));
  const there = to[at];
  if (there && there.name !== name) { from[+i] = there; to[at] = item; }
  else { to[at] = { ...item, count: count + (there?.count ?? 0) }; from[+i] = count < item.count ? { ...item, count: item.count - count } : null; }
  return bag();
});
const bag = () => ({ slots: [...slots], box: open && { ...boxes[open], slots: [...boxes[open].slots], grams: weigh(boxes[open].slots) }, grams: slots.reduce((s, x) => s + (x ? (x.grams ?? G[x.name] ?? 0) * x.count : 0), 0), maxGrams: slots.some((x) => x?.name === 'backpack') ? 45000 : 30000 });
mockNuiCallback('rpc:inv:get', bag);
mockNuiCallback('rpc:inv:move', (d) => {
  const n = (d as { n: number }).n;
  const [a, b] = [Math.floor(n / 100), n % 100];
  if (slots[a]?.name === slots[b]?.name) { slots[b] = { ...slots[b]!, count: slots[b]!.count + slots[a]!.count }; slots[a] = null; }
  else [slots[a], slots[b]] = [slots[b], slots[a]];
  return bag();
});
mockNuiCallback('rpc:inv:use', (d) => {
  const n = (d as { n: number }).n;
  const s = slots[n];
  if (s?.name === 'phone') location.hash = 'phone';
  else if (s) slots[n] = s.count > 1 ? { ...s, count: s.count - 1 } : null;
  return bag();
});
mockNuiCallback('rpc:inv:drop', (d) => { slots[(d as { n: number }).n] = null; return bag(); });
mockNuiCallback('rpc:chat:send', (d) => { debugMessage({ action: 'chat', from: 'Nico', id: 1, admin: true, kind: (d as { s: string }).s.startsWith('/l ') ? 'job' : 'all', text: (d as { s: string }).s.replace(/^(\/l |\/\/)/, '') }); return {}; });

export type Scene = 'loading' | 'characters' | 'creator' | 'inventory' | 'chat' | 'game' | 'drift' | 'dead' | 'modes' | 'phone' | 'admin'
  | 'lobby' | 'enter' | 'hurt' | 'win' | 'level' | 'rp' | 'city' | 'shop' | 'screens' | 'pause' | 'jobs' | 'work' | 'trunk' | 'deposit' | 'guide';
const MENUS: Scene[] = ['guide', 'characters', 'inventory', 'chat', 'modes', 'phone', 'admin', 'rp', 'shop', 'pause', 'jobs'];
const NO_MATCH: Scene[] = ['guide', 'characters', 'creator', 'inventory', 'trunk', 'deposit', 'chat', 'phone', 'rp', 'shop', 'lobby', 'city', 'screens', 'pause', 'jobs', 'work'];
let chatted = false;
let timers: number[] = [];
const later = (ms: number, f: () => void) => timers.push(window.setTimeout(f, ms));

/** Mette la NUI in una situazione di gioco finta. */
export function showScene(scene: Scene): void {
  timers.forEach(clearTimeout);
  timers = [];
  useUi.setState({ moments: [], welcome: null, notices: [], kills: [], announce: null });
  const car = scene === 'drift';
  const city = ['city', 'shop', 'jobs', 'work', 'pause', 'trunk', 'deposit'].includes(scene);
  open = scene === 'trunk' || scene === 'deposit' ? scene : null;
  const mode = car ? 'drift' : city ? 'rpsemi' : ['guide', 'inventory', 'phone', 'chat', 'lobby', 'rp', 'screens'].includes(scene) ? 'lobby' : 'arena';
  const stats = { action: 'stats', id: 1, cash: 12450, bank: 5000, kills: 31, deaths: 12, name: 'Tony Marini', mode, xp: 9120, wins: 4, drift: 7725, food: 64, water: 41, job: city ? 'taxi' : '', msgUnread: 1, noticesUnread: 2 };
  const hud = { action: 'hud', health: scene === 'dead' ? 0 : 100, armor: scene === 'dead' || city || mode === 'lobby' ? 0 : 100, clip: car || mode === 'lobby' || city ? -1 : 24, reserve: 180, inVehicle: car, speed: 148, rpm: 72, gear: 4 };
  debugMessage(stats);
  debugMessage({ action: 'hudVisible', visible: !['characters', 'creator', 'loading', 'screens'].includes(scene) });
  debugMessage({ action: 'setMenu', menu: scene === 'creator' ? 'creator' : open ? 'inventory' : MENUS.includes(scene) ? scene : null });
  debugMessage({ action: 'bag', bag: bag() });
  debugMessage(hud);
  debugMessage({ action: 'match', match: NO_MATCH.includes(scene) ? null : car
    ? { title: 'Drift', sub: 'Miglior derapata', seconds: -1, rows: [{ id: 3, name: 'Giulia', value: '9310' }, { id: 1, name: 'Nico', value: '7725' }] }
    : { title: 'Arena PvP', sub: 'Grove Street', seconds: 412, rows: [{ id: 2, name: 'Marco_Rossi', value: '14' }, { id: 1, name: 'Nico', value: '11' }, { id: 3, name: 'Giulia', value: '9' }] } });
  debugMessage({ action: 'drift', score: 4820, mult: 3, active: car });
  if (scene === 'dead') debugMessage({ action: 'death', by: 'Marco_Rossi' });
  else debugMessage({ action: 'spawned' });

  if (scene === 'lobby') later(200, () => debugMessage({ action: 'welcome', name: 'Tony Marini', xp: 9120, kills: 31, deaths: 12, wins: 4, drift: 7725, rank: 2, of: 48 }));
  if (scene === 'enter') later(200, () => debugMessage({ action: 'announce', kind: 'enter', title: 'Arena PvP', sub: 'Grove Street, vince chi arriva a 25', ms: 3500 }));
  if (scene === 'win') later(200, () => debugMessage({ action: 'announce', kind: 'win', title: 'Hai vinto', sub: '+500 esperienza', ms: 5000 }));
  if (scene === 'level') later(200, () => debugMessage({ action: 'announce', kind: 'level', title: 'Livello 9', sub: 'Premio: $ 90', ms: 4500 }));
  if (scene === 'work') {
    debugMessage({ action: 'match', match: { title: 'Tassista', sub: 'Porta il cliente a destinazione', seconds: -1, rows: [] } });
    later(1500, () => debugMessage({ action: 'notify', kind: 'money', text: '+$28  Tassista' }));
    later(1600, () => debugMessage({ action: 'xp', amount: 15, why: 'Tassista' }));
    later(2600, () => debugMessage({ action: 'announce', kind: 'level', title: 'Tassista esperto', sub: 'Promozione: Tassista', ms: 4000 }));
  }
  if (scene === 'city') {
    later(300, () => debugMessage({ action: 'notify', kind: 'money', text: '+$45  Stipendio' }));
    later(1500, () => debugMessage({ ...stats, food: 99, water: 41 }));
    later(3500, () => debugMessage({ ...stats, food: 99, water: 14 }));
  }
  // Colpi uno dopo l'altro: prima si rompe il giubbotto, poi il cuore accelera.
  if (scene === 'hurt') [[100, 62], [100, 28], [100, 0], [66, 0], [38, 0], [16, 0]].forEach(([health, armor], i) => later(700 + i * 1300, () => debugMessage({ ...hud, health, armor })));
  if (scene === 'chat' && !chatted) {
    chatted = true;
    debugMessage({ action: 'chat', from: 'Marco_Rossi', id: 2, admin: false, kind: 'all', text: 'qualcuno per un duello?' });
    debugMessage({ action: 'chat', from: 'Giulia', id: 3, admin: false, kind: 'all', text: 'arrivo, finisco la partita in arena' });
    debugMessage({ action: 'chat', from: 'Nico', id: 1, admin: true, kind: 'all', text: 'stasera alle 21 Gang War, ci siete?' });
  }
  if (scene === 'game') {
    debugMessage({ action: 'kill', killer: 'Nico', victim: 'Giulia', weapon: 'Carabina', killerId: 1, victimId: 3 });
    debugMessage({ action: 'kill', killer: 'Marco_Rossi', victim: 'Kevin', weapon: 'Coltello', killerId: 2, victimId: 4 });
    debugMessage({ action: 'notify', kind: 'money', text: '+$10  Eliminazione' });
    debugMessage({ action: 'xp', amount: 100, why: 'Eliminazione' });
    later(1200, () => debugMessage({ ...hud, armor: 46 }));
    later(2600, () => debugMessage({ ...hud, armor: 46, health: 72 }));
  }
}
