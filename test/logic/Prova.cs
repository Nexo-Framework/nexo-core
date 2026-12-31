using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Nexo;

int bad = 0, n = 0;
void Ok(bool c, string what) { n++; if (!c) bad++; Console.WriteLine((c ? "ok   " : "NO   ") + what); }

var book = JobBook.Parse(File.ReadAllText(args[0]));
Ok(book.Errors.Count == 0 && (book.Get("cyber") == null ? book.Jobs.Count == 6 : book.Jobs.Count == 7 && book.Get("cyber").Open == false && book.Get("cyber").Grades.Count == 4) && book.Get("police") != null && book.Get("police").Powers == "police" && book.Get("police").ServiceWeapons == "WEAPON_PISTOL:48,WEAPON_NIGHTSTICK:1" && book.Get("police").ServiceArmor == 50 && book.Get("police").Grades.Count == 3 && !book.Get("police").Open && book.Get("corriere").Powers == "", "lavori.cfg letto senza errori (7 lavori, cyber e polizia con poteri e armi di servizio)");
var c = book.Get("corriere");
Ok(c.Promote(0, 24) == 0 && c.Promote(0, 25) == 1 && c.Promote(0, 100) == 2 && book.Get("medico").Promote(1, 9999) == 1, "promozioni: a compiti e per nomina");
Ok(c.Pay(70, 2, 2f) == 175, "paga con aumento di grado e moltiplicatore");
var shift = new Shift(c, new Random(3));
var steps = Enumerable.Range(0, 12).Select(_ => shift.Next(new Place())).ToList();
Ok(steps[5].Kind == StepKind.BackToBase && steps[6].Number == 1 && steps.Take(5).Select(s => s.At.ToString()).Distinct().Count() == 5, "giro: 5 tappe diverse, sede, nuovo giro");
var wrong = JobBook.Parse("[generale]\ncentro_impiego = a,b\n[x y]\nnome = X\n[z]\nsede = 1,2,3\ngrado = Uno | tanto | 0 | 0\n[ok]\nsede = 1,2,3\ngrado = Uno | 5 | 0 | 0\ntesto senza uguale");
Ok(wrong.Jobs.Count == 1 && wrong.Get("ok") != null && wrong.Errors.Count == 5, "file con errori: il lavoro giusto resta, " + wrong.Errors.Count + " avvisi");
Ok(WeaponList.Parse("WEAPON_A|rifle|Uno;rotta;WEAPON_B|smg| Due ;|x|y").Count == 2 && WeaponList.Parse("WEAPON_A|rifle|Uno")[0][2] == "Uno" && WeaponList.Parse(null).Count == 0, "armi dei moduli: lette, righe rotte saltate");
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
Ok(ClothingBook.Slots.Length == 11 && ClothingBook.Find("maglia").Index == Look.Cloth + 10 && ClothingBook.Find("sotto").Index == Look.Cloth + 8 && ClothingBook.Find("braccia").Index == Look.Cloth && ClothingBook.Find("pantaloni").Index == Look.Cloth + 2 && ClothingBook.Find("scarpe").Index == Look.Cloth + 4 && ClothingBook.Find("collane").Index == Look.Cloth + 6 && ClothingBook.Find("cappello").Index == Look.Prop && ClothingBook.Find("cappello").None && ClothingBook.Find("occhiali").Index == Look.Prop + 2 && ClothingBook.Find("occhiali").Prop && !ClothingBook.Find("pantaloni").None && ClothingBook.Find("boh") == null, "abbigliamento: 8 tipi derivati dai valori di Look (indici uguali a look.ts)");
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
{
    string corre = ClockRules.FromRequest("23:59|1", 1000), ferma = ClockRules.FromRequest("18:30|0", 1000);
    Ok(ferma == "f|66600" && ClockRules.Now(ferma, 999999) == 66600 && !ClockRules.Runs(ferma) && ClockRules.Runs(corre) && ClockRules.Now(corre, 1000) == 86340 && ClockRules.Now(corre, 1004) == 60 && ClockRules.Now(corre, 1000 + 2880) == 86340 && ClockRules.Now(ClockRules.FromRequest("06:00|1", 63900000000L), 63900000002L) == 21660, "orario: fermo resta, scorre 30 volte, passa la mezzanotte, giorno di 48 minuti");
    Ok(ClockRules.FromRequest("24:00|0", 0) == null && ClockRules.FromRequest("12:60|0", 0) == null && ClockRules.FromRequest("12:00|2", 0) == null && ClockRules.FromRequest("-1:00|0", 0) == null && ClockRules.FromRequest(null, 0) == null && ClockRules.Normalize("f|90000") == ClockRules.Default && ClockRules.Normalize(null) == ClockRules.Default && ClockRules.Now("x", 5) == 43200, "orario: testo storto rifiutato, senza scelta mezzogiorno");
}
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
// --- telefono di un altro script: F3
Func<bool, bool, string, string, bool, PhoneStep> f3 = PhoneKeyRules.Press;
Ok(f3(false, false, Ev.RpFull, null, true) == PhoneStep.Own && f3(true, false, Ev.Lobby, null, true) == PhoneStep.Own, "F3: senza un altro telefono, o fuori dall'RP, apre il nostro");
Ok(f3(true, false, Ev.RpFull, null, true) == PhoneStep.Outside && f3(true, false, Ev.RpSemi, null, true) == PhoneStep.Outside, "F3: in Full RP e Semi RP apre quello dell'altro script");
Ok(f3(true, true, Ev.RpFull, null, true) == PhoneStep.Outside && f3(true, true, Ev.Lobby, null, true) == PhoneStep.Outside, "F3: richiude il telefono dell'altro script");
Ok(f3(true, false, Ev.RpFull, "phone", true) == PhoneStep.Close && f3(true, false, Ev.RpFull, null, false) == PhoneStep.None, "F3: chiude le app aperte con F9, e non fa nulla prima di entrare");
// --- aspetto: voci nuove, personaggi vecchi, tatuaggi
string oldLook = string.Join(",", Look.DefaultMale.Split(',').Take(Look.OldLength));
var up = Look.Parse(oldLook);
Ok(up != null && up.Length == 90 && Look.Pack(up) == Look.DefaultMale && Enumerable.Range(0, 13).Select(Look.OverlayAt).Distinct().Count() == 13 && Look.OverlayAt(8) == 69 && Look.PropAt(1) == 67 && Look.PropAt(4) + 2 == Look.Length, "aspetto: i personaggi da 69 numeri restano validi e le voci nuove partono vuote");
Ok(Look.Parse(Look.DefaultMale + ",0,566").Length == 92 && Look.Parse(Look.DefaultMale + ",5,5") == null && Look.Parse(Look.DefaultMale + ",567") == null && Look.Parse(Look.DefaultMale + ",-1") == null
   && Look.Parse(Look.DefaultMale + "," + string.Join(",", Enumerable.Range(0, 64))) != null && Look.Parse(Look.DefaultMale + "," + string.Join(",", Enumerable.Range(0, 65))) == null && Look.Parse(oldLook + ",0") == null, "aspetto: tatuaggi da 0 a 64, senza doppioni e solo del catalogo");
