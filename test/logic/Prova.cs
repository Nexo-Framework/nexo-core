using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Nexo;

int bad = 0, n = 0;
void Ok(bool c, string what) { n++; if (!c) bad++; Console.WriteLine((c ? "ok   " : "NO   ") + what); }

var book = JobBook.Parse(File.ReadAllText(args[0]));
Ok(book.Errors.Count == 0 && book.Jobs.Count == 6 && book.Get("police") != null && book.Get("police").Powers == "police" && book.Get("police").ServiceWeapons == "WEAPON_PISTOL:48,WEAPON_NIGHTSTICK:1" && book.Get("police").ServiceArmor == 50 && book.Get("police").Grades.Count == 3 && !book.Get("police").Open && book.Get("corriere").Powers == "", "lavori.cfg letto senza errori (6 lavori, polizia con poteri e armi di servizio)");
var c = book.Get("corriere");
Ok(c.Promote(0, 24) == 0 && c.Promote(0, 25) == 1 && c.Promote(0, 100) == 2 && book.Get("medico").Promote(1, 9999) == 1, "promozioni: a compiti e per nomina");
Ok(c.Pay(70, 2, 2f) == 175, "paga con aumento di grado e moltiplicatore");
var shift = new Shift(c, new Random(3));
var steps = Enumerable.Range(0, 12).Select(_ => shift.Next(new Place())).ToList();
Ok(steps[5].Kind == StepKind.BackToBase && steps[6].Number == 1 && steps.Take(5).Select(s => s.At.ToString()).Distinct().Count() == 5, "giro: 5 tappe diverse, sede, nuovo giro");
var wrong = JobBook.Parse("[generale]\ncentro_impiego = a,b\n[x y]\nnome = X\n[z]\nsede = 1,2,3\ngrado = Uno | tanto | 0 | 0\n[ok]\nsede = 1,2,3\ngrado = Uno | 5 | 0 | 0\ntesto senza uguale");
Ok(wrong.Jobs.Count == 1 && wrong.Get("ok") != null && wrong.Errors.Count == 5, "file con errori: il lavoro giusto resta, " + wrong.Errors.Count + " avvisi");
Ok(Level.Of(500) == 2 && Level.Of(13500) == 10, "livelli");
Ok(Wear.Write(null, 87.54) == "{\"durability\":87.5}" && Wear.Read("{\"a\":1, \"quality\": 40}") == 40 && Wear.Write("{\"serial\":\"X\"}", 5) == "{\"durability\":5,\"serial\":\"X\"}" && Wear.Read("{\"durability\":1766600000}") == null && Wear.Write("{\"durability\":3}", 100) == null, "usura: letta e scritta senza toccare gli altri dati");
// --- M1: strumenti comuni (conti, registri, ruoli, app del telefono)
Ok(Accounts.Valid("cash") && Accounts.Valid("bank") && Accounts.Valid("society:police") && Accounts.JobOf("society:police") == "police" && Accounts.Society("taxi") == "society:taxi"
   && !Accounts.Valid("oro") && !Accounts.Valid("society:") && !Accounts.Valid("society:Bad") && !Accounts.Valid("society:a-b") && !Accounts.Valid(null), "conti: contanti, banca e società validi, il resto no");
Ok(Accounts.Pack(1500) == "1|1500" && Accounts.Unpack("1|1500", out long bal) && bal == 1500 && !Accounts.Unpack("2|1500", out _) && !Accounts.Unpack("1|-5", out _) && !Accounts.Unpack("1|2000000000", out _) && !Accounts.Unpack("", out _), "società: saldo nel formato versionato 1|saldo");
var led = new LedgerBook();
led.Add("ABC12345", "cash", 500, 5500, "Stipendio", null, 1700000000, 100);
led.Add("ABC12345", "society:corriere", -200, 1300, "Acquisto; strano|100%", "bank", 1700000060, 100);
led.Add("sistema", "bank", 1000, 1000, "Versamento", "cash", 1700000120, 2);
var led2 = LedgerBook.Parse(led.Pack());
Ok(led2.Seq == 3 && led2.Entries.Count == 2 && led2.Entries[0].Seq == 2 && led2.Entries[1].Seq == 3 && led2.Entries[0].Why == "Acquisto; strano|100%" && led2.Entries[0].Account == "society:corriere" && led2.Entries[1].Other == "cash", "registro movimenti: tetto 2, rotazione e testi con separatori");
string lj = led2.ToJson(10);
Ok(lj.Contains("\"seq\":3") && lj.IndexOf("\"seq\":3") < lj.IndexOf("\"seq\":2") && lj.Contains("\"account\":\"society:corriere\"") && lj.Contains("\"amount\":-200"), "registro movimenti: JSON dal più recente");
Ok(led2.ToJson(10, "corriere").Contains("\"seq\":2") && !led2.ToJson(10, "corriere").Contains("\"seq\":3") && LedgerBook.Parse("2|1|1|x").Entries.Count == 0 && LedgerBook.FormatTime(0) == "1970-01-01 00:00:00", "registro movimenti: filtro e versioni sconosciute ignorate");
var act = new ActionBook();
act.Add("player:Nico#1", "admin:cash", "id 2 +5000", 1700000000, 100);
act.Add("ABC12345", "acquisto", new string('x', 400), 1700000010, 100);
act.Add("console", "comando:soldi", "Prova Nico +100", 1700000020, 2);
var act2 = ActionBook.Parse(act.Pack());
Ok(act2.Seq == 3 && act2.Entries.Count == 2 && act2.Entries[0].Action == "acquisto" && act2.Entries[0].Detail.Length == 240 && act2.Entries[1].Detail == "Prova Nico +100" && act2.ToJson(10, "soldi").Contains("\"seq\":3") && act2.ToJson(10, "console").Contains("\"action\":\"comando:soldi\""), "registro azioni: tetto, rotazione, dettaglio tagliato e filtro");
var roles = JobRoles.Parse(JobRoles.Pack(new[]
{
    new JobRole { Id = "corriere", Label = "Corriere", Open = true, Boss = 2, Grades = new[] { "Apprendista", "Corriere", "Capo" } },
    new JobRole { Id = "medico", Label = "Medico", Open = false, Boss = 2, Grades = new[] { "Tirocinante", "Medico", "Primario" } },
}));
Ok(roles.All.Count == 2 && roles.Get("medico").Boss == 2 && roles.Get("medico").Grades[2] == "Primario" && JobRoles.HasJob("corriere", "corriere") && !JobRoles.HasJob("corriere", "") && JobRoles.HasGrade(2, 1) && !JobRoles.HasGrade(0, 1) && !JobRoles.HasGrade(1, -1)
   && roles.IsBoss("medico", 2) && !roles.IsBoss("medico", 1) && !roles.IsBoss("corriere", 2) && !roles.IsBoss("sconosciuto", 0), "ruoli e permessi: lavoro, grado, capo solo su invito all'ultimo grado");
var app = PhoneApps.Create("garage", "Garage auto", "car!", "ROSE", "garage:list", " RPFull, rpsemi, rpfull, bad mode! ");
Ok(app != null && app.Id == "garage" && app.Label == "Garage auto" && app.Icon == "car" && app.Color == "rose" && app.Modes == "rpfull,rpsemi,badmode" && PhoneApps.Pack(app).StartsWith("1|garage|") && PhoneApps.Unpack(PhoneApps.Pack(app)).Rpc == "garage:list", "app telefono: formato KVP e normalizzazione di icone, colori e modalità");
var app2 = PhoneApps.Create("banca", "Banca.centrale", "", "", "banca:list", "");
Ok(app2 != null && app2.Icon == "phone" && app2.Color == "slate" && PhoneApps.Unpack(PhoneApps.Pack(app2)).Label == "Banca.centrale"
   && PhoneApps.Create("Garage", "X", "car", "rose", "garage:list", "") == null && PhoneApps.Create("garage", "Garage|auto", "car", "rose", "garage:list", "") == null
   && PhoneApps.Create("garage", "Garage", "car", "rose", "senza_due_punti", "") == null && PhoneApps.Create("garage", "Garage", "car", "rose", "Garage:List", "") == null
   && PhoneApps.Unpack("2|garage|x|car|rose|garage:list|") == null, "app telefono: valori di riserva e dati non validi rifiutati");
