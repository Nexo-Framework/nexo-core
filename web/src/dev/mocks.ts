import { useProfile } from '../modules/aim/profile';
import type { Bag, ItemStack } from '../lib/types';
import { debugMessage, mockNuiCallback } from '../lib/nui';
import { useUi } from '../store/ui';

// Simula il gioco con `npm run dev`. Menu dall'URL: ?menu=modes | phone | admin
mockNuiCallback('rpc:modes:list', () => ({
  current: 'lobby',
  online: 34,
  modes: [
    { id: 'arena', label: 'Arena PvP', desc: 'Tutti contro tutti. Vince chi arriva a 25 eliminazioni.', max: 24, players: 6 },
    { id: 'gungame', label: 'Gungame', desc: "Ogni eliminazione ti dà l'arma successiva. Col coltello rubi un livello.", max: 24, players: 3 },
    { id: 'drift', label: 'Drift', desc: "Guida libera all'aeroporto. Derapa a lungo per moltiplicare i punti.", max: 24, players: 0 },
    { id: 'gangwar', label: 'Gang War', desc: 'Viola, Verdi o Rossi: scegli la banda, parti con i tuoi uomini e prendi le zone degli altri.', max: 32, players: 8 },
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
mockNuiCallback('rpc:dealer:buyHere', () => ({}));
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
const mockJobs: Record<number, { job: string; grade: number }> = {};
mockNuiCallback('rpc:jobs:admin', (d) => { const [id, job, grade] = (d as { s: string }).s.split(' '); mockJobs[Number(id)] = { job: job === 'nessuno' ? '' : job, grade: Number(grade ?? 0) }; return { output: `#${id}: ${job} ${grade ?? ''}` }; });
mockNuiCallback('rpc:admin:players', () => ({
  players: ['Nico', 'Marco_Rossi', 'Giulia', 'Kevin'].map((name, i) => ({ id: i + 1, name, ping: 20 + i * 31, mode: ['lobby', 'arena', 'drift', 'arena'][i], money: 5500 + i * 1200, ...mockJobs[i + 1] })),
  jobs: [{ id: 'taxi', label: 'Tassista', grades: ['Principiante', 'Tassista esperto', 'Responsabile'] }, { id: 'cyber', label: 'Cyber Bar', grades: ['Barman', 'Ballerina', 'Vicecapo', 'Capo'] }],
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
const mockUpdate = { alive: true, ready: true, busy: false, last: '', ok: true };
mockNuiCallback('rpc:admin:resources', () => ({ resources: mockResources, update: mockUpdate }));
mockNuiCallback('rpc:admin:update', () => { mockUpdate.ready = false; mockUpdate.last = 'Aggiornamento fatto: ench_nui, ench_arena.'; return { resources: mockResources, update: mockUpdate }; });
mockNuiCallback('rpc:admin:resource', (d) => {
  const [action, name] = (d as { s: string }).s.split('|');
  mockResources = mockResources.map((r) => (r.name === name ? { ...r, state: action === 'stop' ? 'stopped' : 'started' } : r));
  return { resources: mockResources, update: mockUpdate };
});
mockNuiCallback('rpc:admin:command', (d) => ({ output: 'modalità: Arena, Gungame, Duello, Drift\n1 Nico | Tony Marini | lobby | vivo=True\n(' + (d as { s: string }).s + ')' }));
const mockServer = {
  undo: '',
  weather: 'EXTRASUNNY',
  clock: 43200,
  clockRuns: false,
  weathers: ['EXTRASUNNY', 'CLEAR', 'NEUTRAL', 'SMOG', 'FOGGY', 'OVERCAST', 'CLOUDS', 'CLEARING', 'RAIN', 'THUNDER', 'SNOW', 'BLIZZARD', 'SNOWLIGHT', 'XMAS', 'HALLOWEEN'],
  modes: [
    { id: 'lobby', label: 'Lobby', resource: '', live: true, groups: [{ id: 'spawn', name: 'Punto di partenza', kind: 'single', min: 0, points: [{ x: -1037.7, y: -2737.8, z: 20.2, h: 327 }] }] },
    { id: 'studio', label: 'Stanza personaggi', resource: '', live: true, groups: [{ id: 'spawn', name: 'Stanza personaggi', kind: 'single', min: 0, points: [{ x: 402.9, y: -996.8, z: -99, h: 180 }] }] },
    { id: 'rp', label: 'Full RP / Semi RP', resource: 'ench_rp', live: false, groups: [{ id: 'arrivo', name: 'Arrivo', kind: 'single', min: 0, points: [{ x: 195.2, y: -933.8, z: 30.7, h: 140 }] }, { id: 'ospedale', name: 'Ospedale', kind: 'single', min: 0, points: [{ x: 298.6, y: -584.5, z: 43.3, h: 70 }] }] },
    { id: 'arena', label: 'Arena', resource: 'ench_arena', live: false, groups: [{ id: '0', name: 'Grove Street', kind: 'list', min: 1, points: [{ x: 85.9, y: -1959.3, z: 21.1, h: 320 }, { x: 114.3, y: -1961, z: 21.3, h: 25 }] }] },
    { id: 'duello', label: 'Duello', resource: 'ench_duel', live: false, groups: [{ id: '0', name: 'Pista di Sandy Shores', kind: 'fixed', min: 0, points: [{ x: 1700, y: 3252, z: 41, h: 285 }, { x: 1745, y: 3264, z: 41.1, h: 105 }] }] },
    { id: 'gangwar', label: 'Gang War', resource: 'ench_gangwar', live: false, groups: [{ id: '0', name: 'Base Viola', kind: 'single', min: 0, points: [{ x: -14, y: -1441, z: 31.1, h: 180 }] }, { id: '1', name: 'Base Verdi', kind: 'single', min: 0, points: [{ x: 1138, y: -985, z: 46.1, h: 280 }] }, { id: '2', name: 'Base Rossi', kind: 'single', min: 0, points: [{ x: 489.5, y: -1782.4, z: 27.8, h: 286 }] }] },
  ],
};
mockNuiCallback('rpc:admin:server', () => mockServer);
mockNuiCallback('rpc:admin:weather', (d) => { mockServer.weather = (d as { s: string }).s; return mockServer; });
mockNuiCallback('rpc:admin:clock', (d) => { const [h, m, run] = (d as { s: string }).s.split(/[:|]/).map(Number); return { ...Object.assign(mockServer, { clock: h * 3600 + m * 60, clockRuns: run === 1 }) }; });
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
const mockFx = { in: 0, out: 1 };
mockNuiCallback('noclipFx', (d) => ({ ...Object.assign(mockFx, d) }));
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

const MALE = [0, 21, 0, 50, 50, ...Array(20).fill(0), 2, 0, 0, 0, -1, 100, 0, -1, 100, 0, 0, 100, 0, ...Array(5).fill([-1, 100, 0]).flat(), 0, 0, 1, 0, 1, 0, 0, 0, 15, 0, 0, 0, -1, 0, -1, 0, ...Array(5).fill([-1, 100, 0]).flat(), -1, 0, -1, 0, -1, 0, 0, 14];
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
mockNuiCallback('zoom', () => ({ ok: true }));
mockNuiCallback('camera', (d) => { window.dispatchEvent(new CustomEvent('dev-camera', { detail: (d as { part: string }).part })); return { ok: true }; });

const slots: (ItemStack | null)[] = Array(40).fill(null);
[['phone', 1], ['water', 3], ['bread', 3], ['medkit', 1], ['apple', 6]].forEach(([name, count], i) => (slots[i] = { name: name as string, count: count as number }));
slots[8] = { name: 'backpack', count: 1 };
slots[9] = { name: 'lockpick', count: 2, label: 'Grimaldello', grams: 160, usable: true, about: 'Oggetto aggiunto da un altro script. Per aprire le serrature.' };
slots[10] = { name: 'knife', count: 1, wear: 38 };
slots[11] = { name: 'repairkit', count: 1 };
slots[14] = { name: 'money_case', count: 1 };
slots[15] = { name: 'coffee', count: 2 };
slots[37] = { name: 'radio', count: 1 };
slots[38] = { name: 'id_card', count: 1 };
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
mockNuiCallback('rpc:inv:sort', () => { const l = slots.slice(6, 36).filter(Boolean); for (let i = 6; i < 36; i++) slots[i] = l[i - 6] ?? null; return bag(); });
mockNuiCallback('rpc:inv:near', () => ({ players: [{ id: 7, name: 'Marta Riva' }, { id: 9, name: 'Leo Conti' }] }));
mockNuiCallback('rpc:inv:give', (d) => { for (const t of (d as { s: string }).s.split('|')[1]!.split(',')) { const [i, n] = t.split(':').map(Number); const x = slots[i!]!; slots[i!] = x.count > n! ? { ...x, count: x.count - n! } : null; } return bag(); });
mockNuiCallback('rpc:inv:hand', (d) => { const i = +(d as { s: string }).s.split('|')[0]!; inHand = slots[i] ?? null; slots[i] = null; return bag(); });
mockNuiCallback('rpc:inv:store', () => { slots[slots.findIndex((x) => !x)] = inHand; inHand = null; return bag(); });
// Laboratorio della lobby: borsa e cassa finte.
const lab = { on: false, discover: true, pockets: true, known: new Set<number>(), bag: fill(40, [{ name: 'water', count: 2 }, { name: 'bandage', count: 3 }, { name: 'radio', count: 1 }]), box: fill(30, []) };
const labFill = () => { lab.known.clear(); lab.box = fill(30, []); ([['bread', 3], ['gold_bar', 1], ['medkit', 1], ['pistol', 1], ['money_case', 1], ['snack', 4], ['ammo', 5], ['knife', 1]] as const).forEach(([name, count], i) => (lab.box[(i * 7) % 20] = { name, count })); };
const labBag = (): Bag => ({ slots: [...lab.bag], grams: weigh(lab.bag), maxGrams: 30000, give: null, ground: false, hand: null, pocketGrams: lab.pockets ? 1500 : 0, lab: { discover: lab.discover, pockets: lab.pockets, editor: true },
  box: { label: 'Cassa di prova', temporary: false, maxGrams: 80000, grams: weigh(lab.box), slots: lab.box.map((x, i) => (x && lab.discover && !lab.known.has(i) ? { name: '?', count: 1, hidden: ['gold_bar', 'money_case'].includes(x.name) ? 1200 : 400 } : x)) } });
mockNuiCallback('rpc:lab:get', () => { if (!lab.on) { lab.on = true; labFill(); } return labBag(); });
mockNuiCallback('rpc:lab:new', () => { labFill(); return labBag(); });
mockNuiCallback('rpc:lab:sort', () => labBag());
mockNuiCallback('rpc:lab:exam', (d) => { lab.known.add((d as { n: number }).n); return labBag(); });
mockNuiCallback('rpc:lab:set', (d) => { const { s, n } = d as { s: string; n: number }; if (s === 'scoperta') { lab.discover = n === 1; lab.known.clear(); } else lab.pockets = n === 1; return labBag(); });
mockNuiCallback('rpc:lab:put', (d) => {
  const [a, i, b, j] = (d as { s: string }).s.split('|'); const from = a === 'b' ? lab.bag : lab.box, to = b === 'b' ? lab.bag : lab.box;
  const at = +j! >= 0 ? +j! : to.findIndex((x, k) => !x && (b === 's' || k >= 6)); [from[+i!], to[at]] = [to[at] ?? null, from[+i!] ?? null]; if (b === 's') lab.known.add(at); return labBag();
});
mockNuiCallback('openMenu', (d) => { location.hash = (d as { menu: string }).menu; return { ok: true }; });
mockNuiCallback('handPreview', (d) => ({ ok: true, model: !(d as { values: string }).values.endsWith('sbagliato') }));
const poses = (['bread', 'water', 'coffee', 'soda', 'snack', 'nexo_ipa'] as const).map((x) => ({ id: 'u:' + x, name: x as string, label: { bread: 'Panino', water: 'Acqua', coffee: 'Caffè', soda: 'Bibita', snack: 'Barretta', nexo_ipa: 'NEXO IPA' }[x], values: '0.03;0.03;0.02;0;0;-1.5;L;', defaults: '0.03;0.03;0.02;0;0;-1.5;L;', model: 'prop_ld_flow_bottle', changed: x === 'coffee' }))
  .concat(['medkit', 'radio', 'gold_bar'].map((x) => ({ id: 'h:' + x, name: x, label: x, values: '0;0;0;0;0;0;R;', defaults: '0;0;0;0;0;0;R;', model: 'prop_ld_health_pack', changed: false })));
mockNuiCallback('rpc:admin:handList', () => ({ items: poses }));
mockNuiCallback('rpc:admin:handSave', (d) => { const [id, v] = (d as { s: string }).s.split('|'); const p = poses.find((x) => x.id === id)!; p.values = v!; p.changed = v !== p.defaults; return { items: [...poses] }; });
let inHand: ItemStack | null = null;
const bag = (): Bag => ({ give: open ? 'many' : 'hand', ground: true, hand: inHand, slots: [...slots], box: open && { ...boxes[open], slots: [...boxes[open].slots], grams: weigh(boxes[open].slots) }, grams: slots.reduce((s, x) => s + (x ? (x.grams ?? G[x.name] ?? 0) * x.count : 0), 0), maxGrams: slots.some((x) => x?.name === 'backpack') ? 45000 : 30000 });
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
  | 'race' | 'gungame' | 'duel' | 'lobby' | 'enter' | 'hurt' | 'win' | 'level' | 'rp' | 'city' | 'shop' | 'screens' | 'pause' | 'notify' | 'jobs' | 'work' | 'trunk' | 'deposit' | 'lab' | 'handedit' | 'guide' | 'aimlab' | 'aimrun' | 'ipower' | 'ipowerrun' | 'ipowerring' | 'ipowerguide' | 'rush' | 'raid' | 'royale' | 'zombie' | 'sport' | 'sporttrain' | 'radio' | 'tuner' | 'mirino' | 'wheel' | 'scope' | 'gps' | 'photo' | 'gallery' | 'mirapp' | 'dealer' | 'visuals' | 'hub' | 'pad' | 'adminquick' | 'driftguide' | 'deathcam' | 'killguide' | 'raidphone' | 'wheelmany' | 'turf' | 'turftake' | 'gangpick' | 'zombieguide' | 'pvp' | 'pvpsquadre';
const MENUS: Scene[] = ['lab', 'handedit', 'guide', 'characters', 'inventory', 'chat', 'modes', 'phone', 'admin', 'adminquick', 'rp', 'shop', 'pause', 'notify', 'jobs', 'aimlab', 'ipower', 'radio', 'mirino', 'dealer', 'gangpick', 'pvp', 'pvpsquadre'];
/** Schermate delle modalita' portate da ENCH 2 e la modalita' in cui si vedono. */
const PLAY: Partial<Record<Scene, string>> = { inventory: 'rpfull', aimlab: 'aimlab', aimrun: 'aimlab', ipower: 'ipower', ipowerrun: 'ipower', ipowerring: 'ipower', ipowerguide: 'ipower', rush: 'rush', raid: 'extraction', royale: 'battleroyale', zombie: 'survival', sport: 'sport', sporttrain: 'sport', tuner: 'rpsemi', driftguide: 'drift', deathcam: 'gangwar', killguide: 'gangwar', raidphone: 'gangwar', wheelmany: 'gangwar', turf: 'gangwar', turftake: 'gangwar', gangpick: 'gangwar', zombieguide: 'survival', pvp: 'pvp', pvpsquadre: 'pvpsquadre' };
const NO_MATCH: Scene[] = ['lab', 'handedit', 'guide', 'characters', 'creator', 'inventory', 'trunk', 'deposit', 'chat', 'phone', 'rp', 'shop', 'lobby', 'city', 'screens', 'pause', 'jobs', 'work', 'aimlab', 'aimrun', 'ipower', 'ipowerrun', 'ipowerring', 'rush', 'raid', 'royale', 'zombie', 'sport', 'sporttrain', 'radio', 'tuner', 'mirino', 'scope', 'gps', 'photo', 'gallery', 'mirapp', 'dealer', 'visuals', 'hub', 'pad'];
// Posizione e visuali finte.
let mockPin = { pin: true, pinX: 320, pinY: 180 };
const sendGps = () => debugMessage({ action: 'gps', x: 60, y: -760, heading: 330, ...mockPin });
mockNuiCallback('gps', (d) => { if ((d as { on: boolean }).on) sendGps(); return { ok: true }; });
mockNuiCallback('gpsPin', (d) => { const p = d as { on: boolean; x?: number; y?: number }; mockPin = { pin: p.on, pinX: p.x ?? 0, pinY: p.y ?? 0 }; sendGps(); return { ok: true }; });
mockNuiCallback('torch', (d) => { const on = (d as { on: boolean }).on; debugMessage({ action: 'torch', on }); return { ok: true, on }; });
mockNuiCallback('photoMode', (d) => { debugMessage({ action: 'photo', on: (d as { on: boolean }).on, selfie: false, zoom: 10, shots: 0 }); return { ok: true }; });
const mockViews = { weapons: { WEAPON_CARBINERIFLE: { back: -0.22, side: 0, up: 0.065, fov: 46 } }, vehicle: { enabled: true, distance: 2, height: 0.1, fov: 55, lengthFactor: 0.9, pivotHeight: 1, elevation: 3, lookAhead: 14, lookUp: -0.3 }, topdown: { height: 35, fov: 50, tilt: -89.5 } };
mockNuiCallback('mod', (d) => {
  const m = d as { mod: string; do: string; text: string };
  if (m.mod === 'tachimetri' || m.mod === 'nos') console.debug(m.mod, m.do, m.text);
  if (m.mod === 'camera' && m.do === 'open') debugMessage({ action: 'visuals', config: mockViews, sights: 'pistol -0.35 0 0.03 52\nrifle -0.22 0 0.065 46', weapon: '2210333304', first: true });
  if (m.mod === 'camera' && m.do === 'save') debugMessage({ action: 'visualsSaved', ok: true, text: 'Visuali salvate per tutti' });
  return { ok: true };
});
let chatted = false;
let timers: number[] = [];
const later = (ms: number, f: () => void) => timers.push(window.setTimeout(f, ms));

/** Mette la NUI in una situazione di gioco finta. */
export function showScene(scene: Scene): void {
  timers.forEach(clearTimeout);
  timers = [];
  useUi.setState({ moments: [], welcome: null, notices: [], kills: [], announce: null });
  const car = scene === 'drift' || scene === 'race';
  const city = ['city', 'shop', 'jobs', 'work', 'pause', 'trunk', 'deposit'].includes(scene);
  open = scene === 'trunk' || scene === 'deposit' ? scene : null;
  const mode = PLAY[scene] ?? (NO_MATCH.slice(-7).includes(scene) ? 'lobby' : car ? 'drift' : city ? 'rpsemi' : ['lab', 'handedit', 'guide', 'inventory', 'phone', 'chat', 'lobby', 'rp', 'screens'].includes(scene) ? 'lobby' : 'arena');
  const stats = { action: 'stats', id: 1, cash: 12450, bank: 5000, kills: 31, deaths: 12, name: 'Tony Marini', mode, xp: 9120, wins: 4, drift: 7725, food: 64, water: 41, job: city ? 'taxi' : '', msgUnread: 1, noticesUnread: 2 };
  const hud = { action: 'hud', health: scene === 'dead' || scene === 'deathcam' ? 0 : 100, armor: scene === 'dead' || city || mode === 'lobby' ? 0 : 100, clip: car || mode === 'lobby' || city || scene === 'ipowerrun' || scene === 'ipowerring' || scene === 'tuner' ? -1 : 24, reserve: 180, inVehicle: car || scene === 'ipowerrun' || scene === 'ipowerring' || scene === 'tuner', speed: 148, rpm: 72, gear: 4, angle: car ? 42 : 0, handbrake: car };
  debugMessage(stats);
  debugMessage({ action: 'hudVisible', visible: !['characters', 'creator', 'loading', 'screens'].includes(scene) });
  debugMessage({ action: 'setMenu', menu: ['gps', 'photo', 'gallery', 'mirapp', 'raidphone'].includes(scene) ? 'phone' : scene === 'visuals' ? 'admin' : scene === 'pad' ? 'modes' : scene === 'driftguide' || scene === 'killguide' || scene === 'zombieguide' || scene === 'ipowerguide' ? 'guide' : scene === 'creator' ? 'creator' : open ? 'inventory' : MENUS.includes(scene) ? scene : null });
  debugMessage({ action: 'noclip', on: scene === 'adminquick', step: 5, max: 8, speed: 126 });
  debugMessage({ action: 'bag', bag: bag() });
  debugMessage(hud);
  debugMessage({ action: 'match', match: NO_MATCH.includes(scene) ? null : car
    ? { title: 'Drift', sub: 'Miglior derapata', seconds: -1, rows: [{ id: 3, name: 'Giulia', value: '9310' }, { id: 1, name: 'Nico', value: '7725' }] }
    : { title: 'Arena PvP', sub: 'Grove Street', seconds: 412, rows: [{ id: 2, name: 'Marco_Rossi', value: '14' }, { id: 1, name: 'Nico', value: '11' }, { id: 3, name: 'Giulia', value: '9' }] } });
  debugMessage({ action: 'drift', score: 4820, mult: 3, active: car });
  if (car) debugMessage({ action: 'driftCar', nos: 67, boost: scene === 'race', turbo: true, tyres: [68, 72, 104, 118] });
  debugMessage({ action: 'race', race: scene !== 'race' ? null : { phase: 'run', wait: 0, position: 2, racers: 3, lap: 2, laps: 3, checkpoint: 4, checkpoints: 12, track: 'Osservatorio', lapMs: 43120, bestMs: 74230, rows: [{ id: 3, name: 'Giulia', value: 'giro 2' }, { id: 1, name: 'Nico', value: 'giro 2' }, { id: 2, name: 'Marco_Rossi', value: 'giro 1' }] } });
  if (scene === 'turf' || scene === 'turftake') debugMessage({ action: 'match', match: { title: 'Gang War', sub: 'Viola 34  -  Verdi 12  -  Rossi 128', seconds: -1, rows: [{ id: 1, name: 'Nico', value: 'Viola 7' }, { id: 3, name: 'Giulia', value: 'Verdi 4' }], panel: { kind: 'gangwar', zone: scene === 'turf' ? 'Chamberlain Hills' : 'Rancho', gang: scene === 'turf' ? 'Families' : 'Rossi', owner: scene === 'turf' ? 1 : 2, inside: true, meters: 12, total: 10, mine: 5, ...(scene === 'turf' ? { state: 'gang', taker: -1, progress: 0, left: 20, killed: 6 } : { state: 'take', taker: 0, progress: 65, left: 7, killed: 10 }) } } });
  const pvpGuns = ['Pistola', 'Revolver', 'Mitraglietta', 'Carabina'].map((label, i) => ({ id: 'w' + i, label, ammo: 72 }));
  if (scene === 'pvp') debugMessage({ action: 'pvp', data: { maps: Array.from({ length: 12 }, (_, i) => ({ id: 'a' + i, name: 'Arena ' + (i + 1), cat: i % 2 ? 'corto' : 'lungo' })), weapons: pvpGuns, selected: { map: 'a0', size: 1, weapon: 'w0', rounds: 5 }, queueRounds: 0, queued: false, queue: 0, counts: [], match: null } });
  if (scene === 'pvpsquadre') debugMessage({ action: 'pvpsquadre', data: { maps: [{ id: 'm0', name: 'Atoll' }, { id: 'm1', name: 'Bazaar' }], weapons: pvpGuns, selected: { size: 3, team: 0, weapon: 'w0', map: '', rounds: 3 }, queueRounds: 7, queued: false, rotation: 'm0', counts: [{ size: 3, a: 1, b: 0 }], votes: [], match: null } });
  if (scene === 'gangpick') debugMessage({ action: 'gangPick', gangPick: { mine: 0, teams: [{ id: 0, name: 'Viola', npc: 'Ballas', points: 34, players: 1, zone: 'Grove Street', zones: 1 }, { id: 1, name: 'Verdi', npc: 'Families', points: 12, players: 0, zone: 'Chamberlain Hills', zones: 2 }, { id: 2, name: 'Rossi', npc: 'Rossi', points: 1, players: 2, zone: 'Rancho', zones: 0 }] } });
  if (scene === 'gungame') debugMessage({ action: 'match', match: { title: 'Gungame', sub: 'Grove Street', seconds: 412, rows: [{ id: 1, name: 'Nico', value: '4/15' }, { id: 3, name: 'Giulia', value: '2/15' }], panel: { kind: 'gungame', level: 4, max: 15, weapon: 'Revolver', next: 'Pistola AP' } } });
  if (scene === 'duel') debugMessage({ action: 'match', match: { title: 'Duello', sub: 'Pista di Sandy Shores', seconds: 74, rows: [], panel: { kind: 'duel', mine: 2, theirs: 1, enemy: 'Marco_Rossi', round: 4, to: 3 } } });
  if (scene === 'creator') debugMessage({ action: 'facePoints', p: [[0.35, 0.36], [0.38, 0.41], [0.35, 0.44], [0.35, 0.5], [0.4, 0.49], [0.31, 0.54], [0.35, 0.57], [0.39, 0.58], [0.35, 0.65], [0.35, 0.74]] }, 900);
  if (scene === 'dead') debugMessage({ action: 'death', by: 'Marco_Rossi' });
  else debugMessage({ action: 'spawned' });
  debugMessage({ action: 'deathCam', card: scene === 'deathcam' ? { by: 'Marco_Rossi', team: 1, weapon: 'Fucile di precisione', meters: 142, head: true, ms: 5500 } : null });

  playScene(scene);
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
    debugMessage({ action: 'kill', killer: 'Nico', victim: 'Giulia', weapon: 'Carabina', head: true, killerId: 1, victimId: 3 });
    debugMessage({ action: 'kill', killer: 'Marco_Rossi', victim: 'Kevin', weapon: 'Coltello', killerId: 2, victimId: 4 });
    debugMessage({ action: 'notify', kind: 'money', text: '+$10  Eliminazione' });
    debugMessage({ action: 'xp', amount: 100, why: 'Eliminazione' });
    later(1200, () => debugMessage({ ...hud, armor: 46 }));
    later(2600, () => debugMessage({ ...hud, armor: 46, health: 72 }));
  }
}

/** Pannelli delle modalita' portate da ENCH 2: gli altri si spengono. */
function playScene(scene: Scene): void {
  const is = (s: Scene) => scene === s;
  debugMessage({ action: 'aimlab', phase: is('aimrun') ? 'running' : 'idle', exercise: 'grid', level: 2, timeMs: 38200, score: 4175, hits: 43, shots: 48, lost: 0, accuracy: 89, avgMs: 412, record: 6900, newRecord: false, bests: { 'grid:1': 7200, 'grid:2': 6900, 'flick:1': 3100 } });
  debugMessage({ action: 'rush', hud: { show: is('rush'), dirty: 1450, vault: 3200, spot: 'Negozio Vespucci', seconds: 8, goal: '', meters: 0 } });
  debugMessage({ action: 'raid', show: is('raid'), items: 5, max: 12, kg: 12.5, maxKg: 30, stash: 18, left: 7, total: 12, limbs: { head: 100, torso: 64, arms: 82, legs: 30 } });
  debugMessage({ action: 'sport', show: is('sport') || is('sporttrain'), phase: is('sport') ? 'setpiece' : 'training', team: 0, size: 3, red: 2, blue: 1, seconds: 74, wait: 12, note: 'Calcio d\'angolo: Rossi', mine: true, shots: 4, points: 350, record: 900, power: is('sport') ? 0.72 : -1, boost: is('sport') ? 0 : 14,
    radar: [{ k: 'me', x: 82, y: 30 }, { k: 'red', x: 70, y: 62 }, { k: 'blue', x: 92, y: 48 }, { k: 'blue', x: 60, y: 40 }, { k: 'ball', x: 98, y: 4 }].filter((d) => is('sport') || d.k === 'me' || d.k === 'ball') });
  debugMessage({ action: 'royale', show: is('royale'), alive: 9, seconds: 34, closing: true, outside: 42 });
  debugMessage({ action: 'ipower', data: { active: is('ipowerrun') || is('ipowerring'), energy: 68, overcharged: false, canEmp: true, empStunned: false } });
  debugMessage({ action: 'ipowerDuel', data: { queue: { joined: '', round: 1, chase: 0, arena: 2, ring: 0, startsInMs: 12000, ringInMs: 0 }, match: is('ipowerrun') ? { format: 'chase', phase: 'running', round: 1, myScore: 1, enemyScore: 0, enemy: 'Giulia', timeMs: 41000, role: 'chaser', health: 82, alive: true, aliveCount: 2, total: 2, step: 0, steps: 0, progress: 0.4, distance: 18, result: '' } : is('ipowerring') ? { format: 'ring', phase: 'running', round: 1, myScore: 0, enemyScore: 0, enemy: 'Bot Nitro', timeMs: 800000, role: '', health: 100, alive: true, aliveCount: 4, total: 4, step: 11, steps: 30, progress: 0, distance: 92, result: '', race: { place: 2, lap: 2, laps: 2, timeMs: 141300, bestMs: 98400, done: false } } : null } });
  if (is('ipower') || is('ipowerguide')) debugMessage({ action: 'gearbox', id: 'ipower', manual: true, clutch: false });
  if (is('royale')) debugMessage({ action: 'match', match: { title: 'Battle Royale', sub: 'Sandy Shores: 9 in gioco su 14', seconds: -1, rows: [{ id: 2, name: 'Marco_Rossi', value: '4' }, { id: 1, name: 'Nico', value: '2' }] } });
  if (is('sport')) debugMessage({ action: 'match', match: { title: 'Calcio 3 contro 3', sub: '2 - 1', seconds: 74, rows: [{ id: 1, name: 'Nico', value: 'Rossi  2' }, { id: 3, name: 'Giulia', value: 'Rossi  0' }, { id: 2, name: 'Marco_Rossi', value: 'Blu  1' }] } });
  if (is('zombie')) debugMessage({ action: 'match', match: { title: 'Ondata 4', sub: '11 zombie rimasti', seconds: -1, rows: [{ id: 1, name: 'Nico', value: '17' }, { id: 3, name: 'Giulia', value: '9 (a terra)' }] } });
  debugMessage({ action: 'wheel', items: is('wheel') ? [{ icon: 'knife', label: 'Coltello', ammo: -1 }, { icon: 'pistol', label: 'Pistola', ammo: 48 }, { icon: 'smg', label: 'SMG', ammo: 120 }, { icon: 'shotgun', label: 'Pompa', ammo: 24 }, { icon: 'rifle', label: 'Carabina', ammo: 180 }, { icon: 'sniper', label: 'Cecchino', ammo: 12 }] : [] });
  if (is('pause')) debugMessage({ action: 'settings', boost: false, lod: 100, showFps: false, fps: -1, hud: true, view: 0, voice: 0, gta: true, gtaFailed: false });
  if (is('hub')) debugMessage({ action: 'wheel', items: [['modes', 'Modalità'], ['inventory', 'Inventario'], ['phone', 'Telefono'], ['guide', 'Guida'], ['pause', 'Pausa'], ['admin', 'Admin']].map(([icon, label]) => ({ icon, label, ammo: -1 })) });
  if (is('wheelmany')) {
    debugMessage({ action: 'wheel', items: [['rifle', "Fucili d'assalto", 'AK-47', 40, 3, 15], ['smg', 'Mitragliette', 'SMG', 60, 1, 8], ['shotgun', 'Fucili a pompa', 'Doppietta', 10, 9, 10], ['sniper', 'Precisione', 'CheyTac M200', 10, 1, 6], ['mg', 'Mitragliatrici', 'Gusenberg', 100, 4, 4], ['pistol', 'Pistole', 'Glock 20', 24, 3, 20], ['heavy', 'Armi pesanti', 'RPG', 3, 1, 8], ['throw', 'Da lancio', 'Granata', 2, 1, 9], ['knife', 'Corpo a corpo', 'Machete', -1, 2, 17]].map(([icon, type, label, ammo, n, of]) => ({ icon, type, label, ammo, n, of })) });
    debugMessage({ action: 'wheelAt', at: 0 });
  }
  if (is('wheel') || is('hub')) debugMessage({ action: 'wheelAt', at: is('hub') ? 2 : 4 });
  debugMessage({ action: 'photo', on: is('photo'), selfie: false, zoom: 10, shots: 0 });
  debugMessage({ action: 'padDevice', on: is('pad') });
  if (is('pad')) ['right', 'down'].forEach((key, i) => later(700 + i * 200, () => debugMessage({ action: 'pad', key })));
  // Le schede e le app non hanno un indirizzo: si aprono premendo il loro pulsante.
  const press = { gps: 'GPS', gallery: 'Galleria', mirapp: 'Mirino', visuals: 'Visuali' }[scene as string];
  if (press) later(700, () => [...document.querySelectorAll<HTMLElement>('[data-pad-root] button')].find((b) => b.textContent?.trim() === press)?.click());
  if (is('scope')) useProfile.setState({ reticle: 'albero' });
  debugMessage({ action: 'aim', show: false, scope: is('scope'), spread: 0, enemy: false });
  const stations = [['deejay', 'Radio Deejay', 'Hit e intrattenimento', '#ff5a4f'], ['m2o', 'm2o', 'Dance ed elettronica', '#4da3ff'], ['capital', 'Radio Capital', 'Classici', '#f4b942'], ['rock', 'Virgin Rock', 'Rock', '#e5484d']].map(([id, nome, genere, colore]) => ({ id, nome, genere, colore, url: '' }));
  const prefs = { volume: 55, resume: true, outside: true, duck: true, hiss: false, last: 'm2o' };
  debugMessage({ action: 'radio', msg: { action: 'init', stations, prefs } });
  debugMessage({ action: 'radio', msg: { action: 'tuner', open: is('tuner'), id: 'm2o', volume: 55 } });
  if (is('radio')) debugMessage({ action: 'radio', msg: { action: 'prefs', open: true, id: 'm2o', prefs } });
}

const mockZombie = ([['numero', 100, 50, 200], ['armadilli_prima', 3, 0, 20], ['armadilli_ogni', 5, 0, 20], ['atterra', 1, 0, 1], ['radar', 1, 0, 1], ['recupero', 20, 10, 60],
  ['comuni.quota', 45, 0, 100], ['comuni.vita', 100, 25, 500], ['comuni.danno', 0, 0, 60], ['comuni.vel', 100, 50, 200],
  ['armadillo.da', 2, 2, 20], ['armadillo.quota', 25, 0, 100], ['armadillo.vita', 70, 25, 500], ['armadillo.danno', 7, 0, 60], ['armadillo.vel', 130, 50, 200],
  ['fafnir.da', 2, 2, 20], ['fafnir.quota', 20, 0, 100], ['fafnir.vita', 180, 25, 500], ['fafnir.danno', 6, 0, 60], ['fafnir.vel', 110, 50, 200],
  ['tauron.da', 4, 2, 20], ['tauron.quota', 10, 0, 100], ['tauron.vita', 320, 25, 500], ['tauron.danno', 14, 0, 60], ['tauron.vel', 90, 50, 200],
  ['boss.acceso', 1, 0, 1], ['boss.vita', 100, 25, 500], ['boss.danno', 14, 0, 60], ['boss.vel', 170, 50, 250]] as [string, number, number, number][])
  .map(([key, base, min, max]) => ({ key, value: base, base, min, max }));
mockNuiCallback('rpc:zombie:get', () => ({ can: true, rules: mockZombie }));
mockNuiCallback('rpc:zombie:set', (d) => {
  const [key, value] = (d as { s: string }).s.split(':');
  for (const r of mockZombie) if (key === '*') r.value = r.base; else if (r.key === key) r.value = Number(value);
  return { can: true, rules: mockZombie.map((r) => ({ ...r })) };
});
const mockArmi = [['WEAPON_PISTOL50', 'Desert Eagle', 'pistol', 51, 1], ['WEAPON_GLOCK20', 'Glock 20', 'pistol', 26, 1], ['WEAPON_REVOLVER_MK2_STARKILLER', 'Starkiller', 'pistol', 200, 1], ['WEAPON_SNIPERRIFLE', 'CheyTac M200', 'sniper', 101, 1], ['WEAPON_AK47', 'AK-47', 'rifle', 30, 0], ['WEAPON_SPECIALCARBINE_MK2_OMEXFREE01', 'Carabina Cashback', 'rifle', 32.5, 0], ['WEAPON_COMBATMG', 'Mitragliatrice', 'mg', 45, 0], ['WEAPON_MACHINEPISTOL_SPECTRAL', 'Spectral', 'smg', 27, 0]]
  .map(([id, label, kind, base, head]) => ({ id: id as string, label, kind, damage: base as number, base: base as number, head: head === 1, baseHead: head === 1 }));
mockNuiCallback('rpc:danno:list', () => ({ weapons: mockArmi }));
mockNuiCallback('rpc:danno:set', (d) => {
  const [id, damage, head] = (d as { s: string }).s.split('|');
  const w = mockArmi.find((x) => x.id === id)!;
  w.damage = Number(damage); w.head = head === '1';
  return { weapons: [...mockArmi] };
});
mockNuiCallback('rpc:danno:reset', (d) => {
  for (const w of mockArmi) if ((d as { s: string }).s === '*' || (d as { s: string }).s === w.id) { w.damage = w.base; w.head = w.baseHead; }
  return { weapons: [...mockArmi] };
});

// Opzioni di GTA nelle impostazioni della pausa: nel gioco le righe arrivano dal suo menu (NuiClient.Gta.cs).
const gtaRow = (slot: number, kind: string, label: string, texts: string[] | number = 0, value = 0, on = true) =>
  ({ slot, kind, label, texts, value, on, changed: false, max: typeof texts === 'number' ? texts : texts.length - 1, text: typeof texts === 'number' ? '' : texts[value] });
const ON = ['No', 'Sì'], QUALITY = ['Normale', 'Alta', 'Molto alta'];
const gtaMock: Record<string, ReturnType<typeof gtaRow>[]> = {
  video: [gtaRow(0, 'list', 'Ignora limiti consigliati', ON), gtaRow(1, 'list', 'Versione DirectX', ['DirectX 10', 'DirectX 10.1', 'DirectX 11'], 2), gtaRow(3, 'list', 'Tipo di schermo', ['Schermo intero', 'Finestra', 'Finestra senza bordi'], 2),
    gtaRow(4, 'list', 'Risoluzione', ['1280 x 720', '1920 x 1080', '2560 x 1440'], 1), gtaRow(5, 'list', 'Monitor', ['1'], 0, false), gtaRow(7, 'list', 'VSync', ON, 1), gtaRow(9, 'bar', 'Densità popolazione', 10, 6), gtaRow(10, 'bar', 'Scala distanza', 10, 8),
    gtaRow(12, 'list', 'Qualità texture', QUALITY, 2), gtaRow(13, 'list', 'Qualità ombre', QUALITY, 1), gtaRow(15, 'press', 'Ripristina impostazioni predefinite')],
  advanced: [gtaRow(0, 'head', 'Queste impostazioni richiedono un computer potente'), gtaRow(2, 'list', 'Ombre lunghe', ON), gtaRow(3, 'bar', 'Distanza estesa', 10, 2)],
  audio: [gtaRow(0, 'bar', 'Volume effetti', 10, 7), gtaRow(1, 'bar', 'Volume musica', 10, 3)],
};
let gtaNow = '';
const sendGta = () => { if (gtaMock[gtaNow]) debugMessage({ action: 'gtaRows', page: gtaNow, dirty: gtaMock[gtaNow].some((r) => r.changed), rows: gtaMock[gtaNow].map((r) => ({ ...r })) }, 150); };
mockNuiCallback('gtaPage', (d) => { gtaNow = (d as { page: string }).page; sendGta(); return {}; });
mockNuiCallback('gtaSet', (d) => {
  const { slot, value } = d as { slot: number; value: number }, r = gtaMock[gtaNow]?.find((x) => x.slot === slot);
  if (r) { r.value = value; r.changed = gtaNow === 'video'; if (typeof r.texts !== 'number') r.text = r.texts[value]; sendGta(); }
  return {};
});