var bodies = new List<int>();
foreach (System.Text.RegularExpressions.Match row in System.Text.RegularExpressions.Regex.Matches(File.ReadAllText("../../web/src/lib/tattoos.ts"), "\\[\"(?:[^\"\\\\]|\\\\.)*\", [0-5], ([1-3])\\]")) bodies.Add(int.Parse(row.Groups[1].Value));
Ok(Tattoos.Count == 567 && bodies.Count == Tattoos.Count && bodies.Select((b, i) => (Tattoos.Get(i, false, out _, out _) ? 1 : 0) + (Tattoos.Get(i, true, out _, out _) ? 2 : 0) == b).All(x => x) && !Tattoos.Get(567, false, out _, out _), "tatuaggi: stesso ordine nel gioco e nell'interfaccia");
// --- Drift: gara, NOS e gomme
var track = new List<SpawnPoint> { new SpawnPoint(100, 0, 0, 0), new SpawnPoint(100, 100, 0, 0), new SpawnPoint(0, 0, 0, 0) };
var gateR = new RaceGate(0, 0, 5, 0, -100, 100, 0, 18, RaceGate.Look.Next); var gateL = new RaceGate(0, 0, 5, 0, -100, -70, 70, 18, RaceGate.Look.Next); var gateEnd = new RaceGate(0, 0, 5, 0, -100, 0, 0, 18, RaceGate.Look.Finish);
var quads = new List<RaceGate.Quad>(); gateEnd.Build(quads, 0, -50, 0);
Ok(Math.Abs(gateR.Turn - 90) < 0.1 && Math.Abs(gateL.Turn + 45) < 0.1 && gateEnd.Turn == 0 && gateEnd.Rx > 0.99 && gateR.HalfWidth == 9 && quads.Count == 12 + 5 && quads.Count(q => q.Tex == "arrivo") == 1 && quads.All(q => q.A >= 0 && q.A <= 255), "checkpoint: frecce verso la curva giusta, traguardo dritto a scacchi");
Ok(new Race(new List<SpawnPoint> { new SpawnPoint(0, 0, 1, 77), new SpawnPoint(0, 100, 1, 0) }, 1, 5) is Race hr && hr.Move(new Racer(), 0, 0, 1) == RacePass.Checkpoint && hr.Back(new Racer { Next = 1 }).H == 77, "gara: si riparte girati come la strada");
var laps = new BestLaps("90000||Vecchio");
Ok(laps.Add("a", "Uno|x", 80000) && !laps.Add("a", "Uno|x", 85000) && laps.Add("a", "Uno|x", 70000) && laps.Count == 2 && laps.Add("b", "Vecchio", 95000) && laps.Count == 2 && !laps.Add("c", "Zero", 0), "giri migliori: un tempo per pilota, il vecchio record passa a chi ha lo stesso nome");
Ok(laps.Public(1).Contains("Uno x") && !laps.Public(5).Contains("\"a\"") && new BestLaps(laps.Save()).Save() == laps.Save(), "giri migliori: salvati e riletti uguali, fuori escono solo nome e tempo");
for (int i = 0; i < 20; i++) laps.Add("p" + i, "P" + i, 60000 + i);
Ok(laps.Count == BestLaps.Max && laps.Save().StartsWith("60000|p0"), "giri migliori: al massimo dieci, dal piu' veloce");
var race = new Race(track, 2, 10);
var r1 = new Racer { Id = 1 }; var r2 = new Racer { Id = 2 }; race.Racers.Add(r1); race.Racers.Add(r2); race.Go(1000);
Ok(race.Move(r1, 0, 0, 1100) == RacePass.None && race.Back(r1) == null && race.Move(r1, 80, 0, 2000) == RacePass.None && race.Move(r1, 120, 0, 2100) == RacePass.Checkpoint && race.Move(r2, 50, 0, 2100) == RacePass.None && race.Order()[0] == r1, "gara: il checkpoint vale anche se tra due letture lo si attraversa");
Ok(race.Move(r1, 0, 0, 3000) == RacePass.None && race.Move(r1, 100, 100, 4000) == RacePass.Checkpoint && Math.Abs(race.Back(r1).H - 135) < 0.1 && race.Move(r1, 0, 0, 11000) == RacePass.Lap && r1.LastLap == 10000 && r1.Lap == 2, "gara: i checkpoint si prendono in ordine, giro cronometrato, ripartenza verso il prossimo");
race.Move(r1, 100, 0, 12000); race.Move(r1, 100, 100, 13000);
Ok(race.Move(r1, 0, 0, 19000) == RacePass.Finish && r1.BestLap == 8000 && r1.Total == 18000 && r1.Place == 1 && !race.Over && race.Move(r1, 100, 0, 20000) == RacePass.None && Race.Time(64825) == "1:04.82", "gara: arrivo, miglior giro e tempo totale");
Ok(Nos.Burn(1, 1) == 0 && Nos.Refill(99, true, 1) == 100 && Nos.Push(78, 0.1f) == 0f && Nos.Push(20, 0.1f) > 0.6f, "NOS: si consuma, si ricarica e ha un limite di velocità");
var hot = new TyreHeat(); for (int i = 0; i < 600; i++) hot.Step(0.05, 60, 40, 0.9, true, false); double rear = hot.RearLeft, front = hot.FrontLeft; for (int i = 0; i < 2000; i++) hot.Step(0.05, 100, 0, 0.5, false, false);
Ok(rear > front && rear <= 135 && hot.RearLeft == 28, "gomme: in derapata scaldano di più dietro, poi si raffreddano");
Ok(SpawnFiles.ReadSpawnList("spawn|1,2,3,4\ncheckpoint|5,6,7,0", "checkpoint").Count == 1 && SpawnFiles.RemoveSpawnList("spawn|1,2,3,4\ncheckpoint|5,6,7,0", 0, out bool okCp, "checkpoint", 0).Trim() == "spawn|1,2,3,4" && okCp, "checkpoint della gara: letti e tolti senza toccare le partenze");
// --- danno delle armi del PvP
var dmgFile = File.ReadAllText(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(args[0])), "../../ench_danno/data/armi.txt"));
var dmg = DamageBook.Parse(dmgFile);
Ok(dmg.Errors.Count == 0 && dmg.All.Count == 14 && dmg.All.Where(w => w.Head).Select(w => w.Name).OrderBy(x => x, StringComparer.Ordinal).SequenceEqual(new[] { "WEAPON_GLOCK20", "WEAPON_PISTOL50", "WEAPON_REVOLVER_MK2_STARKILLER", "WEAPON_SNIPERRIFLE" }), "danno: 14 armi, colpo in testa mortale su pistole e cecchino");
var glock = dmg.Get("WEAPON_GLOCK20");
Ok(DamageBook.Modifier(glock, 26) == 1f && DamageBook.Load(glock, "39|0") && glock.Changed && Math.Abs(DamageBook.Modifier(glock, 26) - 1.5f) < 0.001 && !DamageBook.Load(glock, "0|1") && !DamageBook.Load(glock, "x") && DamageBook.Save(glock) == "39|0", "danno: moltiplicatore e salvataggio");
var back = DamageBook.Unpack(DamageBook.Pack(new[] { "arena" }, dmg.All), out string[] dmgModes);
Ok(dmgModes.Single() == "arena" && back.Count == 14 && back.Zip(dmg.All, (x, y) => x.Name == y.Name && x.Damage == y.Damage && x.Head == y.Head && x.Base == y.Base && x.Gta == y.Gta).All(x => x) && DamageBook.Unpack("", out _).Count == 0, "danno: quello che parte dal server arriva uguale");
var loss = new LossMeter(); loss.Sample(100, 50, 0); loss.Sample(100, 24, 16); int firstHit = loss.Take(20); int pellet = loss.Take(21); loss.Sample(90, 0, 40); int mixed = loss.Take(40); loss.Sample(70, 0, 100);
Ok(firstHit == 26 && pellet == 0 && mixed == 34 && loss.Take(100 + LossMeter.KeepMs + 1) == 0, "danno: conta vita e giubbotto persi, una volta sola, e scorda le cadute");
loss.Sample(100, 50, 1000); Ok(loss.Take(1000) == 0, "danno: curarsi o ricomparire non e' un colpo");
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
// --- cambio della Mirage: valori dal file, marce, frizione, 300 km/h con aria e motore diversi da quelli stimati
var gs = GearSetup.Parse(File.ReadAllText(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(args[0])), "../../../../../test/logic/mirage.txt")));
Ok(gs.Gears == 6 && gs.Top == 300 && gs.FlatVel == 236 && Math.Abs(gs.Ratio(6) - 0.902f) < 0.002f && gs.Ratio(1) > 2.2f && gs.NeedClutch, "mirage: 6 marce e 300 km/h");
Ok(GearSetup.Parse("[mirage]\nmarce = 100, 90, x\nvelocita_massima = abc").Gears == 6 && GearSetup.Parse(null).Top == 300, "mirage: valori sbagliati ignorati");
var gb = new Gearbox(gs); gb.Reset(0);
Ok(gb.Gear == 0 && !gb.Shift(1, 0, 0) && gb.Shift(1, 1, 0) && !gb.Shift(-1, 1, 40) && gb.Shift(-1, 1, 0) && !gb.Shift(-1, 1, 0) && gb.Shift(1, 1, 0) && gb.Shift(1, 1, 100) && gb.Shift(1, 1, 150) && !gb.Shift(-1, 1, 190) && gb.Gear == 3, "mirage: si parte in folle, senza frizione non si cambia, niente scalata fuori giri");
Ok(gs.Tacho(Gearbox.Idle) == 1300 && Math.Abs(gs.Tacho(1) - 15000) < 2 && gs.Tacho(0) == 0 && Math.Abs(gs.Tacho(0.3f) - gs.Tacho(0.2999f)) < 30 && gs.TachoGame(0.2f) == 1300 && gs.TachoGame(1) == 15000, "mirage: contagiri da 1300 al minimo a 15000 al limitatore, senza salti");
{ var idle = new Gearbox(gs); idle.Reset(0); for (int i = 0; i < 300; i++) idle.Step(1 / 60f, 0, 0, 0, false, 0, true); int at = gs.Tacho(idle.Engine); Ok(at > 1100 && at < 1400, $"mirage: in folle senza gas il motore sta al minimo ({at} giri)"); }
gb.Reset(230); Ok(gb.Gear == 5, "mirage: salendo in corsa prende la marcia giusta");
// Una moto finta: il gioco spinge gas x Power, senza nessun limite suo. Il limitatore deve essere tutto di Gearbox.
float Ride(Gearbox g, float v, float dt, float gas, float clutch, float force = 1, float air = 1)
{
    g.Step(dt, v * 3.6f, gas, clutch, false, 0, true);
    float a = Math.Min(1.25f * 9.81f, gas * gs.Base * force * g.Power) + g.Push - 0.0005f * air * v * v;
    return Math.Max(0, v + a * dt);
}
Gearbox First() { var g = new Gearbox(gs); g.Reset(0); g.Shift(1, 1, 0); return g; }
string tops = ""; bool limited = true;
foreach (float fps in new[] { 30f, 60f, 144f }) for (int gear = 1; gear <= 5; gear++)
{
    var g = First(); float v = 0, top = 0;
    for (float t = 0; t < 60; t += 1 / fps)
    {
        bool upNow = g.Gear < gear && v * 3.6f > gs.Speeds[g.Gear - 1] * 0.9f;
        if (upNow) g.Shift(1, 1, v * 3.6f);
        v = Ride(g, v, 1 / fps, 1, t < 0.3f ? 1 - t / 0.3f : 0, 1.3f, 0.6f); if (g.Gear == gear) top = Math.Max(top, v * 3.6f);
    }
    if (g.Gear != gear || top > gs.Speeds[gear - 1] * 1.03f || top < gs.Speeds[gear - 1] * 0.95f) limited = false;
    if (fps == 60) tops += $" {gear}a {top:0}";
}
Console.WriteLine("     mirage: massima di ogni marcia" + tops);
Ok(limited, "mirage: ogni marcia si ferma al suo limitatore, anche se il gioco non la ferma");
var st = First(); for (int i = 0; i < 60; i++) st.Step(1 / 60f, 0, 0, 1, false, 0, true); bool idles = !st.Stalled; for (int i = 0; i < 30; i++) st.Step(1 / 60f, 0, 0, 0, false, 0, true);
Ok(idles && st.Stalled && st.Power == 0 && st.Rpm == 0, "mirage: da fermi in prima, frizione lasciata di colpo senza gas: motore spento");
for (int i = 0; i < 60; i++) st.Step(1 / 60f, 0, 1, 0, false, 0, true); bool stays = st.Stalled; for (int i = 0; i < 60; i++) st.Step(1 / 60f, 0, 1, 1, false, 0, true);
Ok(stays && !st.Stalled && st.Rpm > 0.8f, "mirage: il solo gas non lo riaccende, con la frizione tirata si'");
var soft = First(); float sv = 0; for (float t = 0; t < 4; t += 1 / 60f) sv = Ride(soft, sv, 1 / 60f, 0.25f, Math.Max(0, 1 - t / 2.5f)); Ok(!soft.Stalled && sv * 3.6f > 10, $"mirage: frizione lasciata piano con un filo di gas: parte ({sv * 3.6f:0} km/h, spento {soft.Stalled})");
var stop = new Gearbox(gs); stop.Reset(60); for (float k = 60; k > 0; k -= 0.5f) stop.Step(1 / 60f, k, 0, 0, true, 0, true); stop.Step(1 / 60f, 0, 0, 0, true, 0, true); Ok(stop.Stalled, "mirage: fermarsi in marcia senza frizione spegne il motore");
var third = First(); third.Shift(1, 1, 0); third.Shift(1, 1, 0); for (int i = 0; i < 60; i++) third.Step(1 / 60f, 0, 0.2f, 1 - i / 60f, false, 0, true); Ok(third.Stalled, "mirage: partire in terza con poco gas spegne il motore");
// --- lo stesso cambio sulle auto del Drift: ruote dietro che possono pattinare, retromarcia, marce prese dal gioco
{
    var car = GearSetup.Car(File.ReadAllText(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(args[0])), "../../ench_drift/data/cambio.txt")));
    Ok(car.HasReverse && car.NeedClutch && car.MaxRpm == 7500 && !car.Fit(150, new[] { 1f, 2f }, 0.3f) && !car.Fit(0, new[] { 3.33f, 0.9f }, 0.3f), "auto: valori dal file, rapporti senza senso rifiutati");
    float[][] sets = { new[] { 3.33f, 1.95f, 1.36f, 1.05f, 0.9f }, new[] { 3.33f, 1.9f, 1.3f, 0.9f }, new[] { 3.33f, 1.95f, 1.36f, 1.05f, 0.9f, 0.76f } };
    string carBad = ""; int runs = 0;
    foreach (var ratios in sets) foreach (float force in new[] { 0.2f, 0.3f, 0.45f }) foreach (float fps in new[] { 30f, 60f, 144f }) foreach (float gripMax in new[] { 7f, 11f, 15f })
    {
        car.Fit(140, ratios, force);
        float dt = 1 / fps;
        // v = auto, w = giro delle ruote dietro (m/s): se il motore spinge piu' della gomma la ruota gira a vuoto.
        void Go(Gearbox g, ref float v, ref float w, float gas, float clutch)
        {
            g.Step(dt, Math.Max(v, w) * 3.6f, gas, clutch, false, 0, true);
            for (int k = 0; k < 10; k++)
            {
                float drive = gas * car.Base * g.Power, tyre = GearSetup.Clamp((w - v) * 40, -gripMax, gripMax);
                w = Math.Max(0, w + (drive - tyre) / 0.12f * dt / 10); v = Math.Max(0, v + (tyre - 0.0006f * v * v) * dt / 10);
            }
            v = Math.Max(0, v + g.Push * dt);
        }
        for (int gear = 1; gear <= Math.Min(3, ratios.Length); gear++)
        {
            var g = new Gearbox(car); g.Reset(0); g.Shift(1, 1, 0); float v = 0, w = 0, top = 0; bool died = false;
            for (float t = 0; t < 40; t += dt)
            {
                if (g.Gear < gear && v * 3.6f > car.Speeds[g.Gear - 1] * 0.85f) g.Shift(1, 1, v * 3.6f);
                Go(g, ref v, ref w, 1, t < 0.4f ? 1 - t / 0.4f : 0); died |= g.Stalled; if (g.Gear == gear) top = Math.Max(top, v * 3.6f);
            }
            runs++;
            if (died || g.Gear != gear || top > car.Speeds[gear - 1] * 1.05f || top < car.Speeds[gear - 1] * 0.85f) carBad += $" [{ratios.Length}m f{force} {fps}fps g{gripMax} marcia {gear}: {top:0} su {car.Speeds[gear - 1]:0}, spento {died}]";
        }
        var slow = new Gearbox(car); slow.Reset(0); slow.Shift(1, 1, 0); float sv2 = 0, sw = 0; bool off = false;
        for (float t = 0; t < 5; t += dt) { Go(slow, ref sv2, ref sw, 0.3f, Math.Max(0, 1 - t / 2.5f)); off |= slow.Stalled; }
        var dump = new Gearbox(car); dump.Reset(0); dump.Shift(1, 1, 0); float dv = 0, dw = 0; for (float t = 0; t < 1; t += dt) Go(dump, ref dv, ref dw, 0, 0);
        if (off || sv2 < 2 || !dump.Stalled) carBad += $" [{ratios.Length}m f{force} {fps}fps g{gripMax}: partenza piano {sv2 * 3.6f:0} km/h spento {off}, senza gas spento {dump.Stalled}]";
    }
    Ok(carBad == "", $"auto: {runs} partenze a gas pieno, ogni marcia al suo limitatore, partenza piano e spegnimento{carBad}");
    car.Fit(140, sets[0], 0.3f);
    var rev = new Gearbox(car); rev.Reset(0); bool into = rev.Shift(-1, 1, 0) && rev.Gear == -1 && !rev.Shift(-1, 1, 0); float rv = 0; bool stalled = false, forward = false;
    for (int i = 0; i < 900; i++) { rev.Step(1 / 60f, rv * 3.6f, 0.6f, Math.Max(0, 1 - i / 60f), false, 0, true); rv = Math.Max(0, rv + (rev.Push - 0.001f * rv * rv) / 60f); stalled |= rev.Stalled; forward |= rev.Power > 0; }
    Ok(into && !stalled && !forward && rv * 3.6f > 20 && rv * 3.6f < car.Speeds[0] * 1.05f && !rev.Shift(1, 1, 30) && rev.Shift(1, 1, 3) && rev.Gear == 0, $"auto: retromarcia sotto la folle, spinge indietro fino al suo limitatore ({rv * 3.6f:0} km/h)");
    var fast = new Gearbox(car); fast.Reset(60); Ok(!fast.Shift(-1, 1, 160) && fast.Gear >= 2, "auto: niente retro o fuorigiri in corsa");
}
var push = new Gearbox(gs); push.Reset(100); push.Step(1 / 60f, 100, 0, 0, false, 0, true); for (int i = 0; i < 30; i++) push.Step(1 / 60f, 100, 0, 0, false, 0, true); float low = push.Push; push.Shift(-1, 1, 100); for (int i = 0; i < 60; i++) push.Step(1 / 60f, 100, 0, 0, false, 0, true); Ok(low < -0.3f, "mirage: a gas chiuso c'e' il freno motore");
var kick = First(); for (int i = 0; i < 60; i++) kick.Step(1 / 60f, 0, 1, 1, false, 0, true); bool revs = kick.Power == 0 && kick.Rpm > 0.88f && kick.Rpm <= 1; kick.Step(1 / 60f, 5, 1, 0, false, 0, true); bool kicked = kick.Lift > 4 && kick.Power > 2.5f;
kick.Step(1 / 60f, 20, 1, 0, false, 70, true); Ok(revs && kicked && kick.Lift == 0 && kick.Power < 1, "mirage: frizione, giri liberi e strappo che alza la ruota; oltre l'angolo il gas si chiude");
var sp = new StickPedals(); sp.Step(0, 0.56f); bool half = sp.Brake > 0.4f && sp.Brake < 0.6f && sp.HandBrake == 0; sp.Step(0.3f, 0.95f); bool full = sp.Brake == 1; sp.Step(0, 0); sp.Step(0, -0.95f); bool hand = sp.HandBrake > 0.95f && sp.Brake == 0; sp.Step(0, 0); sp.Step(0.9f, 0); sp.Step(0.9f, 0.6f); bool cam = !sp.Pedals && sp.Brake == 0;
Ok(half && full && hand && cam, "mirage: levetta destra: freno e freno a mano con la pressione, telecamera di lato");
double worst = 0, over = 0, slowest = 0;
foreach (bool auto in new[] { true, false }) foreach (float force in new[] { 0.7f, 1f, 1.3f }) foreach (float air in new[] { 0.6f, 1f, 1.7f }) foreach (float fps in new[] { 30f, 144f })
{
    var g = auto ? new Gearbox(gs) : First(); float v = 0, dt = 1 / fps, reached = 0, max = 0; int ag = 1;
    for (float t = 0; t < 90; t += dt)
    {
        float kmh = v * 3.6f;
        if (auto) { g.Auto(dt, kmh, 1, false, 0, true); if (ag < 6 && kmh > gs.Speeds[ag - 1] * 0.95f) ag++; }
        else { if (g.Gear < 6 && kmh > gs.Speeds[g.Gear - 1] * 0.95f) g.Shift(1, 1, kmh); g.Step(dt, kmh, 1, t < 0.3f ? 1 - t / 0.3f : 0, false, 0, true); ag = g.Gear; }
        float a = auto && kmh > gs.Speeds[ag - 1] ? 0 : Math.Min(1.25f * 9.81f, 0.55f * force * gs.Ratio(auto ? ag : 6) * 9.81f * g.Power) + g.Push;
        v = Math.Max(0, v + (a - 0.0005f * air * v * v) * dt);
        if (reached == 0 && v * 3.6f >= 298.5f) reached = t; max = Math.Max(max, v * 3.6f);
    }
    if (reached == 0) { worst++; Console.WriteLine($"     mirage: non arriva: auto {auto}, motore {force}, aria {air}, {fps} fps, marcia {ag}, massima {max:0}, spento {g.Stalled}"); } slowest = Math.Max(slowest, reached); over = Math.Max(over, max);
}
Console.WriteLine($"     mirage: casi mancati {worst}, massima {over:0.0} km/h, tempo peggiore {slowest:0.0} s");
Ok(worst == 0 && over < 306 && slowest < 45, "mirage: arriva a 300 e si ferma li' in automatico e in manuale, con motore dal 70 al 130% e aria dal 60 al 170%");
// --- le altre moto: valori uguali a handling.meta, ogni marcia al suo limitatore, velocita' massima, freni separati
{
    string here = Path.GetDirectoryName(Path.GetFullPath(args[0])), models = Path.Combine(here, "../../..", Directory.Exists(Path.Combine(here, "../../../[terzi]")) ? "[terzi]" : "[premium]", "nexo_moto_modelli/data");
    var all = GearSetup.All(File.ReadAllText(Path.Combine(here, "../../ench_mirage/data/mirage.txt")));
    Ok(all.Count == 5 && all.Select(x => x.Model).Distinct().Count() == 5 && all.All(x => x.Gears == 6 && x.NeedClutch && !x.Bars && x.Desc.Length > 0 && x.Horses > 0 && x.Weight > 0) && all[1].WheelieMax == all[0].WheelieMax, "moto: cinque moto lette dal file, il resto preso dalla prima");
    Ok(GearSetup.All(null).Count == 1 && GearSetup.All("[a]\nmodello = x\n[a]\nmodello = y\n[vuota]\npeso = 3").Count == 1, "moto: file vuoto, doppioni e sezioni senza modello");
    string meta = "", ride = "";
    foreach (var b in all)
    {
        string file = Path.Combine(models, b.Id, "handling.meta"), h = File.Exists(file) ? File.ReadAllText(file) : "";
        float Val(string key) => float.Parse(System.Text.RegularExpressions.Regex.Match(h, "<" + key + " value=\"([^\"]+)").Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
        if (!h.Contains("<handlingName>" + b.Model + "<") || Val("fInitialDriveMaxFlatVel") != b.FlatVel || Math.Abs(Val("fInitialDriveForce") - b.Force) > 0.001f || (int)Val("fMass") != b.Weight || Val("nInitialDriveGears") != b.Gears) meta += " " + b.Id;
        string told = "";
        foreach (float force in new[] { 0.7f, 1f, 1.3f }) foreach (float air in new[] { 0.6f, 1f, 1.5f }) foreach (float fps in new[] { 30f, 60f, 144f })
        {
            var g = new Gearbox(b); g.Reset(0); g.Shift(1, 1, 0); float v = 0, dt = 1 / fps, max = 0, hundred = 0, at = 0; bool died = false;
            for (float t = 0; t < 80; t += dt)
            {
                float kmh = v * 3.6f;
                if (g.Gear < 6 && kmh > b.Speeds[g.Gear - 1] * 0.95f) g.Shift(1, 1, kmh);
                g.Step(dt, kmh, 1, t < 0.3f ? 1 - t / 0.3f : 0, false, 0, true); died |= g.Stalled;
                v = Math.Max(0, v + (Math.Min(1.25f * 9.81f, b.Base * force * g.Power) + g.Push - 0.0005f * air * v * v) * dt);
                if (hundred == 0 && v * 3.6f >= 100) hundred = t; if (at == 0 && v * 3.6f >= b.Top - 2) at = t; max = Math.Max(max, v * 3.6f);
            }
            if (died || at == 0 || max > b.Top + 7) ride += $" [{b.Id} motore {force} aria {air} {fps}fps: {max:0} su {b.Top}, spenta {died}]";
            if (force == 1 && air == 1 && fps == 60) told = $"0-100 {hundred:0.0} s, {b.Top} km/h in {at:0} s";
        }
        for (int gear = 1; gear <= 5; gear++)
        {
            var g = new Gearbox(b); g.Reset(0); g.Shift(1, 1, 0); float v = 0, top = 0;
            for (float t = 0; t < 60; t += 1 / 60f)
            {
                if (g.Gear < gear && v * 3.6f > b.Speeds[g.Gear - 1] * 0.9f) g.Shift(1, 1, v * 3.6f);
                g.Step(1 / 60f, v * 3.6f, 1, t < 0.3f ? 1 - t / 0.3f : 0, false, 0, true);
                v = Math.Max(0, v + (Math.Min(1.25f * 9.81f, b.Base * g.Power) + g.Push - 0.0003f * v * v) / 60f); if (g.Gear == gear) top = Math.Max(top, v * 3.6f);
            }
            if (g.Gear != gear || top > b.Speeds[gear - 1] * 1.03f || top < b.Speeds[gear - 1] * 0.95f) ride += $" [{b.Id} marcia {gear}: {top:0} su {b.Speeds[gear - 1]}]";
        }
        // spazio di frenata da 100 km/h
        float Stop(float front, float rear) { var br = new BikeBrakes(b); float v = 100 / 3.6f, m = 0; for (int i = 0; i < 2000 && v > 1; i++) { br.Step(1 / 60f, v * 3.6f, 0, true, true, 0, front, rear); v -= br.Slow / 60f; m += v / 60f; } return m; }
        float only1 = Stop(0.85f, 0), only2 = Stop(0, 0.85f), both = Stop(0.85f, 0.85f);
        if (!(both < only1 && only1 * 2 < only2) || both < 30) ride += $" [{b.Id} frenata {only1:0} {only2:0} {both:0} m]";
        Console.WriteLine($"     {b.Id}: {told}; da 100 km/h si ferma in {both:0} m con due freni, {only1:0} davanti, {only2:0} dietro");
    }
    Ok(meta == "" || !Directory.Exists(models) || all[0].Model != "motomirage", "moto: mirage.txt e handling.meta dicono le stesse cose" + meta);
    Ok(ride == "", "moto: ogni marcia al suo limitatore, velocita' massima raggiunta e freni sensati" + ride);
    BikeBrakes At(float pitch, bool wheels, float lean, float front, float rear, float kmh = 100) { var br = new BikeBrakes(all[0]); br.Step(1 / 60f, kmh, 0, true, true, 0, 0, 0); br.Step(1 / 60f, kmh, pitch, wheels, true, lean, front, rear); return br; }
    Ok(At(0, true, 0, 0, 1).Lock && !At(0, true, 0, 0, 0.85f).Lock && !At(0, true, 0, 1, 0).Lock && At(0, true, 0, 1, 0).Dive > 6 && At(0, true, 0, 0.5f, 0).Dive < 3 && At(0, true, 0, 0, 1).Dive == 0, "freni: dietro a fondo blocca la ruota, davanti a fondo alza il posteriore");
    Ok(At(25, false, 0, 1, 0).Slow == 0 && At(25, false, 0, 0, 1).Settle > 4 && At(-15, false, 0, 0, 1).Slow == 0 && !At(-15, false, 0, 0, 1).Lock && At(-21, false, 0, 1, 0).Dive == 0, "freni: una ruota alzata non frena, dietro chiude l'impennata, la moto non si ribalta in avanti");
    Ok(At(0, true, 45, 1, 0).Slow < At(0, true, 0, 1, 0).Slow * 0.65f && At(0, true, 0, 1, 1, 1).Slow == 0, "freni: in piega davanti tiene meno, da fermi niente");
}
Ok(DialPlace.Clean("500|900|120") == "500|900|120" && DialPlace.Clean("-5|2000|900") == "0|1000|200" && DialPlace.Clean("1|2") == "" && DialPlace.Clean("a|2|3") == "" && DialPlace.Clean(null) == "" && DialPlace.ToJson("").Text == "null" && DialPlace.ToJson("1|2|60").Text == "[1,2,60]", "tachimetri: posto e grandezza nei limiti, testo storto = di fabbrica");
Ok(string.Join(" ", DialPlace.Piece("minimappa:1,2,100,0,0;quadrante:-50,2000,900,-45,2", "quadrante")) == "-50 1000 250 -45 2" && DialPlace.Piece("quadrante:1,2,3", "quadrante") == null && DialPlace.Piece("cruscotto:a,2,3,4,0", "cruscotto") == null && DialPlace.Piece(null, "quadrante") == null && DialPlace.Piece("minimappa:1,2,100,0,0", "quadrante") == null, "F7: posto dei pezzi di altre risorse, testo storto = niente");
Ok(FxZone.RbRing(-6695, 6658) && FxZone.RbRing(-6769, 7709) && !FxZone.RbRing(-1040, -2740) && !FxZone.RbRing(0, 7000), "effetti gara: solo sulla RB Ring");
Ok(FxZone.Crossing(0, -15, 0, 60, 0, 0, 0, 1, 18) && !FxZone.Crossing(0, -30, 0, 60, 0, 0, 0, 1, 18) && !FxZone.Crossing(0, -15, 0, -60, 0, 0, 0, 1, 18) && !FxZone.Crossing(25, -5, 0, 60, 0, 0, 0, 1, 18) && !FxZone.Crossing(0, 10, 0, 60, 0, 0, 0, 1, 18)
    && Math.Abs(FxZone.Heading(0, 1)) < 0.01f && Math.Abs(FxZone.Heading(-1, 0) - 90) < 0.01f, "effetti gara: si accendono poco prima del cancello e nel verso giusto");
Ok(NosLook.Parse("120|viola").ToString() == "120|viola" && NosLook.Parse("999|rosso").Size == 200 && NosLook.Parse("1|rosso").Size == 50 && NosLook.Parse("100|nero") == null && NosLook.Parse("x|rosso") == null && NosLook.Parse(null) == null && NosLook.Parse("100|bianco").B == 1f && NosLook.Styles.All(x => NosLook.Parse(NosLook.Default(x).ToString()) != null), "NOS: grandezza e colore nei limiti");
Ok(GunBook.All.Count > 80 && GunBook.All.Select(g => g.Name).Distinct().Count() == GunBook.All.Count && GunBook.All.All(g => GunBook.Types.Contains(g.Type) && g.Ammo > 0 && g.Label.Length > 0) && GunBook.Types.All(x => GunBook.All.Any(g => g.Type == x)), "gang war: " + GunBook.All.Count + " armi, tutte con tipo, colpi e nome");
Ok(new[] { "RETROPIXEL", "STARKILLER", "GRAVEYARD", "DARKMATTER", "DEATHPUNK", "OMEX", "MIAMICASH", "SPECTRAL" }.All(x => !GunBook.Kit.Contains(x)) && new[] { "WEAPON_AK47:", "WEAPON_GLOCK20:", "WEAPON_PISTOL50:", "WEAPON_SNIPERRIFLE:", "WEAPON_COMBATMG:" }.All(x => GunBook.Kit.Contains(x)) && GunBook.Kit.StartsWith("WEAPON_CARBINERIFLE:"), "gang war: nessuna arma protetta, ci sono quelle libere di nexo_armi");
Ok(KitRules.Parse("0,1,2,-1")[3] == -1 && KitRules.Parse("-1,0,0,0") == null && KitRules.Parse("0,0,4,0") == null && KitRules.Parse("0,0,0") == null && KitRules.Parse(null) == null && KitRules.Pack(KitRules.Parse("2,1,-1,0")) == "2,1,-1,0", "divise pvp: si leggono solo scelte valide");
Ok(KitRules.Texture(0, 2) == 2 && KitRules.Texture(1, 0) == 4 && KitRules.Texture(1, 3) == 7 && KitRules.Texture(1, -1) == -1, "divise pvp: quattro stili per squadra");
Ok(GangWarRules.Tint(0)[2] == 1f && GangWarRules.Tint(1)[1] == 1f && GangWarRules.Tint(2)[0] == 1f && GangWarRules.Tint(-1)[0] == 1f && GangWarRules.Tint(9)[1] == 1f, "gang war: effetto viola, verde o rosso secondo la gang di chi cade, bianco se non ne ha");
Ok(GangWarRules.CarOk("baller") && !GangWarRules.CarOk("rhino") && !GangWarRules.CarOk(null) && GangWarRules.EffectOk("nessuno") && GangWarRules.EffectOk("anima") && !GangWarRules.EffectOk("x") && GangWarRules.SpotOk(50, 0, 0, 0, 0, 0, 0) && !GangWarRules.SpotOk(200, 0, 0, 0, 0, 0, 0) && !GangWarRules.SpotOk(0, 0, 90, 0, 0, 0, 0) && !GangWarRules.SpotOk(float.NaN, 0, 0, 0, 0, 0, 0), "gang war: auto, punti strada ed effetti ammessi");
{
    for (int g = 0; g < GangBook.Count; g++)
    {
        var band = Enumerable.Range(0, GangBook.Guards).Select(i => GangBook.Post(g, i)).ToArray(); int gang = g;
        Ok(band.Count(x => x.Role == GangBook.Sniper) == 1 && band.Select(x => x.Weapon).Distinct().Count() == 10 && band.All(x => GangBook.Roles.Contains(x.Role) && x.Health > 200 && x.Sight >= 80), GangBook.Names[g] + ": dieci, un cecchino, dieci armi diverse");
        Ok(Enumerable.Range(GangBook.Guards, GangBook.Crew).All(i => GangBook.Has(gang, i) && GangBook.Post(gang, i).Health == 300) && !GangBook.Has(g, 13) && !GangBook.Has(3, 0), GangBook.Names[g] + ": tre uomini al seguito");
        Ok(new[] { "avverte", "sente", "attacca", "aggira", "ripiega", "perso", "caduto" }.All(x => GangBook.Lines(gang, x).Length > 1) && GangBook.Lines(g, "").Length == 0 && GangBook.Lines(g, "avverte")[0].Contains(GangBook.Names[g]), GangBook.Names[g] + ": ogni momento ha le sue frasi");
    }
    Ok(Enumerable.Range(0, 13).All(i => GangBook.Post(0, i).Model.Contains("balla") && GangBook.Post(1, i).Model.Contains("_fam") && GangBook.Post(2, i).Top >= 0), "bande: viola e verdi con i loro modelli, rossi con la maglia rossa");
    GangPoint O(float x, float y = 0) => new GangPoint(x, y, 0);
    var m = new GangMind(); m.See(7, O(40), 1000); bool quiet = m.Step(O(0), O(0), true, O(0), 70, false, 1300), fire = m.Step(O(0), O(0), true, O(0), 70, false, 2300);
    Ok(!quiet && fire && m.State == GangDo.Combat && m.Target == 7 && m.Say == "attacca", "ballas: prima avverte, poi spara");
    m.LoseMorale(90, O(0), O(0), 70, 3000); Ok(m.State == GangDo.Retreat && m.Goal.X < -20, "ballas: ferito ripiega dalla parte opposta"); m.Step(O(-25), O(0), true, O(0), 70, false, 12000); Ok(m.State == GangDo.Combat, "ballas: poi torna a combattere");
    m.Step(O(80), O(0), true, O(0), 70, false, 12500); Ok(m.State == GangDo.Back && m.Target == 0, "ballas: non insegue lontano dalla zona"); m.Step(O(2), O(0), false, O(0), 70, false, 13000); Ok(m.State == GangDo.Patrol, "ballas: rientra al suo posto");
    m.Hear(O(30), 21000); Ok(m.State == GangDo.Investigate && m.Say == "sente", "ballas: va a vedere chi spara"); m.Attack(7, O(40), O(0), true, 22000); Ok(m.State == GangDo.Flank && Math.Abs(m.Goal.Y) > 10, "ballas: chi aggira passa di lato"); m.Step(O(0), O(0), false, O(0), 70, false, 22500); Ok(m.State == GangDo.Patrol, "ballas: bersaglio sparito, si calma");
    m = new GangMind(); m.See(7, O(40), 1000); m.Step(O(0), O(0), true, O(0), 195, false, 1500); m.Step(O(150), O(0), true, O(0), 195, false, 20000); Ok(m.State == GangDo.Combat && m.Target == 7, "bande: inseguono anche fuori dal cerchio");
    m.Turn(-9, O(10), 21000); bool swapped = m.Target == -9; m.Turn(7, O(10), 22000); Ok(swapped && m.Target == -9, "bande: passano a chi e' piu' vicino, non di continuo");
    m.Step(O(200), O(0), true, O(0), 195, false, 23000); m.See(7, O(205), 24000); bool goes = m.State == GangDo.Back; m.See(7, O(120), 32000); Ok(goes && m.State == GangDo.Warn, "bande: rientrando, se ti rivedono ripartono");
    var o = GangOrder.Parse(string.Join(";", new GangOrder { Net = 65535, Gang = 2, Index = 9, Do = GangDo.Flank, Target = 3, Say = "aggira", SayId = 4, Down = true, Post = new GangPoint(105.5f, -1941, 20.8f), Goal = O(-3) }, "x|y", "1|99|a|0||0|0|0|0|0|0|0|0|0", "1|1|a|0||0|0|0|0|0|0|0|0|7"));
    Ok(o.Count == 1 && o[0].Net == 65535 && o[0].Index == 9 && o[0].Gang == 2 && o[0].Down && o[0].Do == GangDo.Flank && Math.Abs(o[0].Post.X - 105.5f) < 0.01f && GangOrder.Parse(null).Count == 0, "ballas: ordini letti, righe storte scartate");
}
{
    var b = new ZombieBook(); var rng = new Random(7); int Of(List<ZombieOrder> l, string k) => l.Count(x => x.Kind == k);
    Ok(ZombieBook.Rules.All(r => r.Base >= r.Min && r.Base <= r.Max) && ZombieBook.Parse(b.Pack()).Pack() == b.Pack() && ZombieBook.Parse("boss.vel:9999;x:1;radar:0;storto").Pack() == b.Pack().Replace("radar:1", "radar:0") && !b.Set("numero", "a") && ZombieBook.Parse(null).Pack() == b.Pack(), "zombie: regole nei limiti, testo storto = di fabbrica");
    var w1 = b.Fill(1, 1, k => true, rng); var w3 = b.Fill(3, 2, k => true, rng); var w4 = b.Fill(4, 1, k => true, rng);
    Ok(w1.Count == Waves.Count(1, 1) && Of(w1, ZombieBook.Common) == w1.Count && Of(w3, ZombieBook.Beast) == w3.Count && b.BeastWave(8) && !b.BeastWave(4), "zombie: prima ondata com'era, terza e ottava di soli Armadillo");
    Ok(w4.Count == Waves.Count(4, 1) && new[] { ZombieBook.Common, ZombieBook.Beast, ZombieBook.Strong, ZombieBook.Giant }.All(k => Of(w4, k) > 0) && Of(b.Fill(2, 1, k => true, rng), ZombieBook.Giant) == 0, "zombie: dalla quarta ci sono tutte le categorie, mescolate");
    Ok(Of(b.Fill(4, 1, k => k != ZombieBook.Strong, rng), ZombieBook.Strong) == 0 && Of(b.Fill(3, 1, k => k != ZombieBook.Beast, rng), ZombieBook.Beast) == 0, "zombie: risorsa spenta, categoria assente");
    Ok(b.Health(ZombieBook.Beast, 4) < b.Health(ZombieBook.Common, 4) && b.Health(ZombieBook.Common, 4) < b.Health(ZombieBook.Strong, 4) && b.Health(ZombieBook.Strong, 4) < b.Health(ZombieBook.Giant, 4) && b.Health(ZombieBook.Common, 1) == Waves.Health(1) && b.Health(ZombieBook.Boss, 2) == Waves.BossHealth(2), "zombie: ogni categoria piu' forte della precedente");
    foreach (string k in new[] { "comuni", "armadillo", "fafnir", "tauron" }) b.Set(k + ".quota", "0"); Ok(b.Fill(4, 1, k => true, rng).All(x => x.Kind == ZombieBook.Common), "zombie: tutte le quote a zero, restano i comuni");
    bool Lost(Func<int, (float X, float D, float Dz)> at, int seconds) { var w = new LostWatch(); for (int t = 0; t <= seconds; t++) { var p = at(t); if (w.Check(p.X, 0, 0, p.D, p.Dz, 20000, 1000 + t * 1000)) return true; } return false; }
    Ok(Lost(t => (0, 30, 0), 25) && !Lost(t => (0, 30, 0), 18) && !Lost(t => (0, 2, 0), 200) && !Lost(t => (0, -1, 0), 200), "zombie: fermo a 30 metri si recupera, chi sta mordendo no");
    Ok(!Lost(t => (t, Math.Max(2, 80 - t), 0), 200) && Lost(t => (t * 3, 70, 0), 70) && Lost(t => (t * 9, 60, 55), 6), "zombie: chi si avvicina piano si lascia, chi gira a vuoto o cade sotto la mappa no");
}
// --- iPower: gara a RB Ring e cambio senza frizione
{
    string here = Path.GetDirectoryName(Path.GetFullPath(args[0]));
    List<string[]> Rows(string file) => File.ReadAllLines(Path.Combine(here, "../../" + file)).Select(l => l.Trim()).Where(l => l.Length > 0 && l[0] != '#').Select(l => l.Split('|')).ToList();
    var ring = DuelRing.FromLines(Rows("ench_ipower/data/rbring.txt"));
    double Turn(double a, double b) => Math.Abs((a - b + 540) % 360 - 180);
    Ok(ring != null && ring.Checkpoints.Length == 30 && ring.Laps == 2 && ring.Line.Length > 400 && ring.Checkpoints.All(c => { var p = ring.At(ring.Nearest(c.X, c.Y, -1)); return DuelMath.Distance(c.X, c.Y, p.X, p.Y) < 7 && Turn(c.Heading, p.Heading) < 20; }), "rb ring: 30 checkpoint sulla linea, girati nel verso della gara");
    foreach (var r in Rows("ench_moto/data/rbring.txt").Where(r => r[0] == "spawn" || r[0] == "checkpoint"))
    {
        var v = r[1].Split(',').Select(x => double.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        if (Turn(v[3], ring.At(ring.Nearest(v[0], v[1], -1)).Heading) > 20) Ok(false, "moto a RB Ring: direzione sbagliata " + r[1]);
    }
    var grid = Enumerable.Range(0, 8).Select(ring.Grid).ToList(); var end = ring.Checkpoints[29];
    double near = double.MaxValue; for (int i = 0; i < 8; i++) for (int j = 0; j < i; j++) near = Math.Min(near, DuelMath.Distance(grid[i].X, grid[i].Y, grid[j].X, grid[j].Y));
    Ok(near > 5 && grid.All(g => { double h = end.Heading * Math.PI / 180; return (g.X - end.X) * -Math.Sin(h) + (g.Y - end.Y) * Math.Cos(h) < -8 && Turn(g.Heading, end.Heading) < 10; }), $"rb ring: otto posti in griglia dietro il traguardo, {near:0.0} m tra due auto");
    Ok(DuelRing.FromLines(new List<string[]>()) == null && DuelRing.FromLines(Rows("ench_ipower/data/percorsi.txt")) == null, "rb ring: file mancante o sbagliato, la gara non si propone");

    // Tutte le auto seguono gli ordini dei bot: il giocatore va come loro ma parte ultimo. slow = quanto va il giocatore, wall = bot 1 fermo contro un muro.
    (DuelMatch M, double Seconds, int Resets, bool Rivals) Play(int level, double pace, bool wall = false, bool jump = false)
    {
        var m = new DuelMatch(1, "ring", new List<(int, string)> { (7, "Marco"), (-10, "Bot Volt"), (-11, "Bot Nitro"), (-12, "Bot Ferro") }, new DuelCourse(), 1000, level, ring);
        long now = 1000; int resets = 0; bool rivals = false; double began = 0; var speed = new Dictionary<int, double>();
        foreach (var s in m.Seats) { s.InCar = true; s.X = s.Start.X; s.Y = s.Start.Y; s.Z = s.Start.Z; }
        while (m.Phase != DuelPhase.End && now < 1200000)
        {
            now += 50; m.Tick(now); m.CarsNeeded = false;
            if (m.Phase != DuelPhase.Running) continue;
            if (began == 0) began = now;
            var view = m.ViewFor(m.Seats[0], now); rivals |= view.Race.Place > 1 && view.Enemy.StartsWith("Bot") && view.Total == 4;
            foreach (var s in m.Seats)
            {
                double[] to; double want;
                var b = view.Bots.FirstOrDefault(x => x.Src == s.Src);
                if (s.IsBot) { to = b.To; want = b.Speed; if (b.Task == "reset") { resets++; s.X = to[0]; s.Y = to[1]; s.Z = to[2]; speed[s.Src] = 0; wall = false; continue; } }
                else if (jump) { var cp = view.Target; if (cp == null) continue; s.X = cp[0]; s.Y = cp[1]; s.Z = cp[2]; continue; }
                else { int at = ring.Nearest(s.X, s.Y, s.LineAt); var p = ring.At(at + 4); to = new[] { p.X, p.Y, p.Z }; want = ring.SpeedAt(at + 1, level) * pace; }
                if (to == null || wall && s.Src == -10 && now - began > 30000) { s.Vx = s.Vy = 0; continue; }
                speed.TryGetValue(s.Src, out double v); v = Math.Min(want, v + 7 * 0.05); speed[s.Src] = v;
                double dx = to[0] - s.X, dy = to[1] - s.Y, d = Math.Max(0.1, Math.Sqrt(dx * dx + dy * dy));
                s.Vx = dx / d * v; s.Vy = dy / d * v; s.X += s.Vx * 0.05; s.Y += s.Vy * 0.05; s.Z += (to[2] - s.Z) * 0.05;
            }
        }
        return (m, (now - began) / 1000.0, resets, rivals);
    }
    var win = Play(1, 1.1); var me = win.M.Seats[0];
    Ok(me.Arrived == 1 && me.Lap == 2 && me.Result.StartsWith("Hai vinto!") && win.Rivals && win.Resets == 0 && me.BestLapMs > 60000 && me.BestLapMs < me.TotalMs, $"rb ring: chi parte ultimo e va piu' forte vince ({Race.Time(me.TotalMs)}, giro migliore {Race.Time(me.BestLapMs)})");
    var lose = Play(3, 0.75); Ok(lose.M.Seats[0].Arrived != 1 && lose.M.Seats[0].Result.StartsWith("Ha vinto Bot") && lose.M.Seats[1].TotalMs < me.TotalMs, $"rb ring: contro i bot difficili si perde ({Race.Time(lose.M.Seats.Min(s => s.TotalMs == 0 ? long.MaxValue : s.TotalMs))} il primo): {lose.M.Seats[0].Result}");
    var stuck = Play(2, 0.9, wall: true); Ok(stuck.Resets == 1 && stuck.M.Seats[1].Lap == 2, "rb ring: un bot fermo contro un muro torna in pista e continua");
    var cheat = Play(1, 1, jump: true); Ok(cheat.M.Seats[0].TotalMs == 0 || cheat.M.Seats[0].TotalMs > 60000, "rb ring: saltare da un checkpoint all'altro non fa vincere in un attimo");
    var alone = new DuelMatch(2, "ring", new List<(int, string)> { (7, "A"), (8, "B"), (9, "C") }, new DuelCourse(), 1000, 1, ring); foreach (var s in alone.Seats) s.InCar = true; alone.Tick(1050); alone.Tick(8000);
    alone.Seats[0].InCar = false; alone.Tick(8100); alone.Tick(13000); bool goes = alone.Phase == DuelPhase.Running && !alone.Seats[0].Alive; alone.Remove(8, 13100); bool still = alone.Phase == DuelPhase.Running; alone.Remove(9, 13200); Ok(goes && still && alone.Phase == DuelPhase.End, "rb ring: chi esce dall'auto e' fuori, chi resta solo ha finito");
    var json = DuelJson.Serialize(new DuelView(new DuelQueueView("ring", 0, 0, 0, 1, 0, 9000), win.M.ViewFor(me, 5000), null, 0)); Ok(json.Contains("\"race\":{\"place\":") && json.Contains("\"ringInMs\":9000") && DuelJson.Parse(json)?.Match?.Race?.Back?.Length == 4, "rb ring: lo stato arriva intero al client");

    // Cambio a mano senza frizione: nessun colpo di pedale, il motore non si spegne mai.
    var set = GearSetup.Car(File.ReadAllText(Path.Combine(here, "../../ench_ipower/data/cambio.txt"))); string wrongs = ""; int tries = 0;
    foreach (var ratios in new[] { new[] { 3.33f, 1.95f, 1.36f, 1.05f, 0.9f, 0.76f }, new[] { 3.33f, 1.9f, 1.3f, 0.9f } }) foreach (float force in new[] { 0.2f, 0.35f, 0.5f }) foreach (float fps in new[] { 30f, 60f, 144f })
    {
        set.Fit(150, ratios, force); set.NeedClutch = false; float dt = 1 / fps, v = 0, w = 0, zero = 0; bool dead = false, drags = false; tries++;
        var g = new Gearbox(set); var auto = new AutoClutch(); g.Reset(0); g.Shift(1, 1, 0);
        void Go(float gas, float brake)
        {
            float kmh = Math.Max(v, w) * 3.6f; g.Step(dt, kmh, gas, auto.Step(dt, g.Engine, g.Gear == 0 ? 0 : kmh / set.Speeds[Math.Max(1, g.Gear) - 1], false), brake > 0, 0, true); dead |= g.Stalled;
            for (int k = 0; k < 10; k++) { float drive = gas * set.Base * g.Power, tyre = GearSetup.Clamp((w - v) * 40, -11, 11); w = Math.Max(0, w + (drive - tyre) / 0.12f * dt / 10); v = Math.Max(0, v + (tyre - 0.0006f * v * v - brake) * dt / 10); if (brake > 0) w = Math.Min(w, v); }
            v = Math.Max(0, v + g.Push * dt);
        }
        for (float t = 0; t < 2; t += dt) Go(0, 0); drags = v > 0.5f;                                   // al via, senza gas, resta ferma
        for (float t = 0; t < 40; t += dt) { if (g.Gear < ratios.Length && v * 3.6f > set.Speeds[g.Gear - 1] * 0.85f) g.Shift(1, 0, v * 3.6f); Go(1, 0); if (zero == 0 && v * 3.6f > 80) zero = t; }
        bool last = g.Gear == ratios.Length; for (float t = 0; t < 12; t += dt) { if (g.Gear > 1) g.Shift(-1, 0, v * 3.6f); Go(0, 9); } // frenata fino a fermarsi, scalando
        bool first = g.Gear == 1 && v < 0.1f; for (float t = 0; t < 4; t += dt) Go(1, 0); bool again = v * 3.6f > 20;
        for (float t = 0; t < 6; t += dt) Go(0, 11); if (g.Gear == 1) g.Shift(1, 0, 0); g.Shift(1, 0, 0); for (float t = 0; t < 6; t += dt) Go(0.5f, 0); // riparte in terza con mezzo gas
        if (dead || drags || !last || !first || !again || v < 1 || zero == 0 || zero > 16) wrongs += $" [{ratios.Length}m f{force} {fps}fps: spento {dead}, ferma {!drags}, ultima {last}, prima {first}, riparte {again}, in terza {v * 3.6f:0} km/h, 0-80 {zero:0.0} s]";
    }
    Ok(wrongs == "", $"senza frizione: {tries} auto partono, cambiano, frenano fino a fermarsi e ripartono senza spegnersi{wrongs}");

    // Le moto senza frizione: ferme sulla griglia a gas aperto non partono, al via si', poi cambiano, si fermano e ripartono.
    string bikeBad = ""; int rides = 0;
    foreach (var b in GearSetup.All(File.ReadAllText(Path.Combine(here, "../../ench_mirage/data/mirage.txt")))) foreach (float fps in new[] { 30f, 60f, 144f })
    {
        b.NoClutch = true; rides++; float dt = 1 / fps, v = 0, to100 = 0; bool dead = false; var g = new Gearbox(b); var auto = new AutoClutch(); g.Reset(0); bool open = g.Shift(1, 0, 0);
        void Go(float gas, float brake, bool hold)
        {
            float kmh = v * 3.6f; g.Step(dt, kmh, gas, auto.Step(dt, g.Engine, g.Gear == 0 ? 0 : kmh / b.Speeds[g.Gear - 1], hold), brake > 0, 0, true); dead |= g.Stalled;
            if (!hold) v = Math.Max(0, v + (Math.Min(12f, gas * b.Base * g.Power) + g.Push - 0.0005f * v * v - brake) * dt);
        }
        for (float t = 0; t < 4; t += dt) Go(1, 0, true); bool parked = g.Power == 0 && v == 0;
        for (float t = 0; t < 30; t += dt) { if (g.Gear < 6 && v * 3.6f > b.Speeds[g.Gear - 1] * 0.92f) g.Shift(1, 0, v * 3.6f); Go(1, 0, false); if (to100 == 0 && v * 3.6f > 100) to100 = t; }
        bool sixth = g.Gear == 6; for (float t = 0; t < 14; t += dt) { if (g.Gear > 1) g.Shift(-1, 0, v * 3.6f); Go(0, 9, false); }
        bool ends = v < 0.1f && g.Gear == 1; for (float t = 0; t < 3; t += dt) Go(0.4f, 0, false);
        if (!open || !parked || dead || !sixth || !ends || v * 3.6f < 15 || to100 == 0 || to100 > 6) bikeBad += $" [{b.Id} {fps}fps: ferma in griglia {parked}, spenta {dead}, sesta {sixth}, si ferma {ends}, riparte {v * 3.6f:0} km/h, 0-100 {to100:0.0} s]";
        b.NoClutch = false; var needs = new Gearbox(b); needs.Reset(0); if (needs.Shift(1, 0, 0)) bikeBad += $" [{b.Id}: con la frizione si cambia senza tirarla]";
    }
    Ok(bikeBad == "", $"senza frizione: {rides} prove con le cinque moto{bikeBad}");

    // BMW M2: handling scritto bene e numeri da auto sportiva. Resistenza dell'aria stimata, quella vera la fa il gioco.
    string m2 = Path.Combine(here, "../../..", Directory.Exists(Path.Combine(here, "../../../[terzi]")) ? "[terzi]" : "[premium]", "nexo_auto_m2/data/handling.meta");
    m2 = File.ReadAllText(File.Exists(m2) ? m2 : Path.Combine(here, "../../../../../test/logic/auto.meta")); // senza l'auto: numeri di prova
    float M2(string key) => float.Parse(System.Text.RegularExpressions.Regex.Match(m2, "<" + key + " value=\"([^\"]+)").Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
    set.NeedClutch = true; set.NoClutch = true; bool fit = set.Fit(M2("fInitialDriveMaxFlatVel"), new[] { 3.33f, 1.95f, 1.36f, 1.05f, 0.9f, 0.76f }, M2("fInitialDriveForce"));
    {
        var g = new Gearbox(set); var auto = new AutoClutch(); g.Reset(0); g.Shift(1, 0, 0); float v = 0, w = 0, t100 = 0, top = 0, grip = M2("fTractionCurveMin") * 9.81f * 0.52f, dt = 1 / 60f; string at = "";
        for (float t = 0; t < 60; t += dt)
        {
            if (g.Gear < 6 && v * 3.6f > set.Speeds[g.Gear - 1] * 0.94f) { g.Shift(1, 0, v * 3.6f); at += $" {g.Gear}a a {t:0.0} s"; }
            float kmh = Math.Max(v, w) * 3.6f; g.Step(dt, kmh, 1, auto.Step(dt, g.Engine, kmh / set.Speeds[g.Gear - 1], false), false, 0, true);
            for (int i = 0; i < 10; i++) { float tyre = GearSetup.Clamp((w - v) * 40, -grip, grip); w = Math.Max(0, w + (set.Base * g.Power - tyre) / 0.12f * dt / 10); v = Math.Max(0, v + (tyre - M2("fInitialDragCoeff") * 1e-4f * v * v) * dt / 10); }
            if (t100 == 0 && v * 3.6f > 100) t100 = t; top = Math.Max(top, v * 3.6f);
        }
        Ok(fit && M2("nInitialDriveGears") == 6 && M2("fDriveBiasFront") == 0 && t100 > 2.5f && t100 < 6.5f && top > 220 && top < 320, $"bmw m2: 0-100 in {t100:0.0} s, massima {top:0} km/h, marce fino a {string.Join(" ", set.Speeds.Select(x => x.ToString("0")))} km/h, cambi{at}");
    }
}
// Opzioni di GTA nel nostro menu: righe lette dal suo menu.
{
    var list = GtaRows.Parse(4, "1|2|1|57|1051|4|Bassa|Alta|Qualità | ombre"); var bar = GtaRows.Parse(5, "2|7|2|12|1051|1|10|undefined|~b~Volume~s~ effetti");
    var press = GtaRows.Parse(6, "0|0|1|0|1051|0|undefined|undefined|Ripristina"); var off = GtaRows.Parse(7, "1|9|0|1005|1051|1|No|No|Voce"); var link = GtaRows.Parse(1, "0|0|1|0|1138|0|undefined|undefined|Grafica");
    Ok(list.Kind == "list" && list.Max == 3 && list.Value == 2 && list.Text == "Alta" && list.Label == "Qualità | ombre" && list.Pref == 57 && list.Enabled && !list.Changed
        && bar.Kind == "bar" && bar.Max == 10 && bar.Value == 7 && bar.Changed && bar.Label == "Volume effetti" && press.Kind == "press" && !off.Enabled && off.Max == 0 && off.Value == 0 && link.Menu == 1138, "opzioni di gta: scelte, cursori, voci da premere e righe spente");
    Ok(GtaRows.Parse(0, null) == null && GtaRows.Parse(0, "0|0|1|0|1|0|||<b>Uno</b> ~HUD_COLOUR_RED~due~s~ 3 < 4 ~").Label == "Uno due 3 < 4 ~" && GtaRows.Parse(0, "") == null && GtaRows.Parse(0, string.Join("|", Enumerable.Repeat("undefined", 9))) == null && GtaRows.Parse(0, "7|0|0|0|0|0||| ") == null && GtaRows.Parse(0, "1|2|1") == null
        && GtaRows.Info("44|1138|1", out int rowsN, out int rowsP) && rowsN == 44 && rowsP == 1138 && !GtaRows.Info("undefined|undefined|1", out _, out _) && !GtaRows.Info("0|1138|1", out _, out _) && !GtaRows.Info(null, out _, out _), "opzioni di gta: righe vuote, tagliate o assenti scartate");
}
// Borsa divisa in tasche, zaino ed equipaggiamento: a caso non si perde ne' si duplica niente.
{
    var dice = new Random(5); bool safe = true, gear = true; int brim = 0; var some = Items.All.Where(d => d.Max > 1 || d.Keep || d.Name == "radio").ToArray();
    Func<ItemStack[], string> sum = l => string.Join(",", l.Where(x => x != null).GroupBy(x => x.Def.Name).OrderBy(g => g.Key).Select(g => g.Key + g.Sum(x => x.Count)));
    for (int i = 0; i < 3000; i++)
    {
        var bag = new ItemStack[Items.Slots]; int fill = dice.Next(0, 41);
        for (int k = 0; k < fill; k++) { var d = some[dice.Next(some.Length)]; bag[dice.Next(40)] = new ItemStack { Def = d, Count = dice.Next(1, d.Max + 1) }; }
        string before = sum(bag); BagLayout.Tidy(bag); BagLayout.Sort(bag, BagLayout.Pockets, BagLayout.GearFrom); safe &= sum(bag) == before;
        if (bag.Take(36).Any(x => x == null)) for (int k = 36; k < 40; k++) gear &= BagLayout.Allows(k, bag[k]?.Def);
        int had = bag.Where(x => x != null).Sum(x => x.Count); var held = new ItemStack { Def = some[dice.Next(some.Length)], Count = 1 }; int left = BagLayout.PutBack(bag, held); if (left > 0) brim++; safe &= bag.Where(x => x != null).Sum(x => x.Count) == had + 1 - left;
        var other = new ItemStack[Items.Slots]; var a = bag; var o = other; int all = had + 1 - left; string t = string.Join(",", bag.Select((x, k) => (x, k)).Where(p => p.x != null && dice.Next(3) == 0).Take(6).Select(p => p.k + ":" + dice.Next(1, p.x.Count + 1) + ":" + p.x.Def.Name));
        BagLayout.Transfer(ref a, ref o, BagLayout.Parse(t)); safe &= a.Concat(o).Where(x => x != null).Sum(x => x.Count) == all;
    }
    Ok(safe && gear, "borsa: 3000 riordini, ritorni dalla mano e passaggi a caso, niente perso (" + brim + " volte piena)");
    var tight = new ItemStack[Items.Slots]; for (int i = 0; i < 36; i++) tight[i] = new ItemStack { Def = Items.Get("canapa"), Count = 40 };
    Ok(!Items.Fits(tight, Items.Get("bustina"), 1) && Items.Add(tight, Items.Get("radio"), 1) == (Items.Weight(tight) <= Items.BaseGrams) && BagLayout.Parse("1:2:a,1:1:a") == null && BagLayout.Parse("40:1:a") == null && BagLayout.Parse("") == null && BagLayout.Parse(null) == null, "borsa: l'equipaggiamento non fa da posto in piu'");
}
{ // regole della borsa: scoperta graduale, limite delle Tasche, posizioni in mano
    var wrongRows = new List<string>(); var rules = BagRules.Parse("# nota\nrpfull | no | 0\nextraction | si | 1,5\r\nx | forse | 1\ny | si\nz | si | -2", wrongRows);
    Ok(rules.Count == 2 && !rules["rpfull"].Discover && rules["rpfull"].PocketGrams == 0 && rules["extraction"].Discover && rules["extraction"].PocketGrams == 1500 && wrongRows.Count == 3, "borsa.txt: regole lette, righe storte segnalate");
    Func<string, int, ItemStack> it = (name, count) => new ItemStack { Def = Items.Get(name), Count = count };
    var mine = new ItemStack[Items.Slots]; var crate = new Stash { Id = "x" }.Shape("x", 10, 50000); crate.Bag[2] = it("water", 2); crate.Bag[4] = it("gold_bar", 1); mine[7] = it("water", 1); mine[8] = it("bread", 1); var seen = new HashSet<string>();
    Ok(BagRules.Hidden(crate.Bag, seen, 2) && !BagRules.Hidden(crate.Bag, null, 2) && !BagRules.Hidden(crate.Bag, seen, 0) && !BagRules.Hidden(crate.Bag, seen, 99) && BagRules.MsOf(crate.Bag[4]) > BagRules.MsOf(crate.Bag[2]), "scoperta: nascosto finche' non lo si guarda, il lingotto chiede di piu'");
    bool blocked = BagRules.Put(ref mine, crate, seen, 0, true, 2, false, -1, 0) != null && BagRules.Put(ref mine, crate, seen, 0, false, 8, true, 4, 0) != null && BagRules.Sort(crate, seen) != null && crate.Bag[2].Count == 2 && mine[8] != null;
    BagRules.Look(crate.Bag, seen, 2);
    Ok(blocked && BagRules.Put(ref mine, crate, seen, 0, true, 2, false, -1, 0) == null && crate.Bag[2] == null && mine.Where(x => x?.Def.Name == "water").Sum(x => x.Count) == 3, "scoperta: non si prende ne' si ordina alla cieca, dopo averlo guardato si'");
    BagRules.Put(ref mine, crate, seen, 0, false, 8, true, 2, 0); bool own = !BagRules.Hidden(crate.Bag, seen, 2); crate.Bag[2] = it("medkit", 1);
    Ok(own && BagRules.Hidden(crate.Bag, seen, 2), "scoperta: quello che metto lo conosco, quello che mette un altro no");
    BagRules.Look(crate.Bag, seen, 2); BagRules.Look(crate.Bag, seen, 4); Ok(BagRules.Sort(crate, seen) == null && crate.Bag[0] != null && crate.Bag[1] != null && !BagRules.Hidden(crate.Bag, seen, 0) && !BagRules.Hidden(crate.Bag, seen, 1), "scoperta: ordinare non rinasconde");

    var light = new ItemStack[Items.Slots]; light[10] = it("water", 3); light[11] = it("water", 2);
    bool heavy = BagRules.Put(ref light, null, null, 1500, false, 10, false, 0, 0) == null && BagRules.Put(ref light, null, null, 1500, false, 11, false, 1, 0) != null;
    Ok(heavy && light[0].Count == 3 && light[11].Count == 2 && BagRules.Put(ref light, null, null, 1500, false, 0, false, 20, 0) == null, "tasche: oltre il limite no, alleggerire si'");
    var random = new Random(9); bool whole = true, within = true; var kinds = Items.All.Where(d => d.Grams > 0 && !d.Keep).ToArray(); int moved = 0;
    for (int i = 0; i < 4000; i++)
    {
        var pack = new ItemStack[Items.Slots]; int lots = random.Next(1, 20);
        for (int k = 0; k < lots; k++) { var d = kinds[random.Next(kinds.Length)]; pack[random.Next(36)] = it(d.Name, random.Next(1, d.Max + 1)); }
        int units = pack.Where(x => x != null).Sum(x => x.Count); BagLayout.Relieve(pack, 1500); whole &= pack.Where(x => x != null).Sum(x => x.Count) == units; within &= BagLayout.PocketWeight(pack) <= 1500;
        var chest = new Stash { Id = "y" }.Shape("y", 8, 400000); chest.Bag[1] = it("water", 5); chest.Bag[3] = it("knife", 1); units += 6;
        for (int k = 0; k < 6; k++) { int was = BagLayout.PocketWeight(pack); bool fromChest = random.Next(2) == 0, toChest = random.Next(2) == 0; if (BagRules.Put(ref pack, chest, null, 1500, fromChest, random.Next(fromChest ? 8 : 36), toChest, random.Next(-1, toChest ? 8 : 36), random.Next(0, 4)) == null) moved++; int now = BagLayout.PocketWeight(pack); within &= now <= 1500 || now <= was; }
        whole &= pack.Concat(chest.Bag).Where(x => x != null).Sum(x => x.Count) == units;
    }
    Ok(whole && within && moved > 1000, "tasche: 24000 mosse a caso, mai oltre il limite e niente perso (" + moved + " riuscite)");

    var poses = HandPose.ParseAll("u:water=0.1;0;-0.5;0;0;-360;R;prop_x-1|rotto|h:radio=0;0;0;0;0;0;R;|u:bread=0.6;0;0;0;0;0;L;|u:soda=NaN;0;0;0;0;0;L;|h:rope=0;0;0;0;0;0;R;a b");
    Ok(poses.Count == 2 && poses["u:water"].Right && poses["u:water"].Model == "prop_x-1" && HandPose.PackAll(HandPose.ParseAll(HandPose.PackAll(poses))) == HandPose.PackAll(poses) && HandPose.Default("u:radio") == null && HandPose.Default("x:water") == null && HandPose.Default("") == null && HandPose.Default("h:radio").Right, "mano: posizioni lette e riscritte uguali, fuori misura scartate");
    var bare = Items.All.Where(d => !ItemProps.Names.Contains(d.Name)).Select(d => d.Name).ToArray(); Ok(bare.Length == 0, "a terra e in mano: ogni oggetto ha il suo prop " + string.Join(",", bare));
    string lua = File.ReadAllText("../../server-data/resources/nexo_consumi/client.lua"); var rx = new System.Text.RegularExpressions.Regex(@"^    (\w+) = copia\((\w+), '([\w]+)'\)", System.Text.RegularExpressions.RegexOptions.Multiline); var rows = rx.Matches(lua).Cast<System.Text.RegularExpressions.Match>().ToArray();
    var luaBase = new System.Text.RegularExpressions.Regex(@"local (EAT|BOTTLE|CAN) = \{ dict = '([^']+)', clip = '([^']+)'[^\n]*\n\s+pos = \{ ([^}]+) \}").Matches(lua).Cast<System.Text.RegularExpressions.Match>().ToDictionary(x => x.Groups[1].Value, x => x);
    var off = rows.Where(r => { var b0 = luaBase[r.Groups[2].Value]; if (!HandPose.Uses.TryGetValue(r.Groups[1].Value, out var u)) return true; string pos = string.Join(";", b0.Groups[4].Value.Split(',').Select(x => double.Parse(x, System.Globalization.CultureInfo.InvariantCulture).ToString("0.###", System.Globalization.CultureInfo.InvariantCulture))) + ";L;"; return u.Dict != b0.Groups[2].Value || u.Clip != b0.Groups[3].Value || HandPose.Default("u:" + r.Groups[1].Value).Pack() != pos || ItemProps.Of(r.Groups[1].Value) != r.Groups[3].Value; }).Select(r => r.Groups[1].Value).ToArray();
    Ok(rows.Length == HandPose.Uses.Count && rows.Length == 19 && off.Length == 0, "mano: stessi valori di nexo_consumi " + string.Join(",", off));
}
Console.WriteLine((n - bad) + "/" + n + " prove su .NET " + Environment.Version);
return bad;