// --- M2: veicoli di proprietà (catalogo, garage, formato KVP, targhe, rivendita)
var cat = VehicleCatalog.Parse("# commento\nasea|Asea|Declasse|2500|berline|automobile|0|0\nsultan|Sultan|Karin|50000|sportive\nbati|Bati|Pegassi|24000|moto|bike|12|4\nrotto\nx|Y|Z|abc|cat\nasea|Doppio|D|1|cat");
Ok(cat.Models.Count == 3 && cat.Get("asea").Price == 2500 && cat.Get("sultan").Type == "automobile" && cat.Get("bati").Type == "bike" && cat.Get("bati").Color1 == 12 && cat.Errors.Count == 3, "catalogo veicoli: modelli, valori di riserva e righe sbagliate (" + cat.Errors.Count + ")");
var gar = GarageBook.Parse("garage|centro|Garage Centro|215.9,-810.0,30.7,160|6\nsequestro|comunale|Deposito|409,-1622,29.3,230|500\nconcessionario|pdm|Concessionario|-56,-1096,26.4,115|0\ngarage|centro|Doppio|1,2,3|2\ngarage|x|Senza posti|1,2,3|0\nsequestro|y|Costo strano|1,2,3|-5\nsequestro|z|Costo enorme|1,2,3|9999999");
Ok(gar.Garages.Count == 1 && gar.Impounds.Count == 1 && gar.Dealers.Count == 1 && gar.Garage("centro").Slots == 6 && gar.Impound("comunale").Fee == 500 && gar.Dealer("pdm") != null && gar.Errors.Count == 4, "garage.txt: tipi, posti, costi e righe sbagliate (" + gar.Errors.Count + ")");
var ov = new OwnedVehicle { Plate = "NX123ABC", Model = "asea", Owner = "ABC12345", State = OwnedVehicle.Impounded, Garage = "centro", Color1 = 4, Color2 = 7, Bought = 1700000000, Reason = "distrutta", Price = 2500, Fee = 500 };
var ov2 = OwnedVehicle.Parse(ov.Pack());
Ok(ov2 != null && ov2.Plate == "NX123ABC" && ov2.Owner == "ABC12345" && ov2.State == OwnedVehicle.Impounded && ov2.Garage == "centro" && ov2.Color1 == 4 && ov2.Color2 == 7 && ov2.Bought == 1700000000 && ov2.Reason == "distrutta" && ov2.Price == 2500 && ov2.Fee == 500, "veicolo di proprietà: formato KVP 1|... letto e riscritto");
Ok(ov.Pack().StartsWith("1|NX123ABC|asea|ABC12345|impounded|centro|4|7|1700000000|distrutta|2500|500") && OwnedVehicle.Parse("2|NX123ABC|asea|ABC12345|parked|centro|0|0|0||2500|0") == null && OwnedVehicle.Parse("1|nx|asea|ABC12345|parked|centro|0|0|0||2500|0") == null && OwnedVehicle.Parse("1|NX123ABC|asea|ABC12345|volante|centro|0|0|0||2500|0") == null && OwnedVehicle.Parse("1|NX123ABC|asea|ABC12345|parked|centro|0|0|0||2500") == null, "veicolo: versioni, targa, stato e campi mancanti rifiutati");
string p1 = VehicleRules.NewPlate(p => p == "NXAAAAAA", new Random(5)), p2 = VehicleRules.NewPlate(p => p == p1 || p == "NXAAAAAA", new Random(5));
Ok(VehicleRules.ValidPlate(p1) && p1.Length == 8 && p1 != "NXAAAAAA" && p1 != p2 && !VehicleRules.ValidPlate("nx-12") && !VehicleRules.ValidPlate(""), "targhe: uniche, 8 caratteri, formato NX...");
Ok(VehicleRules.ResalePrice(2500, 60) == 1500 && VehicleRules.ResalePrice(2500, 0) == 0 && VehicleRules.ResalePrice(2500, 150) == 2500 && VehicleRules.ResalePrice(0, 60) == 0 && VehicleRules.ClampFee(-5) == 0 && VehicleRules.ClampFee(9999999) == 1000000, "rivendita e tariffa sequestro: percentuale limitata e arrotondamento");
Ok(VehicleRules.IndexPack(new[] { "NXAAAAAA", "NXBBBBBB", "NXAAAAAA" }) == "1|NXAAAAAA;NXBBBBBB" && VehicleRules.IndexParse("1|NXBBBBBB;NXAAAAAA").SequenceEqual(new[] { "NXBBBBBB", "NXAAAAAA" }) && VehicleRules.IndexParse("2|NXAAAAAA").Count == 0 && VehicleRules.IndexParse("1|bad;NXAAAAAA").Count == 1, "indice veicoli per personaggio: formato 1|targa;targa");
// --- M3: società, stipendi configurabili e fatture
Ok(book.WageSeconds == 600 && book.Get("corriere").WageSeconds == 600 && book.Get("meccanico").WageSeconds == 600 && book.Get("corriere").Cash && book.Get("corriere").CashGrade == 2 && book.Get("corriere").Salary && book.Get("medico").CashGrade == 2, "lavori.cfg: stipendi_ogni per lavoro, cassa, grado_cassa e stipendio");
var cfg3 = JobBook.Parse("[generale]\ncentro_impiego = 0,0,0\nstipendi_ogni = 120\n[uno]\nnome = Uno\nsede = 1,2,3\ntipo = libero\ncassa = no\nstipendio = no\ngrado = Base | 10 | 0 | 0\ngrado = Capo | 20 | 0 | nomina\n[due]\nnome = Due\nsede = 1,2,3\ntipo = libero\nstipendi_ogni = 60\ngrado_cassa = Vice\ngrado = Base | 10 | 0 | 0\ngrado = Vice | 20 | 0 | 0\ngrado = Capo | 30 | 0 | nomina\n[tre]\nnome = Tre\nsede = 1,2,3\ntipo = libero\ngrado_cassa = 9\ngrado = Base | 10 | 0 | 0");
Ok(cfg3.Get("uno").Cash == false && cfg3.Get("uno").Salary == false && cfg3.Get("uno").WageSeconds == 120 && cfg3.Get("uno").CashGrade == 1 && cfg3.Get("due").CashGrade == 1 && cfg3.Get("due").WageSeconds == 60 && cfg3.Get("tre") == null && cfg3.Errors.Count == 1 && cfg3.Errors[0].Contains("grado_cassa"), "lavori.cfg: cassa/stipendio spenti, grado_cassa per nome o numero, valore sbagliato salta il lavoro");
var roles3 = JobRoles.Parse("uno|1|2|A~B~C|0|1|0|120;due|0|2|A~B~C|1|1|1|60;vecchio|0|2|A~B~C");
Ok(roles3.Get("uno").Cash == false && roles3.Get("uno").CashGrade == 1 && roles3.Get("uno").Salary == false && roles3.Get("uno").WageSeconds == 120
   && roles3.CanManageCash("due", 1) && !roles3.CanManageCash("due", 0) && !roles3.CanManageCash("uno", 2) && roles3.Get("vecchio").Cash && roles3.Get("vecchio").CashGrade == 2 && roles3.Get("vecchio").WageSeconds == 600, "ruoli estesi: cassa, grado_cassa, stipendio e intervallo (ruoli vecchi con valori di riserva)");
var inv = new Invoice { Id = 7, Debtor = "ABC12345", IssuerJob = "taxi", Issuer = "XYZ98765", Amount = 250, Reason = "Multa; strano%100", Created = 1700000000, Due = InvoiceRules.DueAt(1700000000, 7), State = Invoice.Open };
var inv2 = Invoice.Parse(inv.Pack());
Ok(inv2 != null && inv2.Id == 7 && inv2.Debtor == "ABC12345" && inv2.IssuerJob == "taxi" && inv2.Issuer == "XYZ98765" && inv2.Amount == 250 && inv2.Reason == "Multa; strano%100" && inv2.Created == 1700000000 && inv2.Due == 1700000000 + 7 * 86400 && inv2.State == Invoice.Open && inv2.PaidAt == 0, "fattura: formato KVP 1|... letto e riscritto con testi speciali");
Ok(Invoice.Parse("2" + inv.Pack().Substring(1)) == null && Invoice.Parse(inv.Pack().Replace("|250|", "|0|")) == null && Invoice.Parse(inv.Pack().Replace("|open|", "|boh|")) == null && Invoice.Parse(inv.Pack().Replace("|open|0|", "|paid|0|")) == null && Invoice.Parse("1|1|ABC12345|||5|Multa|1|2|open|0|") != null, "fattura: versione, importo, stato e pagata senza data rifiutati");
long t0 = 1700000000;
Ok(InvoiceRules.Status(inv, t0) == "open" && InvoiceRules.Status(inv, inv.Due) == "open" && InvoiceRules.Status(inv, inv.Due + 1) == "expired" && InvoiceRules.Status(new Invoice { State = Invoice.Paid, Due = 1, PaidAt = 5 }, t0) == "paid"
   && InvoiceRules.Status(new Invoice { State = Invoice.Open, Due = 0 }, t0 + 999999999) == "open" && InvoiceRules.DueAt(t0, 0) == 0 && InvoiceRules.DueAt(t0, 99999) == t0 + InvoiceRules.MaxDays * 86400 && InvoiceRules.Payable(inv) && !InvoiceRules.Payable(new Invoice { State = Invoice.Paid }), "fatture: stato aperta/scaduta/pagata, scadenza e pagabilità");
Ok(InvoiceRules.CleanReason("  Multa   divise|strane \n x ", out string clean) && clean == "Multa divise strane x" && !InvoiceRules.CleanReason("  ||| \n ", out _) && InvoiceRules.CleanReason(new string('x', 200), out string longReason) && longReason.Length == InvoiceRules.MaxReason
   && InvoiceRules.ValidDebtor("ABC12345") && !InvoiceRules.ValidDebtor(" ABC") && !InvoiceRules.ValidDebtor("") && !InvoiceRules.ValidDebtor("A|B"), "fatture: motivo ripulito e tagliato, debitore validato");
Ok(InvoiceRules.IndexPack(new[] { 3, 1, 3 }) == "1|1;3" && InvoiceRules.IndexParse("1|3;1").SequenceEqual(new[] { 3, 1 }) && InvoiceRules.IndexParse("2|1").Count == 0 && InvoiceRules.IndexParse("1|boh;2").SequenceEqual(new[] { 2 }), "fatture: indice per debitore 1|id;id");
// --- M9: moderazione (ban con scadenza, segnalazioni, storico accessi, ultimi personaggi)
long now9 = 1700000000;
Ok(ModerationRules.ValidLicense("license:ABC123") && ModerationRules.ValidLicense("dev:Nome") && !ModerationRules.ValidLicense("") && !ModerationRules.ValidLicense("con spazi") && !ModerationRules.ValidLicense("a|b") && !ModerationRules.ValidLicense(new string('x', 101)), "moderazione: licenze valide e non valide");
Ok(ModerationRules.ExpiresAt(now9, 0) == 0 && ModerationRules.ExpiresAt(now9, 7) == now9 + 7 * 86400 && ModerationRules.ExpiresAt(now9, 99999) == now9 + 3650 * 86400, "ban: scadenza permanente (0) o in giorni (max 3650)");
var ban = new BanEntry { License = "license:ABC%1", Reason = "Comportamento; strano|100%", By = "admin1", Created = now9, Expires = now9 + 86400 };
var ban2 = BanEntry.Parse(ban.Pack());
Ok(ban2 != null && ban2.License == "license:ABC%1" && ban2.Reason == "Comportamento; strano|100%" && ban2.By == "admin1" && ban2.Created == now9 && ban2.Expires == now9 + 86400 && !ban2.Permanent && ban2.Active(now9) && !ban2.Active(now9 + 86400) && ban2.Active(now9 + 86399)
   && new BanEntry { License = "license:X", Reason = "Permanente", By = "console", Created = now9, Expires = 0 }.Active(now9 + 999999999) && BanEntry.Parse("2" + ban.Pack().Substring(1)) == null && BanEntry.Parse(ban.Pack() + "|extra") == null && BanEntry.Parse("1|con spazi|Motivo|1|2|a") == null, "ban: formato KVP 1|... con escape, scadenza e versioni sbagliate");
