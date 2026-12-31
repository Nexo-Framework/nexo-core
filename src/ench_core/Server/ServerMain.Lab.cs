using System;
using System.Collections.Generic;
using System.Linq;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>
    /// Regole dell'inventario per modalita' (data/borsa.txt), posizioni degli oggetti in mano scelte dallo staff e laboratorio della lobby.
    /// Il laboratorio lavora su una borsa e una cassa finte: gli oggetti veri del personaggio non entrano mai in gioco.
    /// </summary>
    public sealed partial class ServerMain
    {
        private const string PosesKey = "handposes";
        private const int LabPocketGrams = 1500, SeenBoxes = 40;

        internal sealed class Lab { public ItemStack[] Bag; public Stash Box; public HashSet<string> Known = new HashSet<string>(); public bool Discover = true, Pockets = true; }

        private Dictionary<string, BagRules> _bagRules = new Dictionary<string, BagRules>();
        private Dictionary<string, HandPose> _poses = new Dictionary<string, HandPose>();
        private readonly Random _labDice = new Random();

        private BagRules RulesOf(Session s) => _bagRules.TryGetValue(s.Mode, out var r) ? r : BagRules.None;

        /// <summary>Che cosa ha gia' guardato in quel contenitore; null = qui si vede tutto. Il proprio deposito lo si conosce sempre.</summary>
        private HashSet<string> KnownIn(Session s, Stash box)
        {
            if (box == null || !RulesOf(s).Discover || box.Id == "cid:" + s.Cid) return null;
            if (s.Known.TryGetValue(box.Id, out var known)) return known;
            if (s.Known.Count >= SeenBoxes) s.Known.Clear();
            return s.Known[box.Id] = new HashSet<string>();
        }

        private void AddLab()
        {
            var errors = new List<string>();
            _bagRules = BagRules.Parse(LoadResourceFile(GetCurrentResourceName(), "data/borsa.txt"), errors);
            foreach (string e in errors) Log(L.T("borsa.txt, riga non valida: {0}", e));
            _poses = HandPose.ParseAll(GetResourceKvpString(PosesKey));
            PublishPoses();

            // n = posto del contenitore da guardare
            _rpc["inv:exam"] = (s, text, n) =>
            {
                NeedOurBag();
                if (s.Open == null || !StillThere(s)) { CloseStash(s); throw new UserError(L.T("Sei troppo lontano")); }
                LookAt(s, s.Open, KnownIn(s, s.Open), n);
                return Bag(s);
            };

            _rpc["lab:get"] = (s, text, n) => { if (LabOf(s, true).Box == null) FillLab(s.Lab); s.LastLook = GetGameTimer(); return LabJson(s); };
            _rpc["lab:new"] = (s, text, n) => { FillLab(LabOf(s, true)); s.LastLook = GetGameTimer(); return LabJson(s); };
            _rpc["lab:set"] = (s, text, n) =>
            {
                var lab = LabOf(s);
                if (text == "scoperta") { lab.Discover = n == 1; lab.Known.Clear(); s.LastLook = GetGameTimer(); }
                else if (text == "tasche") { lab.Pockets = n == 1; if (lab.Pockets) BagLayout.Relieve(lab.Bag, LabPocketGrams); }
                else throw new UserError(L.T("Richiesta non valida"));
                return LabJson(s);
            };
            _rpc["lab:put"] = (s, text, n) =>
            {
                var lab = LabOf(s);
                if (!Mossa(text, out bool fromBox, out int from, out bool toBox, out int to, out int count, out string name)) throw new UserError(L.T("Spostamento non valido"));
                var a = fromBox ? lab.Box.Bag : lab.Bag;
                if (from < 0 || from >= a.Length || a[from] == null || a[from].Def.Name != name) throw new UserError(L.T("L'oggetto non è più lì"));
                string error = BagRules.Put(ref lab.Bag, lab.Box, lab.Discover ? lab.Known : null, lab.Pockets ? LabPocketGrams : 0, fromBox, from, toBox, to, count);
                if (error != null) throw new UserError(error);
                return LabJson(s);
            };
            _rpc["lab:sort"] = (s, text, n) =>
            {
                var lab = LabOf(s);
                if (n == 0) BagLayout.Sort(lab.Bag, BagLayout.Pockets, BagLayout.GearFrom);
                else { string error = BagRules.Sort(lab.Box, lab.Discover ? lab.Known : null); if (error != null) throw new UserError(error); }
                return LabJson(s);
            };
            _rpc["lab:exam"] = (s, text, n) => { var lab = LabOf(s); LookAt(s, lab.Box, lab.Discover ? lab.Known : null, n); return LabJson(s); };

            _rpc["admin:handList"] = (s, text, n) => { NeedPerm(s, AdminPerms.Server); return PosesJson(); };
            // testo = codice|posa
            _rpc["admin:handSave"] = (s, text, n) =>
            {
                NeedPerm(s, AdminPerms.Server);
                var p = (text ?? "").Split(new[] { '|' }, 2);
                var pose = p.Length == 2 ? HandPose.Parse(p[1]) : null;
                if (pose == null || !PoseCodes().Contains(p[0])) throw new UserError(L.T("Valori non validi"));
                if (pose.Model == ItemProps.Of(HandPose.ItemOf(p[0]))) pose.Model = "";
                if (pose.Pack() == HandPose.Default(p[0]).Pack()) _poses.Remove(p[0]); else _poses[p[0]] = pose;
                SetResourceKvp(PosesKey, HandPose.PackAll(_poses));
                PublishPoses();
                Audit.Log(s.Id, "admin:mano", p[0] + " " + pose.Pack());
                return PosesJson();
            };
        }

        private void PublishPoses() => GlobalState.Set(Ev.GlobalPoses, HandPose.PackAll(_poses), true);

        private static string[] PoseCodes() => HandPose.Uses.Keys.Select(i => "u:" + i).Concat(ItemProps.Names.Where(i => !(Items.Get(i)?.Keep ?? false)).Select(i => "h:" + i)).Where(c => Items.Get(HandPose.ItemOf(c)) != null).ToArray();

        private string PosesJson() => Json.Obj("items", Json.Arr(PoseCodes().Select(c => Json.Obj("id", c, "name", HandPose.ItemOf(c), "label", Items.Get(HandPose.ItemOf(c)).Label,
            "values", HandPose.Of(_poses, c).Pack(), "defaults", HandPose.Default(c).Pack(), "model", ItemProps.Of(HandPose.ItemOf(c)), "changed", _poses.ContainsKey(c)))));

        /// <summary>Un oggetto alla volta e non piu' in fretta di quanto ci vuole: il tempo lo tiene il server.</summary>
        private void LookAt(Session s, Stash box, HashSet<string> known, long slot)
        {
            if (slot < 0 || slot >= box.Bag.Length || !BagRules.Hidden(box.Bag, known, (int)slot)) return;
            long now = GetGameTimer();
            if (now - s.LastLook < BagRules.MsOf(box.Bag[slot]) * 0.8) return;
            s.LastLook = now;
            BagRules.Look(box.Bag, known, (int)slot);
        }

        // ================================================================== laboratorio
        private static Lab LabOf(Session s, bool create = false)
        {
            if (s.Mode != Ev.Lobby) throw new UserError(L.T("Il laboratorio si apre dalla lobby"));
            if (s.Lab == null && create) s.Lab = new Lab();
            return s.Lab ?? throw new UserError(L.T("Riapri il laboratorio"));
        }

        private void FillLab(Lab lab)
        {
            lab.Known.Clear();
            lab.Bag = new ItemStack[Items.Slots];
            foreach (var x in new[] { new[] { "water", "2" }, new[] { "bread", "1" }, new[] { "bandage", "3" }, new[] { "radio", "1" } }) Items.Add(lab.Bag, Items.Get(x[0]), int.Parse(x[1]));
            BagLayout.Relieve(lab.Bag, LabPocketGrams);
            lab.Box = new Stash { Id = "laboratorio", Temporary = true }.Shape(L.T("Cassa di prova"), 30, 80000);
            string[] maybe = { "water", "bread", "medkit", "bandage", "snack", "soda", "coffee", "knife", "pistol", "ammo", "repairkit", "flashlight", "rope", "lockpick", "duct_tape", "backpack" };
            string[] rare = { "money_case", "gold_bar", "diamond" };
            var pick = maybe.OrderBy(x => _labDice.Next()).Take(8).Concat(rare.OrderBy(x => _labDice.Next()).Take(2)).Select(Items.Get).Where(d => d != null).ToArray();
            var free = Enumerable.Range(0, 20).OrderBy(x => _labDice.Next()).ToArray();
            for (int i = 0; i < pick.Length; i++) lab.Box.Bag[free[i]] = new ItemStack { Def = pick[i], Count = pick[i].Max > 1 ? _labDice.Next(1, Math.Min(5, pick[i].Max) + 1) : 1 };
        }

        private static string LabJson(Session s)
        {
            var lab = s.Lab;
            return Json.Obj("slots", Slots(lab.Bag), "grams", Items.Weight(lab.Bag), "maxGrams", Items.MaxWeight(lab.Bag), "give", null, "ground", false, "hand", null, "pocketGrams", lab.Pockets ? LabPocketGrams : 0,
                "lab", new Json.Raw(Json.Obj("discover", lab.Discover, "pockets", lab.Pockets, "editor", Perms.Has(s.Id, AdminPerms.Server))), "box", BoxJson(lab.Box, lab.Discover ? lab.Known : null));
        }

        private static Json.Raw BoxJson(Stash box, HashSet<string> known) => new Json.Raw(Json.Obj("label", box.Label, "temporary", box.Id != "laboratorio" && box.Temporary, "slots", Slots(box.Bag, known), "grams", Items.Weight(box.Bag), "maxGrams", box.Limit));

        /// <summary>"da|posto|a|posto|quantita'|oggetto", dove da e a sono b (borsa) o s (contenitore).</summary>
        private static bool Mossa(string text, out bool fromBox, out int from, out bool toBox, out int to, out int count, out string name)
        {
            var p = (text ?? "").Split('|');
            from = to = count = 0;
            fromBox = p[0] == "s";
            toBox = p.Length == 6 && p[2] == "s";
            name = p.Length == 6 ? p[5] : "";
            return p.Length == 6 && (fromBox || p[0] == "b") && (toBox || p[2] == "b") && int.TryParse(p[1], out from) && int.TryParse(p[3], out to) && int.TryParse(p[4], out count);
        }
    }
}
