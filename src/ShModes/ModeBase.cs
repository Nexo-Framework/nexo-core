using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    internal class Member
    {
        public int Id;
        public string Name;
        public int Score, Kills, Deaths;
        /// <summary>Uso libero della modalità (livello del gungame, squadra...).</summary>
        public int Tag;
        public bool Alive;
        /// <summary>Secondi fuori zona.</summary>
        public int OutOfZone;
        public int Vehicle;
        public Spot LastSpot;
        /// <summary>Posizione dell'ultima volta, solo per le modalità RP.</summary>
        public Spot Saved;
    }

    /// <summary>
    /// Base di ogni modalità. Si occupa di: registrarsi a ench_core, tenere l'elenco dei giocatori,
    /// comparse, armi, premi, classifica, auto. La modalità scrive solo le sue regole.
    /// </summary>
    public abstract class ModeBase : BaseScript
    {
        private readonly string _id, _label, _desc, _instance = Guid.NewGuid().ToString("N");
        private readonly int _bucket, _max;
        private readonly bool _killPays;
        private int _seconds;
        internal readonly Dictionary<int, Member> Members = new Dictionary<int, Member>();
        internal static readonly Random Rng = new Random();

        protected ModeBase(string id, string label, string desc, int bucket, int max, bool killPays)
        {
            _id = id; _label = label; _desc = desc; _bucket = bucket; _max = max; _killPays = killPays;

            OnServer.Local(EventHandlers, Ev.LEnter, a =>
            {
                int h = a.Int(0);
                if (a.Str(1) != _id || !Srv.Online(h)) return;
                Remove(h); // resto di una sessione precedente (ench_core riavviato)
                var m = new Member { Id = h, Name = Srv.NameOf(h), Saved = Spot.TryParse(a.Str(2) ?? "", out var saved) ? saved : null };
                Members[h] = m;
                OnEnter(m);
            });
            OnServer.Local(EventHandlers, Ev.LLeave, a => { if (a.Str(1) == _id) Remove(a.Int(0)); });
            OnServer.Local(EventHandlers, Ev.LSpawned, a =>
            {
                if (a.Str(1) != _id || !Members.TryGetValue(a.Int(0), out var m)) return;
                m.Alive = true;
                m.OutOfZone = 0;
                OnSpawned(m);
            });
            OnServer.Local(EventHandlers, Ev.LKilled, a =>
            {
                if (a.Str(3) != _id || !Members.TryGetValue(a.Int(0), out var v) || !v.Alive) return;
                v.Alive = false;
                v.Deaths++;
                Member k = null;
                if (a.Int(1) != v.Id) Members.TryGetValue(a.Int(1), out k);
                if (k != null) k.Kills++;
                OnKilled(v, k, a.Int(2));
            });
            On.Event(EventHandlers, "onResourceStop", a =>
            {
                // Controllato: un client puo' inviare questo nome, ma lo stato vero lo dice il server.
                if (a.Str(0) != GetCurrentResourceName() || GetResourceState(a.Str(0)) == "started") return;
                foreach (var m in Members.Values) DeleteVehicle(m);
            });
            Tick += SecondTick;
        }

        // ------------------------------------------------------------------ regole della modalità
        /// <summary>Annulla sul server i colpi tra compagni di squadra. same(tiratore, colpito) = true se sono compagni.</summary>
        protected void ShieldTeams(Func<int, int, bool> same) => OnServer.Game(EventHandlers, "weaponDamageEvent", a =>
        {
            int from = (int)Conv.Long(a.Raw(0));
            if (!Members.ContainsKey(from) || !(a.Raw(1) is IDictionary<string, object> hit)) return;
            if (!hit.TryGetValue("hitGlobalId", out var net) || Conv.Long(net) == 0)
                net = hit.TryGetValue("hitGlobalIds", out var all) && all is System.Collections.IEnumerable list ? list.Cast<object>().FirstOrDefault() : null;
            int target = net == null ? 0 : (int)Conv.Long(net);
            if (target == 0) return;
            foreach (int id in Members.Keys)
            {
                if (id == from || !same(from, id)) continue;
                int ped = GetPlayerPed(id.ToString());
                if (ped != 0 && NetworkGetNetworkIdFromEntity(ped) == target) { CancelEvent(); return; }
            }
        });

        internal abstract void OnEnter(Member m);
        internal abstract void OnSpawned(Member m);
        internal abstract void OnKilled(Member victim, Member killer, int weapon);
        internal virtual void OnLeave(Member m) { }
        protected virtual void OnSecond() { }

        // ------------------------------------------------------------------ strumenti
        protected int Bucket => _bucket;
        internal Player P(Member m) => Players[m.Id];

        internal void Spawn(Member m, Spot s, int protectMs)
        {
            m.Alive = false;
            m.LastSpot = s;
            TriggerEvent(Ev.LSpawn, Token.Get(), m.Id, s.X, s.Y, s.Z, s.H, protectMs);
        }

        /// <summary>Ricomparsa dopo un ritardo, solo se nel frattempo il giocatore e' ancora in questa modalità.</summary>
        internal async void SpawnLater(Member m, Func<Spot> where, int delayMs, int protectMs)
        {
            await Delay(delayMs);
            On.Try("ricomparsa", () => { if (Members.TryGetValue(m.Id, out var now) && now == m && !m.Alive) Spawn(m, where(), protectMs); });
        }

        /// <param name="weapons">"WEAPON_PISTOL:120,WEAPON_KNIFE:1" - la prima finisce in mano.</param>
        internal void Loadout(Member m, string weapons, int armor) => P(m).TriggerEvent(Ev.CLoadout, weapons, armor);

        internal void Pay(Member m, int amount, string why) => TriggerEvent(Ev.LPay, Token.Get(), m.Id, amount, why);

        /// <summary>Esperienza. win = conta come vittoria.</summary>
        internal void Xp(Member m, int amount, string why, bool win = false, int driftRecord = 0)
            => TriggerEvent(Ev.LXp, Token.Get(), m.Id, amount, why, win, driftRecord);

        internal void NotifyAll(string kind, string text) { foreach (var m in Members.Values) Ui.Notify(P(m), kind, text); }
        internal void AnnounceAll(string title, string sub, int ms, Func<Member, string> kind = null) { foreach (var m in Members.Values) Ui.Announce(P(m), title, sub, ms, kind == null ? "info" : kind(m)); }

        /// <param name="seconds">secondi rimasti, -1 = nessun timer</param>
        /// <param name="panel">JSON del riquadro proprio della modalità (MatchPanel in web/src/lib/types.ts), diverso per ogni giocatore</param>
        internal static string MatchJson(string title, string sub, int seconds, IEnumerable<Member> rows, Func<Member, string> value, string panel = null)
            => Json.Obj("action", "match", "match", new Json.Raw(Json.Obj(
                "title", title, "sub", sub, "seconds", seconds, "panel", panel == null ? null : new Json.Raw(panel),
                "rows", Json.Arr(rows.Select(r => Json.Obj("id", r.Id, "name", r.Name, "value", value(r)))))));

        internal void PushAll(string json) { foreach (var m in Members.Values) Ui.Push(P(m), json); }

        /// <summary>Riporta in gioco chi sta fuori dalla zona per piu' di 8 secondi.</summary>
        internal void CheckZone(Spot center, float radius, Func<Spot> where)
        {
            foreach (var m in Members.Values.ToArray())
            {
                if (!m.Alive) continue;
                if (center.Distance2D(Srv.Position(m.Id)) <= radius) { m.OutOfZone = 0; continue; }
                m.OutOfZone++;
                if (m.OutOfZone == 2) Ui.Notify(P(m), "warn", L.T("Sei fuori dalla zona: rientra entro 8 secondi"));
                else if (m.OutOfZone > 10) { m.OutOfZone = 0; Spawn(m, where(), 2000); }
            }
        }

        internal void GiveVehicle(Member m, string model, Spot s)
        {
            DeleteVehicle(m);
            m.Vehicle = Garage.Give(P(m), model, s, veh => m.Vehicle == veh);
        }

        internal static void DeleteVehicle(Member m)
        {
            Garage.Delete(m.Vehicle);
            m.Vehicle = 0;
        }

        /// <summary>Righe utili di un file data/*.txt della risorsa ("#" = commento).</summary>
        internal static List<string[]> ReadData(string file)
        {
            var list = new List<string[]>();
            string text = LoadResourceFile(GetCurrentResourceName(), file);
            if (string.IsNullOrEmpty(text)) { Log(L.T("manca {0}", file)); return list; }
            foreach (var raw in text.TrimStart('\uFEFF').Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length > 0 && line[0] != '#') list.Add(line.Split('|').Select(x => x.Trim()).ToArray());
            }
            return list;
        }

        internal static T Pick<T>(IList<T> list) => list[Rng.Next(list.Count)];

        /// <summary>Tra i punti dati sceglie quello piu' lontano dagli avversari vivi.</summary>
        internal Spot FarSpot(IList<Spot> spots, Member me)
        {
            var others = Members.Values.Where(o => o != me && o.Alive).Select(o => Srv.Position(o.Id)).ToList();
            if (others.Count == 0) return Pick(spots);
            Spot best = spots[0];
            float bestD = -1f;
            foreach (var s in spots)
            {
                float d = others.Min(o => s.Distance2D(o)) + Rng.Next(12);
                if (d > bestD) { bestD = d; best = s; }
            }
            return best;
        }

        protected static void Log(string msg) => Debug.WriteLine("[" + GetCurrentResourceName() + "] " + msg);

        private void Remove(int h)
        {
            if (!Members.TryGetValue(h, out var m)) return;
            Members.Remove(h);
            DeleteVehicle(m);
            if (Srv.Online(h)) Ui.ClearMatch(P(m));
            On.Try("uscita", () => OnLeave(m));
        }

        private async Task SecondTick()
        {
            await Delay(1000);
            // Ripetuta ogni 5 s: se ench_core viene riavviato la modalità si ripresenta da sola.
            if (_seconds++ % 5 == 0)
            {
                TriggerEvent(Ev.LRegister, Token.Get(), _id, GetCurrentResourceName(), _label, _desc, _bucket, _max, _killPays, _instance);
                foreach (int h in Members.Keys.ToArray())
                    if (!Srv.Online(h) || (GetStateBagValue("player:" + h, Ev.BagMode) as object as string) != _id) Remove(h);
            }
            On.Try("secondo", OnSecond);
        }
    }

    /// <summary>Round da vincere, scelti nel menu di PvP Mappe e PvP Squadre: per la partita vale la scelta di chi e' entrato in coda per primo.</summary>
    internal static class RoundRule
    {
        public const int Default = 3;
        private static readonly int[] Options = { 1, 3, 5, 7, 10 };

        /// <summary>Campo i dell'azione del menu. Se manca resta la scelta di prima; false = numero non ammesso.</summary>
        public static bool Read(string[] p, int i, ref int rounds)
        {
            if (p.Length <= i) return true;
            if (!int.TryParse(p[i], out int n) || !Options.Contains(n)) return false;
            rounds = n;
            return true;
        }

        /// <summary>Premi in proporzione ai round: quelli di sempre valgono per 3.</summary>
        public static int Prize(int amount, int rounds) => amount * rounds / Default;
    }
}