Ok(ModerationRules.CleanText("  Testo   con|strani \n caratteri ", 200, out string clean9) && clean9 == "Testo con strani caratteri" && !ModerationRules.CleanText("   ", 200, out _) && ModerationRules.CleanText(new string('a', 300), 200, out string longText) && longText.Length == 200 && ModerationRules.ValidText("ok", 200) && !ModerationRules.ValidText("con\nriga", 200), "moderazione: testo ripulito, tagliato e validato");
var rep = new Report { Id = 4, ReporterCid = "ABC12345", ReporterName = "Mario Rossi", Text = "Un giocatore molesta; in piazza 100%", Created = now9, State = Report.Open };
var rep2 = Report.Parse(rep.Pack());
Ok(rep2 != null && rep2.Id == 4 && rep2.ReporterCid == "ABC12345" && rep2.ReporterName == "Mario Rossi" && rep2.Text == "Un giocatore molesta; in piazza 100%" && rep2.State == Report.Open && rep2.ClosedAt == 0 && Report.Parse(rep.Pack().Replace("|open|", "|boh|")) == null && Report.Parse("2" + rep.Pack().Substring(1)) == null, "segnalazioni: formato KVP 1|... letto e riscritto");
// accessi e sicurezza
AccessRules Rules(params string[] kv) => AccessRules.Read(k => { for (int i = 0; i < kv.Length; i += 2) if (kv[i] == k) return kv[i + 1]; return ""; });
Ok(Rules().Free && Rules("ench_access_steam", "0", "ench_access_list", "no").Free && !Rules("ench_access_steam", "1").Free, "accessi: di fabbrica liberi con la licenza");
var broken = new[] { Rules("ench_access_roles", "123456789012345678"), Rules("ench_access_guild", "abc"), Rules("ench_access_guild", "123456789012345678", "ench_access_roles", "admin"), Rules("ench_access_list", "forse") };
Ok(broken.All(r => r.Broken && !r.Free && r.Missing(new[] { "license:x", "discord:1" }, true, out _) != null), "accessi: un file scritto male chiude invece di aprire a tutti");
Ok(AccessRules.NormalId("123456789012345678") == "discord:123456789012345678" && AccessRules.NormalId(new string('A', 40)) == "license:" + new string('a', 40) && AccessRules.NormalId("STEAM:1100ab") == "steam:1100ab"
    && new[] { "", null, "ciao", "ip:1.2.3.4", "license:", "license:a|b", "license:a b" }.All(x => AccessRules.NormalId(x) == null), "accessi: identificativi puliti, il resto rifiutato");
Ok(DiscordMember.Parse("{\"roles\": []}").Member && DiscordMember.Parse("{\"roles\":[\"123456789012345678\"]}").Roles.Count == 1 && DiscordMember.Parse("{}") == null && DiscordMember.Parse("{\"roles\":[") == null && DiscordMember.Parse(null) == null, "Discord: lettura dei ruoli");
Ok(DiscordMember.RetryMs("{\"retry_after\": 1.5}") == 1750 && DiscordMember.RetryMs("x") == 2000 && DiscordMember.RetryMs("{\"retry_after\": 9999}") == 10000, "Discord: attesa richiesta, con un tetto");
Ok(new[] { "127.0.0.1", "127.0.0.1:50000", "::1", "[::1]:50000", "[::ffff:127.0.0.1]:50000" }.All(AccessRules.ThisComputer) && !new[] { "", null, "192.168.1.5", "10.0.0.1:127", "127.evil.example", "::11", "1.127.0.0.1", "::ffff:8.8.8.8" }.Any(AccessRules.ThisComputer)
    && Rules("ench_local_only", "1").OnlyLocal && !Rules("ench_local_only", "1").Free && !Rules("ench_local_only", "1", "ench_access_list", "1").OnlyLocal, "accessi: solo questo computer, gli altri indirizzi rifiutati");
Ok(!AccessRules.ValidToken("corto") && !AccessRules.ValidToken("abcdefghijklmnopqrst\r\nX: y") && AccessRules.ValidToken("abcdefghij.klmnop-qrst_uv"), "Discord: token con caratteri strani rifiutato");
var allow = AllowEntry.Parse(new AllowEntry { Id = "steam:1100ab", Name = "Tizio | Caio", Created = 5, By = "ABC" }.Pack());
Ok(allow != null && allow.Name == "Tizio | Caio" && allow.By == "ABC" && AllowEntry.Parse("1|brutto|x|5|y") == null, "lista approvati: formato di andata e ritorno");
var linked = new BanEntry { License = "license:a", Reason = "x y", Created = 1, By = "c" };
Ok(linked.Pack().StartsWith("1|") && linked.Link(new[] { "license:a", "steam:1", "steam:1", "brutto" }) && linked.Pack().StartsWith("2|") && BanEntry.Parse(linked.Pack()).Others.Single() == "steam:1" && BanEntry.Parse(linked.Pack()).Matches(new[] { "steam:1" }) && BanEntry.Parse("1|license:a|motivo|1|0|c").Others.Count == 0, "ban: account collegati in coda, i ban vecchi si leggono ancora");
var limiter = new RateLimiter();
Ok(Enumerable.Range(0, 50).Count(_ => limiter.Take(1, 10, 20, 1000)) == 20 && limiter.Take(2, 10, 20, 1000) && Enumerable.Range(0, 50).Count(_ => limiter.Take(1, 10, 20, 2000)) == 10, "guardia: raffica, ricarica e un secchiello a testa");
Ok(GuardRules.Mode("") == 1 && GuardRules.Mode("boh") == 1 && GuardRules.Mode("0") == 0 && GuardRules.Mode("2") == 2, "guardia: un valore storto avvisa soltanto");

