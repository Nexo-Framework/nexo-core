using System;
using System.Collections.Generic;
using System.Linq;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>
    /// Gli NPC delle bande visti dal gioco: esegue gli ordini del server sui ped di cui questo giocatore ha il controllo (posto a terra, arma,
    /// indole, compito), dice al server chi lo vede e quando spara, mostra le frasi e passa i ped al radar (nexo_minimappa).
    /// </summary>
    internal sealed partial class GangNpcs
    {
        private const int TickMs = 500, AgainMs = 3000, SpeechMs = 3000, SeenMs = 1500, ShotMs = 1000, Hate = 5, Friend = 1, TeamMs = 2000;
        private const float SpeechAt = 35f, FeelAt = 25f;
        /// <summary>Attaccando: oltre CloseAt avanza sparando, sotto combatte; torna ad avanzare oltre AgainAt.</summary>
        private const float CloseAt = 16f, AgainAt = 26f;

        private sealed class Local { public int Ped, NextAt, SayId = -1, TextUntil, Boarding, Color, Since = GetGameTimer(); public bool Ready, Close; public string Task = "", Text = ""; }

        private List<GangOrder> _orders = new List<GangOrder>();
        private readonly Dictionary<int, Local> _locals = new Dictionary<int, Local>();
        /// <summary>Nemici di questo giocatore presenti qui: NPC delle altre bande e giocatori.</summary>
        private readonly List<int> _foes = new List<int>();
        private int _nextAt, _nextSeen, _nextShot, _nextTeam;
        private readonly uint[] _groups = new uint[GangBook.Count];
        private string _radar = "";

        public GangNpcs(EventHandlerDictionary handlers) => On.Event(handlers, "ench_gangwar:client:npc", a => OnOrders(a.Str(0)));

        private void OnOrders(string text)
        {
            _orders = GangOrder.Parse(text);
            foreach (int net in _locals.Keys.Where(n => _orders.All(o => o.Net != n)).ToArray()) _locals.Remove(net);
        }

        public void Leave()
        {
            _orders.Clear();
            _locals.Clear();
            _foes.Clear();
            Radar("");
            if (_groups[0] != 0) SetPedRelationshipGroupHash(PlayerPedId(), unchecked((uint)GetHashKey("PLAYER")));
        }

        private void Radar(string peds)
        {
            if (peds == _radar) return;
            _radar = peds;
            BaseScript.TriggerEvent("nexo_minimappa:client:npc", peds);
        }

        /// <summary>Ogni fotogramma durante la Gang War.</summary>
        public void Step()
        {
            int now = GetGameTimer(), me = PlayerPedId();
            if (_orders.Count > 0 && now > _nextShot && IsPedShooting(me))
            {
                _nextShot = now + ShotMs;
                BaseScript.TriggerServerEvent("ench_gangwar:server:shot", IsPedCurrentWeaponSilenced(me));
            }
            Speech(now);
            if (now < _nextAt) return;
            _nextAt = now + TickMs;
            int team = GetPlayerTeam(PlayerId());
            if (team < 0 || team >= GangBook.Count) return; // la squadra arriva con la comparsa
            if (now > _nextTeam) { _nextTeam = now + TeamMs; Sides(); }

            // Prima si guarda chi c'e', poi si danno i compiti.
            var here = new List<KeyValuePair<GangOrder, int>>();
            var near = new List<int>();
            _foes.Clear();
            foreach (var o in _orders)
            {
                int ped = PedOf(o.Net);
                if (ped == 0 || IsEntityDead(ped)) continue;
                here.Add(new KeyValuePair<GangOrder, int>(o, ped));
                if (o.Gang == team) continue;
                near.Add(ped);
                _foes.Add(ped);
            }
            for (int player = 0; player < 256; player++)
            {
                if (!NetworkIsPlayerActive(player)) continue;
                int other = GetPlayerTeam(player), ped = GetPlayerPed(player);
                if (player != PlayerId() && other >= 0 && other != team && ped != 0 && !IsEntityDead(ped)) _foes.Add(ped);
            }

            bool look = now > _nextSeen, alive = !IsEntityDead(me);
            int id = GetPlayerServerId(PlayerId()), seat = 0;
            var men = here.Where(h => h.Key.Do == GangDo.Follow && h.Key.Target == id).ToList();
            var seen = new List<string>();
            foreach (var h in here)
            {
                GangOrder o = h.Key;
                int ped = h.Value;
                On.Try("npc", () =>
                {
                    var l = Know(o, ped);
                    if (o.Do != GangDo.Follow) { Drive(o, l, ped, now); return; }
                    if (o.Target != id) return; // gli uomini degli altri li comanda il loro capo
                    if (NetworkHasControlOfEntity(ped)) { if (alive) Follow(o, l, ped, me, seat, now); }
                    else { l.Ready = false; NetworkRequestControlOfEntity(ped); }
                    seat++;
                });
                if (!look || o.Do == GangDo.Follow || o.Gang == team) continue;
                if (alive && Sees(o, ped, me)) seen.Add(o.Net.ToString());
                else
                    foreach (var man in men) if (Sees(o, ped, man.Value)) { seen.Add(o.Net + ":" + man.Key.Net); break; }
            }
            Radar(string.Join(",", near));
            if (seen.Count == 0) return;
            _nextSeen = now + SeenMs;
            BaseScript.TriggerServerEvent("ench_gangwar:server:seen", string.Join(",", seen));
        }

        /// <summary>Ogni banda ha il suo gruppo: odia le altre due e lascia in pace i giocatori della sua.</summary>
        private void Sides()
        {
            if (_groups[0] == 0)
            {
                for (int i = 0; i < _groups.Length; i++) AddRelationshipGroup("NEXO_BANDA" + i, ref _groups[i]);
                foreach (uint one in _groups) foreach (uint two in _groups) SetRelationshipBetweenGroups(one == two ? Friend : Hate, one, two);
            }
            for (int player = 0; player < 256; player++)
            {
                if (!NetworkIsPlayerActive(player)) continue;
                int team = GetPlayerTeam(player), ped = GetPlayerPed(player);
                if (team < 0 || team >= _groups.Length || ped == 0) continue;
                if (unchecked((uint)GetPedRelationshipGroupHash(ped)) != _groups[team]) SetPedRelationshipGroupHash(ped, _groups[team]);
            }
        }

        private Local Know(GangOrder o, int ped)
        {
            if (_locals.TryGetValue(o.Net, out var l) && l.Ped == ped) return l;
            _locals[o.Net] = l = new Local { Ped = ped };
            var post = GangBook.Post(o.Gang, o.Index);
            if (post.Top >= 0) SetPedComponentVariation(ped, 3, post.Top, post.Color, 0); // la maglia del colore della banda
            return l;
        }

        private static int PedOf(int net)
        {
            if (net == 0 || !NetworkDoesNetworkIdExist(net)) return 0;
            int ped = NetworkGetEntityFromNetworkId(net);
            return ped != 0 && DoesEntityExist(ped) ? ped : 0;
        }

        /// <summary>Davanti vede lontano; entro 25 metri si accorge anche di chi gli arriva di lato o alle spalle.</summary>
        private static bool Sees(GangOrder o, int ped, int who)
        {
            float d = Vector3.Distance(GetEntityCoords(ped, false), GetEntityCoords(who, false));
            if (d > GangBook.Post(o.Gang, o.Index).Sight) return false;
            if (d <= FeelAt) return Clear(ped, who);
            int car = GetVehiclePedIsIn(who, false);
            return HasEntityClearLosToEntityInFront(ped, who) || car != 0 && HasEntityClearLosToEntityInFront(ped, car);
        }

        // ------------------------------------------------------------------ compiti
        private void Drive(GangOrder o, Local l, int ped, int now)
        {
            Hear(o, l, ped, now);
            if (!NetworkHasControlOfEntity(ped)) { l.Ready = false; l.Task = ""; return; }
            var post = GangBook.Post(o.Gang, o.Index);
            if (!Place(o, l, ped)) return;
            if (!l.Ready) { Setup(o, post, ped); l.Ready = true; l.Task = ""; }

            int player = o.Target <= 0 ? -1 : GetPlayerFromServerId(o.Target), target = o.Target < 0 ? PedOf(-o.Target) : player == -1 ? 0 : GetPlayerPed(player);
            if (target != 0 && (!DoesEntityExist(target) || IsEntityDead(target))) target = 0;
            string how = o.Do == GangDo.Combat ? Approach(o, l, post, ped, target) : "";
            // Mentre combatte il punto cambia di continuo: conta solo se il bersaglio non e' caricato qui.
            string task = o.Do + how + "|" + target + (o.Do == GangDo.Combat && target != 0 ? "" : "|" + (int)o.Goal.X / 4 + "|" + (int)o.Goal.Y / 4);
            bool changed = task != l.Task;
            if (!changed && now < l.NextAt) return;
            l.Task = task;
            l.NextAt = now + AgainMs;
            Run(o, post, ped, target, how, changed);
        }

        /// <summary>Come va addosso al bersaglio: corre se non lo vede o e' lontano, avanza sparando, da vicino combatte.</summary>
        private static string Approach(GangOrder o, Local l, GangPost post, int ped, int target)
        {
            if (target == 0) return "cerca";
            if (post.Role == GangBook.Sniper && !o.Down || post.Role == GangBook.Brawler) return "lotta";
            float d = Vector3.Distance(GetEntityCoords(ped, false), GetEntityCoords(target, false));
            bool clear = Clear(ped, target);
            l.Close = clear && d < (l.Close ? AgainAt : CloseAt);
            return l.Close ? "lotta" : clear && d < 60f ? "avanza" : "corre";
        }

        private static void Run(GangOrder o, GangPost post, int ped, int target, string how, bool changed)
        {
            switch (o.Do)
            {
                case GangDo.Warn:
                    if (target == 0 || !changed) return;
                    ClearPedTasks(ped);
                    Arm(ped, post);
                    if (post.Role == GangBook.Brawler) TaskTurnPedToFaceEntity(ped, target, -1);
                    else TaskAimGunAtEntity(ped, target, -1, false);
                    return;
                case GangDo.Combat: // se combatte gia' contro di lui l'ordine non si ripete: ricomincerebbe da capo
                    if (changed) Arm(ped, post);
                    if (how == "cerca") { if (changed) Walk(ped, o.Goal, 3f, 3f); }
                    else if (how == "corre") TaskGoToEntity(ped, target, -1, CloseAt - 4f, 3f, 1073741824, 0);
                    else if (how == "avanza") { if (changed) TaskGoToEntityWhileAimingAtEntity(ped, target, target, 3f, true, CloseAt - 4f, 4f, true, false, unchecked((uint)GetHashKey("FIRING_PATTERN_BURST_FIRE"))); }
                    else if (changed || !IsPedInCombat(ped, target)) TaskCombatPed(ped, target, 0, 16);
                    return;
                case GangDo.Flank:
                case GangDo.Retreat: if (changed) Walk(ped, o.Goal, 3f, 1.5f); return;
                case GangDo.Investigate:
                    if (!changed) return;
                    if (post.Role == GangBook.Sniper && !o.Down) TaskGuardCurrentPosition(ped, 3f, 3f, true); // non lascia il tetto
                    else Walk(ped, o.Goal, 3f, 2f);
                    return;
                case GangDo.Back: if (changed) Walk(ped, o.Post, 2f, 3f); return;
                default:
                    if (!changed) return;
                    ClearPedTasks(ped);
                    if (post.Role == GangBook.Sniper) TaskGuardCurrentPosition(ped, 3f, 3f, true);
                    else TaskWanderInArea(ped, o.Post.X, o.Post.Y, o.Post.Z, 22f, 6f, 1f); // sempre in giro, mai piantati
                    return;
            }
        }

        private static void Walk(int ped, GangPoint to, float speed, float stop)
        {
            ClearPedTasks(ped);
            TaskFollowNavMeshToCoord(ped, to.X, to.Y, to.Z, speed, -1, stop, false, 0f);
        }

        private static void Arm(int ped, GangPost post) => SetCurrentPedWeapon(ped, unchecked((uint)GetHashKey(post.Weapon)), true);

        /// <summary>Il server crea il ped alla quota del centro: qui, con la mappa caricata, si mette su un punto vero. false = aspetta la mappa.</summary>
        private static bool Place(GangOrder o, Local l, int ped)
        {
            Vector3 at = GetEntityCoords(ped, false);
            float dx = at.X - o.Post.X, dy = at.Y - o.Post.Y, off = dx * dx + dy * dy;
            bool untouched = !l.Ready && off < 1f, fell = at.Z < o.Post.Z - 20f && off < 2500f;
            if (!untouched && !fell) { if (!l.Ready) FreezeEntityPosition(ped, false); return true; }
            RequestCollisionAtCoord(o.Post.X, o.Post.Y, o.Post.Z);
            bool wait = GetGameTimer() - l.Since < 10000; // oltre dieci secondi si mette giu' comunque: fermo sotto la mappa bloccherebbe la conquista
            if (wait && !HasCollisionLoadedAroundEntity(ped) && !fell) { FreezeEntityPosition(ped, true); return false; }
            Vector3 to = Vector3.Zero;
            float ground = 0f;
            bool found = GangBook.Post(o.Gang, o.Index).Role == GangBook.Sniper && !o.Down && Roof(o.Post, ref to);
            if (!found) found = GetSafeCoordForPed(o.Post.X, o.Post.Y, o.Post.Z, false, ref to, 16) && Math.Abs(to.X - o.Post.X) < 25f && Math.Abs(to.Y - o.Post.Y) < 25f && Math.Abs(to.Z - o.Post.Z) < 12f;
            if (!found && GetGroundZFor_3dCoord(o.Post.X, o.Post.Y, o.Post.Z + 8f, ref ground, false)) { to = new Vector3(o.Post.X, o.Post.Y, ground); found = true; }
            if (!found && wait) { FreezeEntityPosition(ped, true); return false; }
            if (!found) to = new Vector3(o.Post.X, o.Post.Y, o.Post.Z);
            SetEntityCoords(ped, to.X, to.Y, to.Z, false, false, false, false);
            FreezeEntityPosition(ped, false);
            return true;
        }

        /// <summary>Un tetto piano vicino al posto, fra 3 e 12 metri sopra la strada. Se non c'e' il cecchino resta a terra.</summary>
        private static bool Roof(GangPoint post, ref Vector3 spot)
        {
            for (int i = 0; i < 24; i++)
            {
                double a = i * 2.4;
                float far = 3f * (float)Math.Sqrt(i), x = post.X + (float)Math.Cos(a) * far, y = post.Y + (float)Math.Sin(a) * far, z = 0f, side = 0f;
                if (!Top(x, y, post.Z, ref z) || z - post.Z < 3f || z - post.Z > 12f) continue;
                bool flat = true;
                for (int k = 0; k < 4 && flat; k++) flat = Top(x + (k == 0 ? 1f : k == 1 ? -1f : 0f), y + (k == 2 ? 1f : k == 3 ? -1f : 0f), post.Z, ref side) && Math.Abs(side - z) < 0.3f;
                if (!flat) continue;
                spot = new Vector3(x, y, z);
                return true;
            }
            return false;
        }

        private static bool Top(float x, float y, float from, ref float z)
        {
            bool hit = false;
            Vector3 end = Vector3.Zero, normal = Vector3.Zero;
            int thing = 0;
            int probe = StartExpensiveSynchronousShapeTestLosProbe(x, y, from + 25f, x, y, from - 5f, 1, 0, 4);
            GetShapeTestResult(probe, ref hit, ref end, ref normal, ref thing);
            z = end.Z;
            return hit && normal.Z > 0.9f;
        }

        private void Setup(GangOrder o, GangPost post, int ped)
        {
            // Solo la prima volta: quando passa a un altro giocatore le ferite restano.
            if (GetEntityMaxHealth(ped) != post.Health) { SetPedMaxHealth(ped, post.Health); SetEntityMaxHealth(ped, post.Health); SetEntityHealth(ped, post.Health); SetPedArmour(ped, post.Armour); }
            SetPedRelationshipGroupHash(ped, _groups[o.Gang]);
            SetEntityCanBeDamagedByRelationshipGroup(ped, false, unchecked((int)_groups[o.Gang])); // il fuoco amico non conta
            uint weapon = unchecked((uint)GetHashKey(post.Weapon));
            if (!HasPedGotWeapon(ped, weapon, false)) GiveWeaponToPed(ped, weapon, 500, false, true);
            SetPedInfiniteAmmo(ped, true, weapon);
            Arm(ped, post);
            SetPedDropsWeaponsWhenDead(ped, false);
            SetBlockingOfNonTemporaryEvents(ped, true); // niente fughe da passante: solo gli ordini
            SetPedFleeAttributes(ped, 0, false);
            SetPedCombatAttributes(ped, 0, post.Role != GangBook.Brawler); // usa i ripari
            SetPedCombatAttributes(ped, 5, true);
            SetPedCombatAttributes(ped, 46, true); // combatte anche contro chi e' armato meglio
            SetPedCombatAbility(ped, 2);
            bool sniper = post.Role == GangBook.Sniper && !o.Down;
            SetPedCombatRange(ped, post.Role == GangBook.Brawler ? 0 : sniper ? 2 : 1);
            SetPedCombatMovement(ped, sniper ? 0 : 2); // il cecchino resta sul tetto, tutti gli altri vanno addosso (3 vuol dire ritirarsi)
            Vector3 at = GetEntityCoords(ped, false);
            if (sniper) SetPedSphereDefensiveArea(ped, at.X, at.Y, at.Z, 6f, false, false);
            else RemovePedDefensiveArea(ped, false);
            SetPedAccuracy(ped, post.Accuracy);
            SetPedSeeingRange(ped, Math.Max(80f, post.Sight));
            SetPedKeepTask(ped, true);
        }

        // ------------------------------------------------------------------ frasi
        private static void Hear(GangOrder o, Local l, int ped, int now)
        {
            if (o.SayId == l.SayId) return;
            bool late = l.SayId < 0 && o.SayId > 1; // chi arriva dopo non sente le frasi vecchie
            l.SayId = o.SayId;
            string[] lines = GangBook.Lines(o.Gang, o.Say);
            if (late || lines.Length == 0) return;
            l.Color = o.Gang;
            l.Text = lines[(o.SayId + o.Index) % lines.Length];
            l.TextUntil = now + SpeechMs;
            string voice = o.Say == "avverte" ? "GENERIC_INSULT_MED" : o.Say == "attacca" || o.Say == "aggira" || o.Say == "caduto" ? "GENERIC_INSULT_HIGH" : o.Say == "ripiega" ? "GENERIC_FRIGHTENED_MED" : "";
            if (voice.Length > 0) PlayAmbientSpeech1(ped, voice, "SPEECH_PARAMS_FORCE_SHOUTED");
        }

        private static readonly int[][] Tints = { new[] { 226, 190, 255 }, new[] { 180, 255, 200 }, new[] { 255, 185, 180 } };

        private void Speech(int now)
        {
            foreach (var l in _locals.Values)
            {
                if (now >= l.TextUntil || !DoesEntityExist(l.Ped) || IsEntityDead(l.Ped)) continue;
                Vector3 p = GetEntityCoords(l.Ped, false);
                float x = 0f, y = 0f;
                if (Vector3.Distance(p, GetEntityCoords(PlayerPedId(), false)) > SpeechAt || !GetScreenCoordFromWorldCoord(p.X, p.Y, p.Z + 1.1f, ref x, ref y)) continue;
                SetTextFont(4);
                SetTextScale(0.36f, 0.36f);
                SetTextColour(Tints[l.Color][0], Tints[l.Color][1], Tints[l.Color][2], 240);
                SetTextOutline();
                SetTextCentre(true);
                SetTextEntry("STRING");
                AddTextComponentString(l.Text);
                DrawText(x, y);
            }
        }
    }
}
