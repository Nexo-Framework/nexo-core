using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>
    /// Dare gli oggetti. Full RP: si prende in mano, si porge e l'altro lo prende (animazioni e oggetto visibile in ClientMain.Hands.cs).
    /// Semi RP: piu' oggetti insieme, senza animazione. Qui anche gli oggetti a terra. Il passaggio lo decide e lo fa sempre il server.
    /// </summary>
    public sealed partial class ServerMain
    {
        private const float GiveRange = 3f, GiveManyRange = 4f, PickRange = 3f;
        private const int OfferMs = 20000, PassMs = 900, GroundMax = 200;

        private sealed class Ground { public int Id, Bucket; public ItemStack It; public Vector3 At; public long Until; }
        private readonly Dictionary<int, Ground> _ground = new Dictionary<int, Ground>();
        private int _groundId;

        private void AddHands()
        {
            // n: 0 = zaino, 1 = contenitore aperto
            _rpc["inv:sort"] = (s, text, n) =>
            {
                NeedOurBag();
                if (n == 0) { BagLayout.Sort(s.Bag, BagLayout.Pockets, BagLayout.GearFrom); BagChanged(s); return Bag(s); }
                if (s.Open == null || !StillThere(s)) { CloseStash(s); throw new UserError(L.T("Sei troppo lontano")); }
                string error = BagRules.Sort(s.Open, KnownIn(s, s.Open));
                if (error != null) throw new UserError(error);
                SaveStash(s.Open);
                foreach (var o in Viewers(s.Open)) if (o != s) Show(o);
                return Bag(s);
            };
            // testo = posto|quantita'|oggetto (quantita' 0 = tutto). Lo toglie dalla borsa e lo mette in mano.
            _rpc["inv:hand"] = (s, text, n) =>
            {
                NeedOurBag();
                if (s.Mode != Ev.RpFull) throw new UserError(L.T("Si fa solo nel Full RP"));
                HandsFree(s);
                if (s.Hand != null) throw new UserError(L.T("Hai già qualcosa in mano"));
                var p = text.Split('|');
                if (p.Length != 3 || !int.TryParse(p[0], out int slot) || !int.TryParse(p[1], out int count) || At(s, slot).Def.Name != p[2]) throw new UserError(L.T("L'oggetto non è più lì"));
                if (At(s, slot).Def.Keep) throw new UserError(L.T("Questo oggetto resta con te"));
                s.Hand = TakeOut(s, slot, count);
                BagChanged(s);
                PublishHand(s);
                return Bag(s);
            };
            _rpc["inv:near"] = (s, text, n) => Json.Obj("players", s.Mode != Ev.RpSemi ? Json.Arr(new string[0])
                : Json.Arr(_sessions.Values.Where(o => Together(s, o, GiveManyRange)).OrderBy(o => Vector3.Distance(Srv.Position(o.Id), Srv.Position(s.Id))).Select(o => Json.Obj("id", o.Id, "name", o.CharName))));
            // testo = giocatore|posto:quantita':oggetto,...
            _rpc["inv:give"] = (s, text, n) =>
            {
                NeedOurBag();
                if (s.Mode != Ev.RpSemi) throw new UserError(L.T("Nel Full RP l'oggetto si passa a mano"));
                HandsFree(s);
                var p = text.Split(new[] { '|' }, 2);
                if (p.Length != 2 || !int.TryParse(p[0], out int id) || !_sessions.TryGetValue(id, out var t) || !Together(s, t, GiveManyRange)) throw new UserError(L.T("Non è più vicino a te"));
                var parts = BagLayout.Parse(p[1]);
                string error = BagLayout.Transfer(ref s.Bag, ref t.Bag, parts);
                if (error != null) throw new UserError(error);
                // Prima si salva chi ha dato: se il server cade qui, al peggio manca un oggetto, non si duplica.
                Save(s, false);
                Save(t, false);
                BagChanged(s);
                BagChanged(t);
                string what = string.Join(", ", parts.Select(o => Items.Get(o.Name).Label + " x" + o.Count));
                Ui.Notify(Players[t.Id], "ok", L.T("{0} ti ha dato: {1}", s.CharName, what));
                Ui.Notify(Players[s.Id], "ok", L.T("Hai dato a {0}: {1}", t.CharName, what));
                Audit.Log(s.Id, "inventario:dai", Audit.PlayerLabel(t.Id) + " " + what);
                Show(t);
                return Bag(s);
            };

            // n: 0 = rimetti in borsa quello che hai in mano, 1 = posalo a terra
            _rpc["inv:store"] = (s, text, n) => { NeedOurBag(); LeaveHand(s, n == 1); return Bag(s); };
            OnServer.Net(EventHandlers, Ev.Hand, (p, id, a) => Ask(id, s => LeaveHand(s, a.Int(0) == 1)));
            OnServer.Net(EventHandlers, Ev.HandGive, (p, id, a) => Ask(id, s => Offer(s, a.Int(0))));
            OnServer.Net(EventHandlers, Ev.HandTake, (p, id, a) => Ask(id, t => Take(t, a.Int(0))));
            OnServer.Net(EventHandlers, Ev.Pick, (p, id, a) => Ask(id, s => PickUp(s, a.Int(0))));
        }

        // ================================================================== a mano (Full RP)
        private static void HandsFree(Session s)
        {
            if (!s.InCity || !s.Alive || s.Jailed) throw new UserError(L.T("Non puoi farlo adesso"));
            if (!string.IsNullOrEmpty(s.CraftId)) throw new UserError(L.T("Stai preparando: aspetta che finisca"));
            if (CarOf(s.Id) != 0) throw new UserError(L.T("Prima scendi dal veicolo"));
        }

        /// <summary>Tutti e due in piedi, a piedi, nella stessa zona e vicini.</summary>
        private bool Together(Session s, Session t, float range) => t != s && t.Slot >= 0 && t.Mode == s.Mode && Ev.IsRp(s.Mode) && Ready(s) && Ready(t)
            && GetPlayerRoutingBucket(s.Id.ToString()) == GetPlayerRoutingBucket(t.Id.ToString()) && Vector3.Distance(Srv.Position(s.Id), Srv.Position(t.Id)) <= range;

        private static bool Ready(Session s) => Srv.Online(s.Id) && s.InCity && s.Alive && !s.Jailed && CarOf(s.Id) == 0;

        /// <summary>Toglie "count" pezzi (0 = tutti) da un posto della borsa e li restituisce.</summary>
        private static ItemStack TakeOut(Session s, int slot, int count)
        {
            var it = At(s, slot);
            if (count <= 0 || count > it.Count) count = it.Count;
            int max = Items.MaxWeight(s.Bag);
            var gone = new ItemStack { Def = it.Def, Count = count, Meta = it.Meta };
            if ((it.Count -= count) == 0) s.Bag[slot] = null;
            if (Items.Weight(s.Bag) <= Items.MaxWeight(s.Bag) || Items.MaxWeight(s.Bag) == max) return gone;
            it.Count += count;
            s.Bag[slot] = it;
            throw new UserError(L.T("Senza lo zaino porteresti troppo peso"));
        }

        /// <summary>Quello che si ha in mano lo vedono tutti: ogni client ci attacca il suo oggetto. All'interessato anche la scritta con i tasti.</summary>
        private void PublishHand(Session s)
        {
            if (!Srv.Online(s.Id)) return;
            var p = Players[s.Id];
            p.State.Set(Ev.BagHand, s.Hand == null ? "" : s.Hand.Def.Name + (s.GiveTo != 0 ? "|1" : ""), true);
            Ui.Push(p, Json.Obj("action", "hand", "item", s.Hand == null ? null : Slots(new[] { s.Hand }), "giving", s.GiveTo != 0));
        }

        /// <summary>Rimette in borsa l'oggetto in mano. Se non c'e' un posto libero finisce a terra, mai perso.</summary>
        private void StoreHand(Session s)
        {
            if (s.Hand == null) return;
            var it = s.Hand;
            StopOffer(s);
            s.Hand = null;
            int left = BagLayout.PutBack(s.Bag, it);
            if (left > 0) PutOnGround(s, new ItemStack { Def = it.Def, Count = left, Meta = it.Meta });
            BagChanged(s);
            PublishHand(s);
            if (Srv.Online(s.Id)) Show(s);
        }

        private void LeaveHand(Session s, bool ground)
        {
            if (s.Hand == null) return;
            if (!ground) { StoreHand(s); return; }
            if (!CanGround(s)) throw new UserError(L.T("Non puoi farlo adesso"));
            RoomOnGround();
            var it = s.Hand;
            StopOffer(s);
            s.Hand = null;
            PutOnGround(s, it);
            Save(s, false);
            PublishHand(s);
            Show(s);
        }

        private void Offer(Session s, int target)
        {
            if (s.Hand == null || s.GiveTo != 0) return;
            if (!_sessions.TryGetValue(target, out var t) || !Together(s, t, GiveRange)) throw new UserError(L.T("Non è più vicino a te"));
            if (t.Hand != null || _sessions.Values.Any(o => o.GiveTo == t.Id)) throw new UserError(L.T("Ha già le mani occupate"));
            s.GiveTo = t.Id;
            s.GiveUntil = GetGameTimer() + OfferMs;
            PublishHand(s);
            string what = s.Hand.Def.Label + (s.Hand.Count > 1 ? " x" + s.Hand.Count : "");
            Players[s.Id].TriggerEvent(Ev.CHand, "porgi", t.Id, what);
            Players[t.Id].TriggerEvent(Ev.CHand, "ricevi", s.Id, what);
        }

        private void StopOffer(Session s)
        {
            if (s.GiveTo == 0) return;
            int to = s.GiveTo;
            s.GiveTo = 0;
            if (Srv.Online(to)) Players[to].TriggerEvent(Ev.CHand, "", s.Id, "");
            if (Srv.Online(s.Id)) Players[s.Id].TriggerEvent(Ev.CHand, "", to, "");
        }

        private void Take(Session t, int giver)
        {
            if (!_sessions.TryGetValue(giver, out var s) || s.GiveTo != t.Id || s.Hand == null) return;
            if (!Together(s, t, GiveRange)) { StopOffer(s); PublishHand(s); throw new UserError(L.T("Non è più vicino a te")); }
            if (t.Hand != null) throw new UserError(L.T("Hai già qualcosa in mano"));
            // Il passaggio e' fatto subito; le mani cambiano a meta' dell'animazione.
            t.Hand = s.Hand;
            s.Hand = null;
            s.GiveTo = 0;
            Save(s, false);
            Save(t, false);
            string what = t.Hand.Def.Label + " x" + t.Hand.Count;
            Audit.Log(s.Id, "inventario:dai", Audit.PlayerLabel(t.Id) + " " + what);
            Players[s.Id].TriggerEvent(Ev.CHand, "passa", t.Id, what);
            Players[t.Id].TriggerEvent(Ev.CHand, "prendi", s.Id, what);
            ShowHands(s, t);
        }

        private async void ShowHands(Session s, Session t)
        {
            await Delay(PassMs);
            On.Try("mani", () => { PublishHand(s); PublishHand(t); });
        }

        /// <summary>Ogni secondo: chi non puo' piu' tenere l'oggetto lo rimette via, chi si allontana smette di porgerlo.</summary>
        private void WatchHands()
        {
            long now = GetGameTimer();
            foreach (var s in _sessions.Values.ToArray())
            {
                if (s.Hand != null && !Ready(s)) { StoreHand(s); continue; }
                if (s.GiveTo == 0) continue;
                if (now < s.GiveUntil && _sessions.TryGetValue(s.GiveTo, out var t) && Together(s, t, GiveRange + 0.5f)) continue;
                StopOffer(s);
                PublishHand(s);
            }
            if (_ground.Count > 0) foreach (int id in _ground.Where(g => now > g.Value.Until).Select(g => g.Key).ToArray()) _ground.Remove(id);
            SendGround();
        }

        // ================================================================== a terra
        private static bool CanGround(Session s) => Ev.IsRp(s.Mode) && s.InCity && s.Alive && !s.Jailed && CarOf(s.Id) == 0;

        private void RoomOnGround() { if (_ground.Count >= GroundMax) throw new UserError(L.T("Ci sono già troppi oggetti a terra")); }

        private void PutOnGround(Session s, ItemStack it)
        {
            var at = Srv.Position(s.Id);
            double turn = ++_groundId * 2.4; // sparsi intorno ai piedi: due oggetti posati nello stesso punto restano separati
            _ground[_groundId] = new Ground { Id = _groundId, It = it, Bucket = GetPlayerRoutingBucket(s.Id.ToString()), Until = GetGameTimer() + Math.Max(1, GetConvarInt("ench_ground_minutes", 20)) * 60000L,
                At = new Vector3(at.X + (float)Math.Cos(turn) * 0.55f, at.Y + (float)Math.Sin(turn) * 0.55f, at.Z - 0.95f) };
            Audit.Log(s.Id, "inventario:terra", it.Def.Name + " x" + it.Count);
            SendGround();
        }

        private void PickUp(Session s, int id)
        {
            if (!_ground.TryGetValue(id, out var g) || !CanGround(s) || g.Bucket != GetPlayerRoutingBucket(s.Id.ToString()) || Vector3.Distance(Srv.Position(s.Id), g.At) > PickRange) return;
            int n = g.It.Count;
            while (n > 0 && !Items.Fits(s.Bag, g.It.Def, n, g.It.Meta)) n--;
            if (n == 0) throw new UserError(L.T("Non hai posto, o porteresti troppo peso"));
            if ((g.It.Count -= n) == 0) _ground.Remove(id);
            Items.Add(s.Bag, g.It.Def, n, g.It.Meta);
            Save(s, false);
            BagChanged(s);
            Audit.Log(s.Id, "inventario:raccogli", g.It.Def.Name + " x" + n);
            Ui.Push(Players[s.Id], Json.Obj("action", "gotItem", "name", g.It.Def.Name, "count", n, "label", g.It.Def.Label));
            Show(s);
            SendGround();
        }

        /// <summary>A ognuno gli oggetti della sua zona, solo quando l'elenco cambia (anche entrando e uscendo da una casa).</summary>
        private void SendGround()
        {
            var lists = new Dictionary<int, string>();
            foreach (var s in _sessions.Values)
            {
                if (!Srv.Online(s.Id)) continue;
                string list = "";
                if (_ground.Count > 0 && s.InCity)
                {
                    int bucket = GetPlayerRoutingBucket(s.Id.ToString());
                    if (!lists.TryGetValue(bucket, out list))
                        lists[bucket] = list = string.Join(";", _ground.Values.Where(g => g.Bucket == bucket).Select(g => string.Format(CultureInfo.InvariantCulture, "{0}|{1}|{2}|{3:0.00}|{4:0.00}|{5:0.00}|{6}", g.Id, g.It.Def.Name, g.It.Count, g.At.X, g.At.Y, g.At.Z, Items.Esc(g.It.Def.Label))));
                }
                if (list == s.GroundSeen) continue;
                s.GroundSeen = list;
                Players[s.Id].TriggerEvent(Ev.CGround, list);
            }
        }
    }
}
