using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>
    /// Oggetto in mano, passaggio tra due giocatori e oggetti a terra. Qui solo aspetto, animazioni e tasti: chi ha cosa lo decide il server.
    /// Gli oggetti sono locali: ogni client li crea da se' leggendo lo state bag "inmano", cosi' non serve crearli in rete.
    /// </summary>
    public sealed partial class ClientMain
    {
        private const string GiveDict = "mp_common", GiveClip = "givetake1_a", TakeClip = "givetake1_b", PickDict = "pickup_object", PickClip = "pickup_low";
        /// <summary>Punto dell'animazione in cui il braccio e' disteso: chi porge resta fermo li' finche' l'altro non prende.</summary>
        private const float ArmOut = 0.32f;
        private const int RightHand = 28422, LeftHand = 60309, UpperBody = 48, UpperLoop = 49;
        private const float SeeHands = 60f, SeeGround = 45f;

        private sealed class Held { public string Item; public int Object, Ped; public bool Giving, Seen, Busy; }
        private sealed class Lying { public string Item, Label; public int Count, Object; public Vector3 At; public bool Seen, Busy; }
        private readonly Dictionary<int, Held> _hands = new Dictionary<int, Held>();
        private readonly Dictionary<string, Lying> _lying = new Dictionary<string, Lying>();
        private readonly List<int> _arms = new List<int>(), _armsBefore = new List<int>(); // chi sta porgendo, vicino a noi
        private string _posesText = "";
        private Dictionary<string, HandPose> _poses = new Dictionary<string, HandPose>();
        private int _giveTo, _takeFrom;
        private string _takeWhat = "";

        private void AddHands()
        {
            On.Event(EventHandlers, Ev.CHand, a => OnHand(a.Str(0) ?? "", a.Int(1), a.Str(2) ?? ""));
            On.Event(EventHandlers, Ev.CGround, a => OnGround(a.Str(0) ?? ""));
            On.Event(EventHandlers, "onClientResourceStop", a => { if (a.Str(0) == GetCurrentResourceName()) ClearHands(); });
            CamEnd.Listen(EventHandlers);
            Target.Init(EventHandlers, UseHandPoint);
            Tick += HandsTick;
            Tick += ArmTick;
        }

        private void UseHandPoint(string id)
        {
            int at = id.IndexOf(':');
            if (id == "lab:0") { TriggerEvent("ench_nui:client:open", "lab"); return; }
            if (at < 0 || !int.TryParse(id.Substring(at + 1), out int n)) return;
            switch (id.Substring(0, at))
            {
                case "dai": TriggerServerEvent(Ev.HandGive, n); break;
                case "prendi": TriggerServerEvent(Ev.HandTake, n); break;
                case "terra": PickAnim(n); break;
            }
        }

        // ================================================================== passaggio
        private void OnHand(string step, int other, string what)
        {
            switch (step)
            {
                case "porgi": _giveTo = other; Reach(other, GiveClip, 0f, true); break;
                case "ricevi": _takeFrom = other; _takeWhat = what; break;
                case "passa": _giveTo = 0; Reach(other, GiveClip, ArmOut, false); break;
                case "prendi": _takeFrom = 0; Reach(other, TakeClip, 0f, false); break;
                default:
                    if (_takeFrom == other) _takeFrom = 0;
                    if (_giveTo != other) break;
                    _giveTo = 0;
                    StopAnimTask(PlayerPedId(), GiveDict, GiveClip, 3f);
                    break;
            }
        }

        /// <summary>Si gira verso l'altra persona e allunga la mano. hold = resta col braccio disteso (lo ferma ArmTick).</summary>
        private async void Reach(int other, string clip, float start, bool hold)
        {
            int ped = PlayerPedId(), him = PedOf(other);
            if (him != 0 && start == 0f) TaskTurnPedToFaceEntity(ped, him, 500);
            if (!await LoadAnim(GiveDict)) return;
            if (start == 0f) await Delay(hold ? 450 : 150);
            if (IsEntityDead(ped) || IsPedInAnyVehicle(ped, true) || hold && _giveTo != other) return;
            SetEntityAnimSpeed(ped, GiveDict, clip, 1f);
            TaskPlayAnim(ped, GiveDict, clip, 6f, -4f, hold ? -1 : 2200, hold ? UpperLoop : UpperBody, start, false, false, false);
            RemoveAnimDict(GiveDict);
        }

        private async void PickAnim(int id)
        {
            int ped = PlayerPedId();
            if (await LoadAnim(PickDict)) TaskPlayAnim(ped, PickDict, PickClip, 6f, -4f, 900, UpperBody, 0f, false, false, false);
            RemoveAnimDict(PickDict);
            await Delay(350);
            TriggerServerEvent(Ev.Pick, id);
        }

        private static async Task<bool> LoadAnim(string dict)
        {
            RequestAnimDict(dict);
            for (int end = GetGameTimer() + 1500; !HasAnimDictLoaded(dict) && GetGameTimer() < end;) await Delay(10);
            return HasAnimDictLoaded(dict);
        }

        private static int PedOf(int serverId)
        {
            int player = GetPlayerFromServerId(serverId);
            return player < 0 ? 0 : GetPlayerPed(player);
        }

        /// <summary>A ogni fotogramma, solo se qualcuno vicino sta porgendo: ferma il braccio disteso. Vale anche per gli altri giocatori, visti da qui.</summary>
        private Task ArmTick()
        {
            if (_arms.Count == 0) return Delay(100);
            foreach (int ped in _arms)
                if (IsEntityPlayingAnim(ped, GiveDict, GiveClip, 3) && GetEntityAnimCurrentTime(ped, GiveDict, GiveClip) >= ArmOut) SetEntityAnimSpeed(ped, GiveDict, GiveClip, 0f);
            return Task.FromResult(0);
        }

        // ================================================================== ogni 120 ms
        private async Task HandsTick()
        {
            await Delay(120);
            int me = PlayerPedId(), mine = GetPlayerServerId(PlayerId());
            Vector3 at = GetEntityCoords(me, true);
            ReadPoses();
            foreach (Held h in _hands.Values) h.Seen = false;
            _armsBefore.Clear();
            _armsBefore.AddRange(_arms);
            _arms.Clear();
            int near = 0;
            float best = 2.2f;
            if (GetActivePlayers() as object is System.Collections.IEnumerable players)
                foreach (object o in players)
                {
                    int id = GetPlayerServerId(Convert.ToInt32(o)), ped = GetPlayerPed(Convert.ToInt32(o));
                    if (id <= 0 || ped == 0) continue;
                    float far = Vector3.Distance(GetEntityCoords(ped, true), at);
                    if (id != mine && far < best && !IsEntityDead(ped) && !IsPedInAnyVehicle(ped, true)) { best = far; near = id; }
                    string text = GetStateBagValue("player:" + id, Ev.BagHand) as object as string;
                    if (!string.IsNullOrEmpty(text) && far < SeeHands) HoldIn(id, ped, text);
                }
            foreach (int ped in _armsBefore) if (!_arms.Contains(ped) && DoesEntityExist(ped)) SetEntityAnimSpeed(ped, GiveDict, GiveClip, 1f); // ha finito: il braccio torna giu'
            List<int> gone = null;
            foreach (KeyValuePair<int, Held> h in _hands) if (!h.Value.Seen && !h.Value.Busy) (gone = gone ?? new List<int>()).Add(h.Key);
            if (gone != null) foreach (int id in gone) { Remove(_hands[id].Object); _hands.Remove(id); }

            _hands.TryGetValue(mine, out Held own);
            bool free = _playing && !_down && !IsPedInAnyVehicle(me, true);
            if (own != null && GetSelectedPedWeapon(me) != Unarmed) SetCurrentPedWeapon(me, unchecked((uint)Unarmed), true);

            Target.Begin("dai:");
            Target.Begin("prendi:");
            if (free && own != null && !own.Giving && _takeFrom == 0 && near != 0) Target.Set("dai:" + near, Chest(PedOf(near)), L.T("Dai l'oggetto"), LabelOf(own.Item), GiveColor, 2.4f, 4f, 2.5f, 0.15f);
            if (free && own == null && _takeFrom != 0 && PedOf(_takeFrom) != 0) Target.Set("prendi:" + _takeFrom, Chest(PedOf(_takeFrom)), L.T("Prendi l'oggetto"), _takeWhat, GiveColor, 3f, 5f, 2.5f, 0.1f);
            Target.End("dai:");
            Target.End("prendi:");
            GroundTick(at, free);
            Target.Begin("lab:");
            if (_playing && Vector3.Distance(LabAt, at) < 12f && (GetStateBagValue("player:" + mine, Ev.BagMode) as object as string ?? Ev.Lobby) == Ev.Lobby) Target.Set("lab:0", LabAt, L.T("Laboratorio inventario"), L.T("Prova"), GiveColor, 2.4f, 6f, 2f, 0.3f);
            Target.End("lab:");
        }

        private static int Unarmed => GetHashKey("WEAPON_UNARMED");
        /// <summary>Accanto al bancone della Cyber Bar.</summary>
        private static readonly Vector3 LabAt = new Vector3(332.9f, -910.1f, 29.3f);
        private const string GiveColor = "#34d399";

        /// <summary>Davanti al petto, arrotondato: il punto si aggiorna solo se la persona si sposta davvero.</summary>
        private static Vector3 Chest(int ped)
        {
            Vector3 p = GetOffsetFromEntityInWorldCoords(ped, 0f, 0.25f, 0.25f);
            return new Vector3((float)Math.Round(p.X * 10) / 10, (float)Math.Round(p.Y * 10) / 10, (float)Math.Round(p.Z * 10) / 10);
        }

        private static string LabelOf(string item) => Items.Get(item)?.Label ?? "";

        private void HoldIn(int id, int ped, string text)
        {
            int cut = text.IndexOf('|');
            string item = cut < 0 ? text : text.Substring(0, cut);
            if (!_hands.TryGetValue(id, out Held h)) _hands[id] = h = new Held();
            h.Seen = true;
            h.Giving = cut >= 0;
            if (h.Giving) _arms.Add(ped);
            if (h.Busy || h.Item == item && h.Ped == ped && DoesEntityExist(h.Object)) return;
            Remove(h.Object);
            h.Object = 0;
            h.Item = item;
            h.Ped = ped;
            Attach(h);
        }

        private async void Attach(Held h)
        {
            h.Busy = true;
            string item = h.Item;
            int obj = await Make(HandPose.ModelOf(_poses, "h:" + item), GetEntityCoords(h.Ped, true));
            h.Busy = false;
            if (obj == 0) return;
            if (!DoesEntityExist(h.Ped) || h.Item != item || !_hands.ContainsValue(h)) { Remove(obj); return; }
            h.Object = obj;
            SetEntityCollision(obj, false, false);
            HandPose p = HandPose.Of(_poses, "h:" + item);
            AttachEntityToEntity(obj, h.Ped, GetPedBoneIndex(h.Ped, p.Right ? RightHand : LeftHand), p.N[0], p.N[1], p.N[2], p.N[3], p.N[4], p.N[5], true, true, false, true, 1, true);
        }

        /// <summary>Posizioni cambiate dallo staff dal laboratorio: gli oggetti gia' in mano si riagganciano.</summary>
        private void ReadPoses()
        {
            string text = GetStateBagValue("global", Ev.GlobalPoses) as object as string ?? "";
            if (text == _posesText) return;
            _posesText = text;
            _poses = HandPose.ParseAll(text);
            foreach (Held h in _hands.Values) h.Item = null;
        }

        /// <summary>Crea l'oggetto (solo su questo computer); 0 se il gioco non lo conosce o non lo carica in tempo.</summary>
        private static async Task<int> Make(string name, Vector3 at)
        {
            for (int i = 0; !IsModelInCdimage((uint)GetHashKey(name)); i++) { if (i >= ItemProps.Fallback.Length) return 0; name = ItemProps.Fallback[i]; }
            uint model = (uint)GetHashKey(name);
            RequestModel(model);
            for (int end = GetGameTimer() + 3000; !HasModelLoaded(model) && GetGameTimer() < end;) await Delay(20);
            if (!HasModelLoaded(model)) return 0;
            int obj = CreateObjectNoOffset(model, at.X, at.Y, at.Z, false, false, false);
            SetModelAsNoLongerNeeded(model);
            return obj;
        }

        private static void Remove(int obj)
        {
            if (obj == 0 || !DoesEntityExist(obj)) return;
            SetEntityAsMissionEntity(obj, true, true);
            DeleteEntity(ref obj);
        }

        // ================================================================== a terra
        // Testo dal server: numero|oggetto|quantita'|x|y|z|nome;...
        private void OnGround(string text)
        {
            foreach (Lying g in _lying.Values) g.Seen = false;
            foreach (string part in text.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string[] p = part.Split('|');
                if (p.Length != 7 || !int.TryParse(p[2], out int count)) continue;
                if (!_lying.TryGetValue(p[0], out Lying g)) _lying[p[0]] = g = new Lying { Item = p[1], At = new Vector3(Num(p[3]), Num(p[4]), Num(p[5])), Label = Items.Unesc(p[6]) };
                g.Count = count;
                g.Seen = true;
            }
            var gone = new List<string>();
            foreach (KeyValuePair<string, Lying> g in _lying) if (!g.Value.Seen) gone.Add(g.Key);
            foreach (string id in gone) { Remove(_lying[id].Object); _lying.Remove(id); }
        }

        private static float Num(string t) => float.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? v : 0f;

        private void GroundTick(Vector3 at, bool free)
        {
            Target.Begin("terra:");
            foreach (KeyValuePair<string, Lying> pair in _lying)
            {
                Lying g = pair.Value;
                float far = Vector3.Distance(g.At, at);
                if (far > SeeGround) { if (g.Object != 0) { Remove(g.Object); g.Object = 0; } continue; }
                if (g.Object == 0 && !g.Busy) Lay(g);
                if (free && far < 8f) Target.Set("terra:" + pair.Key, new Vector3(g.At.X, g.At.Y, g.At.Z + 0.15f), L.T("Raccogli"), g.Label + (g.Count > 1 ? " x" + g.Count : ""), GiveColor, 2f, 5f, 2f, 0.3f);
            }
            Target.End("terra:");
        }

        private async void Lay(Lying g)
        {
            g.Busy = true;
            int obj = await Make(HandPose.ModelOf(_poses, "h:" + g.Item), new Vector3(g.At.X, g.At.Y, g.At.Z + 0.3f));
            if (obj != 0 && !_lying.ContainsValue(g)) { Remove(obj); return; }
            if (obj != 0)
            {
                // Prima si appoggia, poi si spegne la collisione. Se il terreno non risponde si usa la quota ai piedi di chi l'ha gettato: mai sospeso.
                if (!PlaceObjectOnGroundProperly(obj)) SetEntityCoordsNoOffset(obj, g.At.X, g.At.Y, g.At.Z + 0.05f, false, false, false);
                SetEntityCollision(obj, false, false);
                FreezeEntityPosition(obj, true);
                g.Object = obj;
            }
            else await Delay(5000); // modello non disponibile: si riprova piano, il punto per raccoglierlo c'e' comunque
            g.Busy = false;
        }

        private void ClearHands()
        {
            foreach (Held h in _hands.Values) Remove(h.Object);
            foreach (Lying g in _lying.Values) Remove(g.Object);
            _hands.Clear();
            _lying.Clear();
            Target.Clear();
        }
    }
}