var acc = new AccessBook();
acc.Add("license:A", "Nome A", "ok", "", now9, 100); acc.Add("license:B", "Nome B", "banned", "Motivo; x", now9 + 1, 100); acc.Add("license:C", "Nome C", "ok", "", now9 + 2, 2);
var acc2 = AccessBook.Parse(acc.Pack());
Ok(acc2.Seq == 3 && acc2.Entries.Count == 2 && acc2.Entries[0].License == "license:B" && acc2.Entries[0].Result == "banned" && acc2.Entries[0].Detail == "Motivo; x" && acc2.ToJson(10).IndexOf("\"seq\":3") < acc2.ToJson(10).IndexOf("\"seq\":2") && acc2.ToJson(10, "banned").Contains("Motivo; x") && !acc2.ToJson(10, "banned").Contains("\"license\":\"license:C\""), "storico accessi: tetto 2, rotazione, JSON e filtro");
var rec = new RecentBook();
rec.Add("ABC12345", "Mario Rossi", "license:A", 0, now9, 100); rec.Add("XYZ98765", "Lucia Bianchi", "license:B", 2, now9 + 5, 100); rec.Add("QQQ00001", "Terzo", "license:C", 1, now9 + 9, 2);
var rec2 = RecentBook.Parse(rec.Pack());
Ok(rec2.Seq == 3 && rec2.Entries.Count == 2 && rec2.Entries[0].Cid == "XYZ98765" && rec2.Entries[0].Slot == 2 && rec2.Entries[1].Name == "Terzo" && rec2.ToJson(10).IndexOf("\"seq\":3") < rec2.ToJson(10).IndexOf("\"seq\":2") && rec2.ToJson(10, "lucia").Contains("\"license\":\"license:B\""), "ultimi personaggi: tetto, rotazione, JSON e filtro");
// --- M4: polizia, carcere, multe ed EMS (regole pure)
var cfg4 = JobBook.Parse("[generale]\ncentro_impiego = 0,0,0\n[buono]\nnome = Buono\nsede = 1,2,3\ntipo = libero\npoteri = polizia\narmi_servizio = WEAPON_PISTOL:48, WEAPON_NIGHTSTICK:1\narmatura_servizio = 150\ngrado = Agente | 10 | 0 | 0\n[cattivo]\nnome = Cattivo\nsede = 1,2,3\ntipo = libero\npoteri = alieni\ngrado = Base | 10 | 0 | 0\n[armi]\nnome = Armi\nsede = 1,2,3\ntipo = libero\narmi_servizio = PISTOLA\narmi = x\ngrado = Base | 10 | 0 | 0");
Ok(cfg4.Get("buono") != null && cfg4.Get("buono").Powers == "police" && cfg4.Get("buono").ServiceWeapons == "WEAPON_PISTOL:48,WEAPON_NIGHTSTICK:1" && cfg4.Get("buono").ServiceArmor == 100 && cfg4.Get("cattivo") == null && cfg4.Errors.Any(e => e.Contains("poteri")), "lavori.cfg: poteri polizia, armi di servizio normalizzate e poteri sconosciuti rifiutati");
Ok(cfg4.Get("armi") == null && cfg4.Errors.Count >= 2 && cfg4.Errors.Any(e => e.Contains("armi_servizio")), "lavori.cfg: armi_servizio non valide fanno saltare il lavoro");
Ok(JobRoles.Parse("police|0|2|Agente~Ispettore~Commissario|1|2|1|600|Polizia|1").IsPolice("police") && !JobRoles.Parse("corriere|1|2|A~B~C").IsPolice("corriere") && !JobRoles.Parse("x|1|1|A|x").IsPolice("x"), "ruoli: flag polizia pubblicato e letto (ruoli vecchi senza flag = non polizia)");
Ok(JusticeRules.ClampSeconds(0, 300) == 300 && JusticeRules.ClampSeconds(5, 300) == 10 && JusticeRules.ClampSeconds(45, 300) == 45 && JusticeRules.ClampSeconds(99999, 300) == 3600 && JusticeRules.ClampSeconds(0, 99999) == 3600, "carcere: durata limitata tra 10 s e 3600 s, valore predefinito se assente");
Ok(JusticeRules.CanEarlyRelease(2, 1) && JusticeRules.CanEarlyRelease(1, 0) && !JusticeRules.CanEarlyRelease(1, 1) && !JusticeRules.CanEarlyRelease(0, 0) && !JusticeRules.CanEarlyRelease(0, -1) && JusticeRules.Remaining(0) == "0 s" && JusticeRules.Remaining(45) == "45 s" && JusticeRules.Remaining(125) == "2 min 05 s", "carcere: scarcerazione anticipata solo con grado superiore e tempo leggibile");
Ok(JusticeRules.ValidFine(1, 5000) && JusticeRules.ValidFine(5000, 5000) && !JusticeRules.ValidFine(0, 5000) && !JusticeRules.ValidFine(5001, 5000) && !JusticeRules.ValidFine(100, 0) && JusticeRules.ValidFine(1000000, 99999999), "multe: importo positivo entro il massimo configurato");
Ok(JusticeRules.ValidWeapons("") && JusticeRules.ValidWeapons("WEAPON_PISTOL:48,WEAPON_NIGHTSTICK:1") && JusticeRules.CleanWeapons(" WEAPON_A:1 , WEAPON_B:2 ") == "WEAPON_A:1,WEAPON_B:2" && !JusticeRules.ValidWeapons("PISTOLA") && !JusticeRules.ValidWeapons("WEAPON_PISTOL:-1") && !JusticeRules.ValidWeapons("WEAPON_PISTOL:1;DROP") && !JusticeRules.ValidWeapons(new string('A', 301)), "armi di servizio: formato NOME_ARMA:colpi validato e ripulito");
var jr = JailRecord.Parse(new JailRecord { Left = 40, Total = 60, ByGrade = 1, ByCid = "ABC12345", Reason = "Furto | rissa; ecc.", Return = "1.5,2,3,0" }.Pack());
Ok(jr != null && jr.Left == 40 && jr.Total == 60 && jr.ByGrade == 1 && jr.ByCid == "ABC12345" && jr.Reason == "Furto | rissa; ecc." && jr.Return == "1.5,2,3,0", "carcere: pena rimasta salvata e riletta anche con separatori nel motivo");
Ok(JailRecord.Parse(null) == null && JailRecord.Parse("") == null && JailRecord.Parse("2|40|60|1|A|x|1,2,3,0") == null && JailRecord.Parse("1|0|60|1|A|x|1,2,3,0") == null && JailRecord.Parse("1|61|60|1|A|x|1,2,3,0") == null && JailRecord.Parse("1|9999|9999|1|A|x|1,2,3,0") == null && JailRecord.Parse("1|a|60|1|A|x|1,2,3,0") == null, "carcere: pene scadute o non valide ignorate");
// --- M5: abbigliamento, armeria e oggetti nuovi (regole pure)
var cbook = ClothingBook.Parse("# prezzi\nmaglia|200|400\npantaloni|0|100\nsconosciuto|1|2\nmaglia|9|9\npantaloni|a|1\ntroppo|1\n");
Ok(ClothingBook.Slots.Length == 8 && ClothingBook.Find("maglia").Index == Look.Cloth + 10 && ClothingBook.Find("sotto").Index == Look.Cloth + 8 && ClothingBook.Find("braccia").Index == Look.Cloth && ClothingBook.Find("pantaloni").Index == Look.Cloth + 2 && ClothingBook.Find("scarpe").Index == Look.Cloth + 4 && ClothingBook.Find("collane").Index == Look.Cloth + 6 && ClothingBook.Find("cappello").Index == Look.Prop && ClothingBook.Find("cappello").None && ClothingBook.Find("occhiali").Index == Look.Prop + 2 && ClothingBook.Find("occhiali").Prop && !ClothingBook.Find("pantaloni").None && ClothingBook.Find("boh") == null, "abbigliamento: 8 tipi derivati dai valori di Look (indici uguali a look.ts)");
Ok(cbook.PriceIn(Ev.RpFull, "maglia") == 400 && cbook.PriceIn(Ev.RpSemi, "maglia") == 200 && cbook.PriceIn(Ev.RpSemi, "pantaloni") == 0 && cbook.PriceIn(Ev.RpFull, "pantaloni") == 100 && cbook.PriceIn(Ev.RpFull, "scarpe") == 45 && cbook.PriceIn(Ev.Lobby, "maglia") == 0 && cbook.PriceIn(Ev.RpFull, "boh") == 0, "abbigliamento: prezzi per modalità dal file (0 = non venduto, tipo senza riga = predefinito, fuori RP = 0)");
Ok(cbook.Errors.Count == 4 && cbook.Errors.Any(e => e.Contains("sconosciuto")) && cbook.Errors.Any(e => e.Contains("ripetuto")) && cbook.Errors.Any(e => e.Contains("prezzo")) && cbook.Errors.Any(e => e.Contains("riga non valida")), "abbigliamento: tipo sconosciuto, ripetuto, prezzo non valido e riga corta segnalati");
Ok(ClothingRules.TryParsePiece(" pantaloni | 15 | 2 ", out string m5id, out int m5m, out int m5v) && m5id == "pantaloni" && m5m == 15 && m5v == 2 && !ClothingRules.TryParsePiece("pantaloni|15", out _, out _, out _) && !ClothingRules.TryParsePiece("boh|1|2", out _, out _, out _) && !ClothingRules.TryParsePiece("pantaloni|x|2", out _, out _, out _) && !ClothingRules.TryParsePiece("", out _, out _, out _), "abbigliamento: pezzo tipo|modello|variante validato");
var m5slotP = ClothingBook.Find("pantaloni"); var m5slotC = ClothingBook.Find("cappello");
Ok(ClothingRules.Valid(m5slotP, 15, 2) && ClothingRules.Valid(m5slotP, 0, 0) && !ClothingRules.Valid(m5slotP, -1, 0) && !ClothingRules.Valid(m5slotP, 2001, 0) && !ClothingRules.Valid(m5slotP, 0, 64) && ClothingRules.Valid(m5slotC, -1, 0) && !ClothingRules.Valid(m5slotC, -1, 1) && !ClothingRules.Valid(m5slotC, 2001, 0) && !ClothingRules.Valid(null, 0, 0), "abbigliamento: modello e variante validi (accessorio togliibile = -1, variante 0)");
var m5lookA = Look.Parse(Look.DefaultMale); var m5lookB = (int[])m5lookA.Clone();
ClothingRules.Apply(m5lookB, m5slotP, 15, 2); ClothingRules.Apply(m5lookB, m5slotC, 5, 1);
Ok(m5lookB[m5slotP.Index] == 15 && m5lookB[m5slotP.Index + 1] == 2 && m5lookB[m5slotC.Index] == 5 && m5lookB[m5slotC.Index + 1] == 1 && Look.Valid(m5slotP.Index, 15) && !Look.Valid(m5slotP.Index, -1) && Look.DefaultMale.Split(',').Length == Look.Length, "abbigliamento: il capo si applica ai valori di Look e Look.Valid controlla i limiti");
Ok(ClothingRules.Diff(m5lookA, m5lookA, cbook, Ev.RpFull, out var m5no, out long m5noTot) && m5no.Count == 0 && m5noTot == 0, "abbigliamento: nessuna differenza = niente da pagare");
Ok(ClothingRules.Diff(m5lookA, m5lookB, cbook, Ev.RpFull, out var m5ch, out long m5tot) && m5ch.Count == 2 && m5tot == 100 + 15 && m5ch.All(c => c.Price > 0) && m5ch.Any(c => c.Slot.Id == "pantaloni" && c.Model == 15 && c.Variant == 2 && c.Price == 100) && m5ch.Any(c => c.Slot.Id == "cappello" && c.Model == 5 && c.Variant == 1 && c.Price == 15), "abbigliamento: completo = somma dei capi cambiati rispetto a quello indossato");
Ok(!ClothingRules.Diff(m5lookA, m5lookB, cbook, Ev.RpSemi, out _, out _) && !ClothingRules.Diff(m5lookA, m5lookB, cbook, Ev.Lobby, out _, out _), "abbigliamento: completo rifiutato se un capo cambiato non è in vendita in quella modalità");
var m5lookC = (int[])m5lookA.Clone(); m5lookC[m5slotP.Index] = 3000;
Ok(!ClothingRules.Diff(m5lookA, m5lookC, cbook, Ev.RpFull, out _, out _) && !ClothingRules.Diff(null, m5lookB, cbook, Ev.RpFull, out _, out _), "abbigliamento: completo rifiutato con un capo fuori dai limiti di Look");
var m5arm = ArmoryBook.Parse("# armeria\npistol|100|300\nammo|10|20\npistol|1|1\nwater|1|1\nknife|x|1\narmi|1\n");
Ok(m5arm.Entries.Count == 2 && m5arm.PriceIn(Ev.RpSemi, "pistol") == 100 && m5arm.PriceIn(Ev.RpFull, "pistol") == 300 && m5arm.PriceIn(Ev.RpFull, "ammo") == 20 && m5arm.PriceIn(Ev.Lobby, "pistol") == 0 && m5arm.Get("scarpe") == null && m5arm.Errors.Count == 4 && m5arm.Errors.Any(e => e.Contains("non vendibile")) && m5arm.Errors.Any(e => e.Contains("ripetuto")) && m5arm.Errors.Any(e => e.Contains("prezzo")) && m5arm.Errors.Any(e => e.Contains("riga non valida")), "armeria: catalogo dal file, prezzi per modalità, errori segnalati (cibo e oggetti sconosciuti rifiutati)");
var m5def = ArmoryBook.Default();
Ok(m5def.Get("pistol") != null && m5def.Get("ammo") != null && m5def.Get("repairkit") != null && m5def.Get("smg") != null && m5def.Get("ammo_smg") != null && m5def.Get("shotgun") != null && m5def.Get("ammo_shotgun") != null && m5def.Get("water") == null && m5def.Get("bandage") == null && m5def.Entries.All(e => ArmoryBook.Sellable(e.Item)) && m5def.PriceIn(Ev.RpSemi, "smg") == 1800 && m5def.PriceIn(Ev.RpFull, "smg") == 6000 && m5def.PriceIn(Ev.RpFull, "shotgun") == 4000, "armeria: senza file valgono i prezzi predefiniti degli oggetti vendibili");
Ok(ArmoryBook.IsWeapon(Items.Get("pistol")) && ArmoryBook.IsWeapon(Items.Get("smg")) && ArmoryBook.IsWeapon(Items.Get("shotgun")) && ArmoryBook.IsWeapon(Items.Get("knife")) && !ArmoryBook.IsWeapon(Items.Get("ammo")) && !ArmoryBook.IsWeapon(Items.Get("ammo_smg")) && !ArmoryBook.IsWeapon(Items.Get("repairkit")) && !ArmoryBook.IsWeapon(Items.Get("bandage")) && ArmoryBook.Sellable(Items.Get("ammo")) && ArmoryBook.Sellable(Items.Get("repairkit")), "armeria: arma da porto d'armi distinta da munizioni e kit di riparazione");
Ok(!ArmoryBook.LicenseOn(null) && !ArmoryBook.LicenseOn("") && !ArmoryBook.LicenseOn("no") && !ArmoryBook.LicenseOn("forse") && ArmoryBook.LicenseOn("polizia") && ArmoryBook.LicenseOn(" POLICE ") && ArmoryBook.LicenseOn("1") && ArmoryBook.LicenseOn("si"), "armeria: porto d'armi configurabile (default no; polizia / police / 1 / si lo accendono)");
Ok(Items.Get("bandage") != null && Items.Get("bandage").Heal == 25 && Items.Get("bandage").Usable && Items.Get("bandage").Price == 5 && Items.Get("bandage").FullPrice == 8 && Items.Get("smg").Weapon == "WEAPON_SMG" && Items.Get("smg").WearLoad == 2 && Items.Get("ammo_smg").Weapon == "WEAPON_SMG" && Items.Get("ammo_smg").Ammo == 30 && Items.Get("shotgun").Weapon == "WEAPON_PUMP_SHOTGUN" && Items.Get("shotgun").WearLoad == 2.5 && Items.Get("ammo_shotgun").Weapon == "WEAPON_PUMP_SHOTGUN" && Items.Get("ammo_shotgun").Ammo == 8 && Items.Get("smg").Usable && Items.Get("ammo_smg").Usable, "oggetti nuovi: benda (cura 25), mitraglietta, fucile a pompa e le loro munizioni");
// --- M6: abitazioni (regole pure)
var hbook = HouseBook.Parse("# case\nmonolocale|Monolocale|-288.0,-1120.0,24.0,90|-34.9,-1010.0,-99.0,90|300|12000|3\nbilocale|Bilocale|136.0,-1720.0,29.5,180|-786.9,315.8,217.6,180|500|0\nattico|Attico|-1870.0,-600.0,11.5,320|402.9,-996.8,-99.0,180|0|80000\nrotto|Senza prezzi|1,2,3|4,5,6|0|0\nboh!!|Id storto|1,2,3|4,5,6|10|20\nmonolocale|Doppione|1,2,3|4,5,6|10|20\nnessuna-pipe|Corta\nposto|Posto storto|1,2|4,5,6|10|20\ngiorni|Giorni storti|1,2,3|4,5,6|10|20|999\n");
Ok(hbook.Houses.Count == 3 && hbook.Errors.Count == 6 && hbook.Get("monolocale").Index == 0 && hbook.Get("bilocale").Index == 1 && hbook.Get("attico").Index == 2 && hbook.Get("monolocale").Rent == 300 && hbook.Get("monolocale").Buy == 12000 && hbook.Get("monolocale").Days == 3 && hbook.Get("bilocale").Days == 0 && hbook.Get("bilocale").Rent == 500 && hbook.Get("bilocale").Buy == 0 && hbook.Get("attico").Rent == 0 && hbook.Get("attico").Buy == 80000 && hbook.Get("boh!!") == null && hbook.Get("rotto") == null && hbook.Get("posto") == null && hbook.Get("nessuna-pipe") == null && hbook.Errors.Any(e => e.Contains("due volte")) && hbook.Errors.Any(e => e.Contains("non si può")) && hbook.Errors.Any(e => e.Contains("giorni")), "case: catalogo letto (affitto/acquisto anche a 0, giorni facoltativi) e righe sbagliate scartate");
Ok(hbook.DaysOf(hbook.Get("monolocale"), 7) == 3 && hbook.DaysOf(hbook.Get("bilocale"), 7) == 7 && hbook.DaysOf(null, 99) == 99 && HouseRules.ClampDays(0) == 1 && HouseRules.ClampDays(999) == 365 && HouseRules.ClampDays(5) == 5, "case: giorni di affitto dalla casa o predefiniti, limitati tra 1 e 365");
var hc = new HouseContract { Cid = "ABC12345", HouseId = "monolocale", State = HouseContract.Rented, Since = 1000, Until = 1000 + 3 * HouseRules.Day };
var hc2 = HouseContract.Parse(hc.Pack());
Ok(hc2 != null && hc2.Cid == "ABC12345" && hc2.HouseId == "monolocale" && hc2.State == HouseContract.Rented && hc2.Since == 1000 && hc2.Until == 1000 + 3 * HouseRules.Day && !hc2.IsOwned && hc.Pack().StartsWith("1|ABC12345|monolocale|rented|1000|"), "case: contratto in affitto salvato e riletto (formato KVP house:<cid>)");
var ho = HouseContract.Parse("1|ABC12345|bilocale|owned|2000|0");
Ok(ho != null && ho.IsOwned && ho.Until == 0 && HouseContract.Parse("1|ABC12345|bilocale|owned|2000|10") == null && HouseContract.Parse("2|ABC12345|bilocale|owned|2000|0") == null && HouseContract.Parse("1|ABC12345|bilocale|rented|2000|2000") == null && HouseContract.Parse("1|ABC12345|bilocale|rented|2000|1000") == null && HouseContract.Parse("1|ABC12345|bilocale|boh|2000|0") == null && HouseContract.Parse("1|bad!cid|bilocale|owned|2000|0") == null && HouseContract.Parse("1|ABC12345|BILOCALE|owned|2000|0") == null && HouseContract.Parse("") == null, "case: contratto di proprietà e contratti rotti rifiutati (versione, stato, date, codice, id)");
long hn = 2000;
Ok(!HouseRules.Expired(hc, hn) && HouseRules.Active(hc, hn) && HouseRules.CanEnter(hc, "monolocale", hn) && !HouseRules.CanEnter(hc, "bilocale", hn) && !HouseRules.CanEnter(hc, "monolocale", 1000 + 3 * HouseRules.Day) && HouseRules.Expired(hc, 1000 + 3 * HouseRules.Day) && !HouseRules.Active(hc, 1000 + 3 * HouseRules.Day + 1), "case: affitto attivo fino alla scadenza, scaduto al secondo esatto, si entra solo nella propria");
Ok(!HouseRules.Expired(ho, 999999999) && HouseRules.Active(ho, 999999999) && HouseRules.Left(hc, 1000 + HouseRules.Day) == 2 * HouseRules.Day && HouseRules.Left(hc, 1000 + 10 * HouseRules.Day) == 0 && HouseRules.Left(ho, 5000) == 0 && HouseRules.Left(null, 5000) == 0, "case: la proprietà non scade, il tempo rimasto dell'affitto è calcolato");
Ok(HouseRules.RentUntil(false, 0, 1000, 3) == 1000 + 3 * HouseRules.Day && HouseRules.RentUntil(true, 1000 + HouseRules.Day, 1000, 2) == 1000 + 3 * HouseRules.Day && HouseRules.RentUntil(true, 500, 1000, 2) == 1000 + 2 * HouseRules.Day && HouseRules.RentUntil(false, 999999, 1000, 999) == 1000 + 365 * HouseRules.Day, "case: rinnovo dell'affitto in coda alla scadenza attiva, altrimenti da adesso, giorni limitati");
Ok(HouseRules.Remaining(0) == "scaduto" && HouseRules.Remaining(-5) == "scaduto" && HouseRules.Remaining(30) == "1 min" && HouseRules.Remaining(5 * 3600 + 10 * 60) == "5 h 10 min" && HouseRules.Remaining(3 * HouseRules.Day + 4 * 3600) == "3 g 4 h", "case: tempo rimasto leggibile");
// --- M7: telefono (messaggi, rubrica, notifiche: regole pure)
Ok(MessageRules.ValidCid("ABC12345") && MessageRules.ValidCid("a1") && !MessageRules.ValidCid("") && !MessageRules.ValidCid("ABC 123") && !MessageRules.ValidCid("ABC|12345") && !MessageRules.ValidCid("ABC12345678901234567"), "telefono: codice personaggio valido come numero");
Ok(MessageRules.CleanText("  ciao   mondo  ", out string m7clean) && m7clean == "ciao mondo" && !MessageRules.CleanText("   ", out _) && MessageRules.CleanText(new string('x', 200), out string m7long) && m7long.Length == MessageRules.MaxText && MessageRules.CleanText("a|b", out string m7pipe) && m7pipe == "a b", "telefono: testo ripulito (spazi, |, controllo) e limitato a 160 caratteri");
var m7times = new List<long>();
Ok(MessageRules.RateOk(m7times, 10000, out _), "telefono: primo messaggio sempre permesso");
m7times.Add(10000);
Ok(!MessageRules.RateOk(m7times, 10500, out string m7fast) && m7fast.Contains("veloce"), "telefono: due messaggi ravvicinati rifiutati (cooldown)");
Ok(MessageRules.RateOk(m7times, 11500, out _), "telefono: dopo il cooldown si può scrivere");
var m7many = new List<long>(); for (int m7i = 0; m7i < 20; m7i++) m7many.Add(1000 + m7i * 2000L);
Ok(!MessageRules.RateOk(m7many, 43000, out string m7spam) && m7spam.Contains("Troppi"), "telefono: al massimo 20 messaggi al minuto");
Ok(MessageRules.RateOk(m7many, 200000, out _), "telefono: dopo un minuto il contatore riparte");
var m7mb = new MessageBook { Owner = "ABC12345" };
m7mb.Add("ABC12345", "XYZ98765", "Ciao!", 100, true, 3);
m7mb.Add("XYZ98765", "ABC12345", "Eccomi", 110, false, 3);
m7mb.Add("ABC12345", "XYZ98765", "Tutto bene?", 120, true, 3);
m7mb.Add("XYZ98765", "ABC12345", "Sì grazie", 130, false, 3);
Ok(m7mb.Entries.Count == 3 && m7mb.Seq == 4 && m7mb.Entries[0].Text == "Eccomi" && !m7mb.Entries[0].Read && m7mb.Unread("ABC12345") == 2 && m7mb.Unread("ABC12345", "XYZ98765") == 2 && m7mb.Unread("XYZ98765") == 0, "telefono: storico con tetto e rotazione (i più vecchi escono), non letti contati per destinatario");
var m7mb2 = MessageBook.Parse(m7mb.Pack(), 50);
Ok(m7mb2.Seq == 4 && m7mb2.Entries.Count == 3 && m7mb2.Entries[2].Text == "Sì grazie" && m7mb2.Entries[2].From == "XYZ98765" && m7mb2.Entries[2].To == "ABC12345" && !m7mb2.Entries[2].Read && m7mb2.Entries[1].Text == "Tutto bene?" && m7mb2.Entries[1].Read && m7mb2.With("ABC12345", "XYZ98765").Count() == 3 && m7mb2.With("ABC12345", "ZZZ00000").Count() == 0, "telefono: storico salvato e riletto (KVP messages:<cid>) e conversazione filtrata");
Ok(m7mb2.MarkRead("ABC12345", "XYZ98765") == 2 && m7mb2.Unread("ABC12345") == 0 && m7mb2.MarkRead("ABC12345", "XYZ98765") == 0 && m7mb2.Entries[2].Read, "telefono: aprendo la chat i messaggi ricevuti diventano letti");
var m7esc = new MessageBook { Owner = "ABC12345" }; m7esc.Add("ABC12345", "XYZ98765", "A; B|C.D%", 50, false, 10);
var m7esc2 = MessageBook.Parse(m7esc.Pack());
Ok(m7esc2.Entries.Count == 1 && m7esc2.Entries[0].Text == "A; B|C.D%", "telefono: testo con separatori protetto nel KVP");
Ok(MessageBook.Parse("2|1|1;1|100|ABC12345|XYZ98765|0|ciao").Entries.Count == 0 && MessageBook.Parse("1|1|1;1|100|ABC12345|XYZ98765|2|ciao").Entries.Count == 0 && MessageBook.Parse("1|1|1;1|100|ABC-123|XYZ98765|0|ciao").Entries.Count == 0 && MessageBook.Parse("1|1|1;1|100|ABC12345|XYZ98765|0|").Entries.Count == 0, "telefono: versioni, codici e stati di lettura non validi ignorati");
var m7cb = new ContactBook();
Ok(m7cb.Add("XYZ98765", "Marco Rossi") && m7cb.Add("ZZZ00000", "Giulia") && m7cb.Add("XYZ98765", "Marco R.") && m7cb.Entries.Count == 2 && m7cb.Find("XYZ98765").Name == "Marco R." && m7cb.Find("ZZZ00000").Name == "Giulia", "rubrica: aggiunta, aggiornamento nome e nessun doppione");
var m7cb2 = ContactBook.Parse(m7cb.Pack());
Ok(m7cb2.Entries.Count == 2 && m7cb2.Find("XYZ98765").Name == "Marco R." && m7cb2.Remove("XYZ98765") && m7cb2.Entries.Count == 1 && !m7cb2.Remove("XYZ98765") && ContactBook.Parse("1|2;bad cid|X").Entries.Count == 0, "rubrica: salvata e riletta (KVP contacts:<cid>), rimozione e righe rotte ignorate");
var m7full = new ContactBook();
for (int m7i = 0; m7i < MessageRules.MaxContacts; m7i++) m7full.Add("C" + m7i.ToString("0000000"), "N" + m7i);
Ok(m7full.Entries.Count == MessageRules.MaxContacts && !m7full.Add("ZZZ99999", "Troppo") && m7full.Add("C0000000", "Aggiornato") && m7full.Entries.Count == MessageRules.MaxContacts, "rubrica: massimo 50 contatti, oltre rifiutato ma il nome si aggiorna");
var m7nb = new NoticeBook { Owner = "ABC12345" };
m7nb.Add("warn", "Nuova fattura #1", 100, 3);
m7nb.Add("boh", "Tipo strano", 110, 3);
m7nb.Add("info", "Messaggio da Marco", 120, 3);
m7nb.Add("money", "+$ 100  Stipendio", 130, 3);
Ok(m7nb.Entries.Count == 3 && m7nb.Seq == 4 && m7nb.Entries[0].Text == "Tipo strano" && m7nb.Entries[0].Kind == "info" && m7nb.Unread() == 3 && m7nb.Entries[1].Kind == "info", "notifiche: storico con tetto e rotazione e tipo sconosciuto = info");
var m7nb2 = NoticeBook.Parse(m7nb.Pack(), 10);
Ok(m7nb2.Seq == 4 && m7nb2.Entries.Count == 3 && m7nb2.Entries[2].Text == "+$ 100  Stipendio" && m7nb2.Entries[2].Kind == "money" && !m7nb2.Entries[2].Read && m7nb2.Unread() == 3 && m7nb2.MarkRead(4) == 1 && m7nb2.Unread() == 2 && m7nb2.MarkRead(4) == 0 && m7nb2.MarkRead(0) == 2 && m7nb2.Unread() == 0 && m7nb2.MarkRead(0) == 0, "notifiche: KVP notices:<cid>, lettura singola o di tutte");
Ok(NoticeBook.Parse("2|1|0").Entries.Count == 0 && NoticeBook.Parse("1|1|1;1|100|boh|0|ciao").Entries.Count == 0 && NoticeBook.Parse("1|1|1;1|100|ok|2|ciao").Entries.Count == 0, "notifiche: versioni, tipi e stati di lettura non validi ignorati");
Ok(MessageRules.ClampCap(0) == 10 && MessageRules.ClampCap(99999) == 500 && MessageRules.ClampCap(50) == 50 && MessageRules.ClampNoticeCap(0) == 5 && MessageRules.ClampNoticeCap(99999) == 200 && MessageRules.ClampNoticeCap(30) == 30, "telefono: tetti dei registri limitati (messaggi 10..500, notifiche 5..200)");
// --- M8: criminalità e attività (regole pure)
var ab8 = ActivityBook.Parse("# attività\nraccolta|piantagione|Piantagione|canapa|3|45|15|1700.0,4800.0,42.0,0\nstazione|lab|laboratorio|Laboratorio|948.0,-1446.0,31.0,0\nricetta|bustina|laboratorio|Bustina pronta|canapa:3|bustina:1|10|50\nricetta|senza_stazione|chimica|Roba|canapa:1|bustina:1|5|0\nricetta|storta|laboratorio|Storta|canapa|bustina:1|5|0\nmercato|mercatino|Mercato nero|1120.0,-1430.0,34.5,0\nprezzo|bustina|450\nprezzo|bustina|500\nprezzo|sconosciuto|10\nraccolta|piantagione|Doppione|canapa|3|45|15|1,2,3,0\nsconosciuta|riga\n");
Ok(ab8.Spots.Count == 3 && ab8.Recipes.Count == 1 && ab8.Prices.Count == 1 && ab8.Errors.Count == 6 && ab8.Spot("piantagione").Kind == "raccolta" && ab8.Spot("piantagione").Item == "canapa" && ab8.Spot("piantagione").Qty == 3 && ab8.Spot("piantagione").Cooldown == 45 && ab8.Spot("piantagione").Cap == 15 && ab8.Spot("lab").StationType == "laboratorio" && ab8.Spot("mercatino").Kind == "mercato" && ab8.PriceOf("bustina") == 450 && ab8.PriceOf("canapa") == 0 && ab8.Recipe("senza_stazione") == null && ab8.Recipe("storta") == null && ab8.Errors.Any(e => e.Contains("stazione senza punti")) && ab8.Errors.Any(e => e.Contains("ingredienti")) && ab8.Errors.Any(e => e.Contains("prezzo ripetuto")) && ab8.Errors.Any(e => e.Contains("sconosciuto")) && ab8.Errors.Any(e => e.Contains("ripetuto")) && ab8.Errors.Any(e => e.Contains("sconosciuto: sconosciuta")), "attività: punti, ricette e prezzi letti dal file; righe e ricette sbagliate segnalate e scartate");
var r8 = ab8.Recipe("bustina");
Ok(r8 != null && r8.Station == "laboratorio" && r8.Name == "Bustina pronta" && r8.Inputs.Count == 1 && r8.Inputs[0].Item == "canapa" && r8.Inputs[0].Count == 3 && r8.OutputItem == "bustina" && r8.OutputCount == 1 && r8.Seconds == 10 && r8.Cost == 50 && ab8.RecipesAt("laboratorio").Count() == 1 && ab8.RecipesAt("officina").Count() == 0, "attività: ricetta con ingredienti, risultato, tempo e costo");
var bag8 = new ItemStack[Items.Slots];
Items.Add(bag8, Items.Get("canapa"), 2);
Ok(CraftRules.Missing(bag8, r8) != null && CraftRules.Missing(bag8, r8).Contains("Canapa") && CraftRules.Missing(bag8, r8).Contains("ne hai 2") && !CraftRules.OutputFits(bag8, r8), "attività: ingredienti mancanti segnalati e nessun risultato senza ingredienti");
Items.Add(bag8, Items.Get("canapa"), 4);
Ok(CraftRules.Missing(bag8, r8) == null && CraftRules.OutputFits(bag8, r8) && Items.Count(bag8, "canapa") == 6, "attività: con ingredienti sufficienti la ricetta si può preparare (senza toccare la borsa)");
var bag8b = new ItemStack[Items.Slots];
var med8 = Items.Get("medkit"); for (int i8 = 0; i8 < 4; i8++) bag8b[i8] = new ItemStack { Def = med8, Count = 5 };
bag8b[4] = new ItemStack { Def = Items.Get("water"), Count = 11 };
bag8b[5] = new ItemStack { Def = Items.Get("canapa"), Count = 13 };
Ok(CraftRules.Missing(bag8b, r8) == null && !CraftRules.OutputFits(bag8b, r8), "attività: risultato rifiutato se, tolti gli ingredienti, non c'è peso per metterlo");
Ok(CraftRules.Missing(null, r8) != null && !CraftRules.OutputFits(null, r8) && !CraftRules.OutputFits(bag8, null) && CraftRules.Missing(bag8, null) != null, "attività: borsa o ricetta mancanti gestite senza errori");
var hlog = new List<HarvestEntry>();
long t8 = 100000;
Ok(HarvestRules.Allowed(hlog, t8, 45, 15, 3, out int w8, out _) && w8 == 0 && HarvestRules.Remaining(hlog, t8, 15) == 15 && HarvestRules.CooldownLeft(hlog, t8, 45) == 0, "raccolta: prima raccolta sempre permessa, tetto pieno");
hlog.Add(new HarvestEntry { Time = t8, Qty = 3 });
Ok(HarvestRules.CooldownLeft(hlog, t8 + 1000, 45) == 44 && !HarvestRules.Allowed(hlog, t8 + 1000, 45, 15, 3, out w8, out string hwhy8) && w8 == 44 && hwhy8.Contains("Aspetta"), "raccolta: cooldown per personaggio dopo la raccolta");
Ok(HarvestRules.Allowed(hlog, t8 + 45000, 45, 15, 3, out _, out _) && HarvestRules.Remaining(hlog, t8 + 45000, 15) == 12, "raccolta: allo scadere del cooldown si raccoglie di nuovo e il tetto scende");
for (int i8 = 1; i8 <= 4; i8++) hlog.Add(new HarvestEntry { Time = t8 + i8 * 45000, Qty = 3 });
Ok(HarvestRules.Remaining(hlog, t8 + 4 * 45000, 15) == 0 && !HarvestRules.Allowed(hlog, t8 + 5 * 45000, 45, 15, 3, out _, out string capWhy8) && capWhy8.Contains("tetto orario"), "raccolta: raggiunto il tetto orario (15 pezzi) la raccolta è rifiutata");
HarvestRules.Prune(hlog, t8 + HarvestRules.HourMs + 200000);
Ok(hlog.Count == 0 && HarvestRules.Remaining(hlog, t8 + HarvestRules.HourMs + 200000, 15) == 15 && HarvestRules.CooldownLeft(null, t8, 45) == 0 && HarvestRules.Remaining(null, t8, 15) == 15, "raccolta: dopo un'ora il registro si svuota e il tetto torna pieno");
// --- note dei giocatori
var fb = Feedback.Parse(new Feedback { Id = 7, Cid = "ABC12345", Name = "Mario Rossi", Kind = Feedback.No, Topic = "casa", Text = "armadio; 100% | rotto", Created = now9 }.Pack());
Ok(fb != null && fb.Id == 7 && fb.Text == "armadio; 100% | rotto" && fb.Topic == "casa" && fb.State == Feedback.Open && Feedback.Parse(fb.Pack().Replace("|no|", "|boh|")) == null && !Feedback.ValidTopic("../x"), "note: formato KVP letto e riscritto");
var fbs = new[] { ("A", "ok"), ("A", "no"), ("B", "ok"), ("B", "idea") }.Select((x, i) => new Feedback { Id = i + 1, Cid = x.Item1, Kind = x.Item2, Topic = "casa" }).ToList();
var fsum = FeedbackRules.Summary(fbs);
fbs[2].State = Feedback.Done;
Ok(fsum.Count == 1 && fsum[0].Ok == 1 && fsum[0].No == 1 && string.Join(",", FeedbackRules.Excess(fbs, 2).Select(f => f.Id)) == "3,1" && FeedbackRules.Excess(fbs, 4).Count == 0, "note: conta l'ultimo esito di ognuno; oltre il tetto escono prima quelle fatte");
var fold = FeedbackRules.FromAction("player:Zla#tan#1", "negozio: NON VA - non si apre - mai", 5);
Ok(fold.Name == "Zla#tan" && fold.Kind == Feedback.No && fold.Topic == "negozio" && fold.Text == "non si apre - mai" && FeedbackRules.FromAction("x", "casa: works", 5).Kind == Feedback.Ok && FeedbackRules.FromAction("x", "boh", 5) == null, "note: recuperate le prove del vecchio registro");
Ok(FeedbackRules.CsvRow("a\"b", "=1+1", "x\ny", null) == "\"a\"\"b\";\"'=1+1\";\"x y\";\"\"\r\n", "note: riga per Excel senza formule");
// --- server options: meteo e punti di spawn (pannello admin Server)
Ok(WeatherRules.Normalize(" rain ") == "RAIN" && WeatherRules.Normalize("extrasunny") == "EXTRASUNNY" && WeatherRules.Normalize("PIETRA") == null && WeatherRules.Normalize(null) == null && WeatherRules.Normalize("XMAS") != null, "meteo: nomi validi normalizzati, sconosciuti rifiutati");
var sp9 = new SpawnPoint(12.34f, -56.78f, 9.5f, 180f);
Ok(SpawnPoint.TryParse("12.3,-56.8,9.5,90", out var sp9b) && sp9b.X == 12.3f && sp9b.H == 90f && sp9b.Csv() == "12.3,-56.8,9.5,90.0" && sp9.Csv() == "12.3,-56.8,9.5,180.0" && !SpawnPoint.TryParse("a,b,c", out _) && !SpawnPoint.TryParse(null, out _), "punti: letti, scritti e valori storti rifiutati");
string drift9 = "# commento\nspawn|-1.0,-2.0,3.0,90\nspawn|-4.0,-5.0,6.0,180\n";
string drift9a = SpawnFiles.AddSpawnList(drift9, sp9, out bool ok9);
Ok(ok9 && SpawnFiles.ReadSpawnList(drift9a).Count == 3 && drift9a.Contains("# commento") && SpawnFiles.ReadSpawnList(drift9a)[2].Csv() == sp9.Csv(), "spawn Drift: aggiunto in fondo e commenti restano");
string drift9b = SpawnFiles.SetSpawnList(drift9a, 1, new SpawnPoint(7, 8, 9, 45), out ok9);
bool badIdx9 = SpawnFiles.SetSpawnList(drift9a, 9, sp9, out bool ok9bad) == null && !ok9bad;
Ok(ok9 && SpawnFiles.ReadSpawnList(drift9b)[1].Csv() == "7.0,8.0,9.0,45.0" && badIdx9, "spawn Drift: impostato per indice e indice sbagliato rifiutato");
string drift9c = SpawnFiles.RemoveSpawnList(drift9a, 0, out bool ok9c);
string drift9d = SpawnFiles.RemoveSpawnList(drift9c, 0, out bool ok9d);
string drift9e = SpawnFiles.RemoveSpawnList(drift9d, 0, out bool ok9e);
Ok(ok9c && ok9d && !ok9e && drift9e == null && SpawnFiles.ReadSpawnList(drift9d).Count == 1, "spawn Drift: tolti fino all'ultimo (che resta)");
string arena9 = "# arene\narena|Prima|0,0,0|50\nspawn|1,1,1,0\nspawn|2,2,2,0\narena|Seconda|10,10,10|30\nspawn|3,3,3,0\n";
var arenas9 = SpawnFiles.ReadArenas(arena9);
Ok(arenas9.Count == 2 && arenas9[0].Name == "Prima" && arenas9[0].Spawns.Count == 2 && arenas9[1].Radius == 30f && arenas9[1].Spawns[0].H == 0f, "arene: lette con nome, centro, raggio e spawn");
string arena9a = SpawnFiles.AddArenaSpawn(arena9, 0, new SpawnPoint(5, 5, 5, 90), out bool okA9);
string arena9b = SpawnFiles.SetArenaSpawn(arena9a, 1, 0, new SpawnPoint(6, 6, 6, 45), out bool okB9);
string arena9c = SpawnFiles.RemoveArenaSpawn(arena9a, 0, 0, out bool okC9);
Ok(okA9 && okB9 && okC9 && SpawnFiles.ReadArenas(arena9a)[0].Spawns.Count == 3 && SpawnFiles.ReadArenas(arena9b)[1].Spawns[0].X == 6f && SpawnFiles.ReadArenas(arena9c)[0].Spawns.Count == 2 && SpawnFiles.ReadArenas(arena9a)[1].Spawns.Count == 1, "arene: aggiunto, impostato e tolto lo spawn giusto senza toccare le altre");
string arena9d = SpawnFiles.RemoveArenaSpawn(arena9a, 1, 0, out bool okD9);
Ok(!okD9 && arena9d == null && arena9a.StartsWith("# arene\n") && arena9a.IndexOf("spawn|5.0,5.0,5.0,90.0", StringComparison.Ordinal) > 0 && arena9a.IndexOf("spawn|5.0,5.0,5.0,90.0", StringComparison.Ordinal) < arena9a.IndexOf("arena|Seconda", StringComparison.Ordinal), "arene: l'ultimo spawn non si toglie e il nuovo sta nella sua arena");
string duel9 = "# campi\ncampo|Uno|1,1,1,0|2,2,2,180\ncampo|Due|3,3,3,0|4,4,4,180\n";
string duel9a = SpawnFiles.SetFieldSpawn(duel9, 1, 1, new SpawnPoint(9, 9, 9, 90), out bool okDuel9);
var fields9 = SpawnFiles.ReadFields(duel9a);
bool badField9 = SpawnFiles.SetFieldSpawn(duel9, 2, 0, sp9, out bool okBadField9) == null && !okBadField9;
Ok(okDuel9 && fields9.Count == 2 && fields9[1].A.Csv() == "3.0,3.0,3.0,0.0" && fields9[1].B.Csv() == "9.0,9.0,9.0,90.0" && fields9[0].B.X == 2f && badField9 && duel9a.Contains("# campi"), "duelli: impostato lo spawn giusto, campo sbagliato rifiutato");
string gw9 = "# basi\nbase|Viola|-1,-1,-1,0\nbase|Verdi|1,1,1,0\nzona|Centro|0,0,0|40\n";
var bases9 = SpawnFiles.ReadBases(gw9);
string gw9a = SpawnFiles.SetBase(gw9, 1, new SpawnPoint(8, 8, 8, 270), out bool okGw9);
bool badBase9 = SpawnFiles.SetBase(gw9, 5, sp9, out bool okBadBase9) == null && !okBadBase9;
Ok(okGw9 && bases9.Count == 2 && bases9[0].Name == "Viola" && SpawnFiles.ReadBases(gw9a)[1].Name == "Verdi" && SpawnFiles.ReadBases(gw9a)[1].Spot.H == 270f && SpawnFiles.ReadBases(gw9a)[0].Spot.X == -1f && gw9a.Contains("zona|Centro|0,0,0|40") && badBase9, "Gang War: cambiata una base e tenute l'altra e le zone");
string city9 = "# citta\narrivo|1,2,3,90\nospedale|4,5,6,180\nnegozio|7,8,9\n";
string city9a = SpawnFiles.SetCitySpot(city9, "ospedale", new SpawnPoint(10, 11, 12, 45), out bool okCity9);
var arr9 = SpawnFiles.ReadCitySpot(city9, "arrivo");
bool badCity9 = SpawnFiles.SetCitySpot(city9, "banca", sp9, out bool okBadCity9) == null && !okBadCity9;
Ok(okCity9 && city9a.Contains("ospedale|10.0,11.0,12.0,45.0") && city9a.Contains("arrivo|1,2,3,90") && city9a.Contains("negozio|7,8,9") && arr9 != null && arr9.H == 90f && SpawnFiles.ReadCitySpot(city9a, "ospedale").X == 10f && badCity9, "citta: cambiati arrivo e ospedale senza toccare i negozi");
string cityEn = "arrival|1,2,3,90\nhospital|4,5,6,180\nshop|7,8,9\n";
Ok(SpawnFiles.ReadCitySpot(cityEn, "arrivo").Y == 2f && SpawnFiles.SetCitySpot(cityEn, "arrivo", sp9, out bool okEn9) != null && okEn9, "citta: parole inglesi accettate");
// --- staff e permessi (F10 > Permessi) e strumenti admin: regole pure
Ok(AdminPerms.Normalize("noclip, teletrasporto,noclip,boh,; ") == "teletrasporto,noclip" && !AdminPerms.Has("teletrasporto", "noclip") && AdminPerms.Has("teletrasporto,noclip", "noclip") && AdminPerms.Normalize(string.Join(",", AdminPerms.AllIds)) == "*" && AdminPerms.Expand("*").Count == AdminPerms.AllIds.Length && AdminPerms.Has("*", AdminPerms.Permissions) && AdminPerms.Any("noclip") && !AdminPerms.Any("") && !AdminPerms.Has("", "noclip"), "permessi: elenco ripulito, ordinato, senza doppioni; tutti = * e vuoto = nessuno");
Ok(AdminPerms.ModeratorPreset.All(AdminPerms.Valid) && AdminPerms.SupportPreset.All(AdminPerms.Valid) && !AdminPerms.ModeratorPreset.Contains(AdminPerms.Permissions) && AdminPerms.SupportPreset.Length < AdminPerms.ModeratorPreset.Length && AdminPerms.Valid(AdminPerms.Noclip) && !AdminPerms.Valid("boh") && !AdminPerms.Valid(null), "permessi: scorciatoie moderatore e supporto valide, senza gestione permessi");
Ok(AdminPerms.CommandPerm("soldi") == AdminPerms.Economy && AdminPerms.CommandPerm("/money") == AdminPerms.Economy && AdminPerms.CommandPerm("ban") == AdminPerms.Moderation && AdminPerms.CommandPerm("approva") == AdminPerms.Access && AdminPerms.CommandPerm("start") == AdminPerms.Resources && AdminPerms.CommandPerm("/back") == AdminPerms.Teleport && AdminPerms.CommandPerm("noclip") == AdminPerms.Noclip && AdminPerms.CommandPerm("/schermo") == AdminPerms.Commands && AdminPerms.CommandPerm("refresh") == AdminPerms.Commands && AdminPerms.CommandPerm("quit") == null, "permessi: ogni comando richiede il suo permesso, i comandi sconosciuti nessuno");
Ok(AdminPerms.TryParsePoint("1.5,-2.5,30", out float tpX, out float tpY, out float tpZ) && tpX == 1.5f && tpY == -2.5f && tpZ == 30f && !AdminPerms.TryParsePoint("1,2", out _, out _, out _) && !AdminPerms.TryParsePoint("a,b,c", out _, out _, out _) && !AdminPerms.TryParsePoint("99999,0,0", out _, out _, out _) && !AdminPerms.TryParsePoint("1,2,NaN", out _, out _, out _) && !AdminPerms.TryParsePoint("1;2;3", out _, out _, out _), "teletrasporto: coordinate del segnaposto valide e punti storti o fuori mappa rifiutati");
var se = new StaffEntry { License = "license:abc123def456", Name = "Mario Rossi", Packed = AdminPerms.Normalize("noclip,teletrasporto"), By = "admin|uno", Since = 1700000000 };
var se2 = StaffEntry.Parse(se.Pack());
Ok(se2 != null && se2.License == se.License && se2.Name == "Mario Rossi" && se2.Packed == "teletrasporto,noclip" && se2.By == "admin|uno" && se2.Since == se.Since, "staff: voce salvata e riletta con nome, permessi, data e autore");
Ok(!StaffEntry.ValidLicense("steam:123") && !StaffEntry.ValidLicense("license:a b") && !StaffEntry.ValidLicense("license:") && StaffEntry.Parse("1|license:x|Nome||1|admin") == null && StaffEntry.Parse("2|license:x|Nome|noclip|1|admin") == null && StaffEntry.Parse(se.Pack().Replace("license:abc123def456", "steam:abc")) == null, "staff: licenza non valida, versione sbagliata e permessi vuoti rifiutati");
// --- lingua: ogni testo del codice ha la sua traduzione, con gli stessi segnaposti
string srcDir = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(args[0])), "../../../../../src"));
var english = L.Catalogue.ToDictionary(kv => kv.Key, kv => kv.Value);
var used = new HashSet<string>();
foreach (string file in Directory.GetFiles(srcDir, "*.cs", SearchOption.AllDirectories).Where(f => !f.Replace('\\', '/').Contains("/obj/") && !Path.GetFileName(f).StartsWith("Lang")))
    foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(File.ReadAllText(file), "L\\.T\\(\"((?:[^\"\\\\\n]|\\\\.)*)\""))
        used.Add(m.Groups[1].Value.Replace("\\\"", "\"").Replace("\\n", "\n").Replace("\\\\", "\\"));
var missing = used.Where(k => !english.ContainsKey(k)).ToList();
Ok(used.Count > 500 && missing.Count == 0, "lingua: " + used.Count + " testi del codice tradotti in inglese" + (missing.Count > 0 ? ", mancano: " + string.Join(" / ", missing) : ""));
Func<string, string> marks = x => string.Join(",", System.Text.RegularExpressions.Regex.Matches(x, "\\{\\d").Cast<System.Text.RegularExpressions.Match>().Select(m => m.Value).Distinct().OrderBy(v => v));
var uneven = english.Where(kv => marks(kv.Key) != marks(kv.Value)).Select(kv => kv.Key).ToList();
Ok(uneven.Count == 0, "lingua: segnaposti uguali nelle due lingue" + (uneven.Count > 0 ? ", diversi in: " + string.Join(" / ", uneven) : ""));
Ok(L.Lang == "it" && L.T("Livello {0}", 3) == "Livello 3" && L.T("100% {a}") == "100% {a}" && L.T(null) == null, "lingua: senza impostazione resta l'italiano");
L.Use("EN-us");
var enBook = JobBook.Parse(File.ReadAllText(args[0]));
Ok(L.English && L.T("Livello {0}", 3) == "Level 3" && L.T("testo mai visto") == "testo mai visto" && Items.Get("water").Label == "Water" && enBook.Errors.Count == 0 && enBook.Get("police").Label == "Police" && enBook.Get("police").Grades[2].Name == "Commissioner", "lingua: con en testi, oggetti e lavori in inglese");
var enCfg = JobBook.Parse("[general]\njob_center = 1,2,3\npay_rpfull = 2\n[courier]\nname = Courier\ntype = deliveries\nhiring = invite\nbase = 1,2,3\npoints = shops\nfunds = yes\npowers = none\ngrade = Rookie | 10 | 0 | 0\ngrade = Boss | 20 | 5 | appointment\n[points: shops]\npoint = 1,2,3\npoint = 4,5,6");
Ok(enCfg.Errors.Count == 0 && enCfg.MultiplierOf("rpfull") == 2f && enCfg.Get("courier").Kind == JobKind.Consegne && !enCfg.Get("courier").Open && enCfg.Get("courier").Cash && enCfg.Get("courier").Grades[1].Needs == -1 && enCfg.Get("courier").Points.Count == 2, "lingua: lavori.cfg si puo' scrivere anche con parole inglesi " + string.Join(" / ", enCfg.Errors));
Ok(GarageBook.Parse("impound|city|City Impound|1,2,3,4|50\ndealer|pdm|PDM|1,2,3,4|0").Errors.Count == 0 && ClothingBook.Parse("hat|1|2").PriceIn(Ev.RpFull, "cappello") == 2, "lingua: garage.txt e abbigliamento.txt accettano le parole inglesi");
L.Use("it");
Ok(L.T("Livello {0}", 3) == "Livello 3" && Items.Get("water").Label == "Acqua", "lingua: si torna all'italiano");
Console.WriteLine((n - bad) + "/" + n + " prove su .NET " + Environment.Version);
return bad;
