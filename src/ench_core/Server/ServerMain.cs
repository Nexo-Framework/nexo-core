using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>Tutto cio' che si salva di un personaggio.</summary>
    internal class CharData
    {
        public string CharName, Look;
        public long Cash, Bank;
        public int Kills, Deaths;
        public ItemStack[] Bag;
        public int Food = 100, Water = 100;
        public long Xp;
        public int Wins, DriftBest;
        public string Job = "";
        public int Grade, JobDone;
        /// <summary>Codice unico del personaggio (come il citizenid di QBCore): non cambia mai e non si riusa.</summary>
        public string Cid = "";
        /// <summary>Lunghezza del nome dentro CharName: il resto e' il cognome.</summary>
        public int FirstLen;
        /// <summary>Dati degli altri script (metadata, conti extra, banda...) in JSON: il cuore li conserva e basta.</summary>
        public string Extra = "";
        /// <summary>Ultima posizione in ogni modalità RP.</summary>
        public Dictionary<string, string> Places = new Dictionary<string, string>();
        public string Place(string mode) => Places.TryGetValue(mode, out var p) ? p : "";
    }

    internal sealed class Session : CharData
    {
        public int Id;
        public string Key;      // license: gli id del server vengono riutilizzati, la license no
        public string Name;     // nome FiveM, quello delle classifiche
        public int Slot = -1;   // personaggio in uso, -1 = deve ancora scegliere
        public bool InStudio;   // sta scegliendo o modificando il personaggio
        public bool SkinEdit;   // nella stanza con il creatore completo (/skin): puo' salvare nome, corpo e aspetto
        public string Mode = Ev.Lobby;
        public bool Alive, Dirty;
        public int DeadSeconds, LifeSeconds;
        public long LastDeath, LastMode, HourStart;
        public int HourEarned;
        public Spot LastSpot;
        /// <summary>In città e già annunciato agli altri script (nexo:playerLoaded).</summary>
        public bool InCity, Leaving;
        /// <summary>Ultimi valori annunciati: servono per dire agli altri script solo cio' che cambia.</summary>
        public long SaidCash, SaidBank;
        public string Reason;
        /// <summary>Contenitore aperto accanto alla borsa, e da dove: se il giocatore si allontana si chiude.</summary>
        public Stash Open;
        public Vector3 OpenAt;
        /// <summary>Auto del baule o del cruscotto aperto, 0 = deposito fermo.</summary>
        public int OpenCar;
        public bool OpenGlove;
        public long LastOpen;
        /// <summary>Armi impugnate dalla borsa: se il pezzo si rompe o se ne va, il server le toglie di mano.</summary>
        public readonly HashSet<string> Held = new HashSet<string>();
        public Dictionary<string, int> Counts = new Dictionary<string, int>();
        /// <summary>Ultimo premio per ogni vittima: evita di farsi uccidere apposta da un amico.</summary>
        public readonly Dictionary<string, long> PaidVictims = new Dictionary<string, long>();
        /// <summary>Carcere (M4): stato nella sessione, pena rimasta in KVP jail:&lt;cid&gt;; timer in millisecondi del server.</summary>
        public bool Jailed;
        public long JailUntil;
        public int JailTotal, JailByGrade;
        public string JailReason = "", JailByCid = "";
        public Place JailReturn;
        /// <summary>Casa in cui si trova (M6): id della casa, "" = fuori; lo stato del contratto è in KVP house:&lt;cid&gt;.</summary>
        public string HouseInside = "";
        /// <summary>Preparazione in corso (M8): ricetta, fine in millisecondi del server, avviso di borsa piena già dato.</summary>
        public string CraftId = "";
        public long CraftUntil;
        public bool CraftWarned;
        /// <summary>Oggetto tolto dalla borsa e tenuto in mano (Full RP); GiveTo = a chi lo sta porgendo, 0 = a nessuno.</summary>
        public ItemStack Hand;
        public int GiveTo;
        public long GiveUntil;
        /// <summary>Ultimo elenco di oggetti a terra ricevuto.</summary>
        public string GroundSeen = "";
        /// <summary>Contenitori gia' guardati, dove la scoperta e' accesa (BagRules), e ora dell'ultimo sguardo.</summary>
        public readonly Dictionary<string, HashSet<string>> Known = new Dictionary<string, HashSet<string>>();
        public long LastLook;
        /// <summary>Borsa e cassa finte del laboratorio, solo nella lobby.</summary>
        public ServerMain.Lab Lab;
    }

    internal sealed class Mode
    {
        public string Id, Resource, Label, Desc, Instance;
        public int Bucket, Max;
        public bool KillPays;
    }

    /// <summary>
    /// Cuore del server: sessioni, soldi, scelta della modalità, comparse, morti e premi.
    /// Il server decide tutto; il client esegue e segnala.
    /// </summary>
    public sealed partial class ServerMain : BaseScript
    {
        // L'istanza 0 e' quella del Full RP: gli script di altri creano li' veicoli e personaggi, e li' riportano chi esce da una casa.
        private const int LobbyBucket = 500, FullRpBucket = 0, SemiRpBucket = 610;
        private readonly Dictionary<int, Session> _sessions = new Dictionary<int, Session>();
        private readonly Dictionary<string, Mode> _modes = new Dictionary<string, Mode>();
        private Spot _lobby, _studio;
        private string _weather, _clock;
        private int _ticks;
        private string _lastModesJson = "";

        public ServerMain()
        {
            Token.Create();
            LoadServerOptions();
            AddCharacterRpc();
            AddInventoryRpc();
            AddShopRpc();
            LoadShops();
            AddStashes();
            AddHands();
            AddLab();
            AddWear();
            AddJobs();
            AddApi();
            AddFramework();
            LoadFramework();
            AddVehiclesRpc();
            LoadVehicles();
            AddEconomyRpc();
            LoadEconomy();
            AddModeration();
            AddAccessControl();
            AddStaff();
            AddGuard();
            AddServerOptions();
            LoadModeration();
            AddFeedbackRpc();
            LoadFeedback();
            LoadStaff();
            LoadAccess();
            AddJusticeRpc();
            AddHousesRpc();
            AddPhoneRpc();
            AddCrimeRpc();
            LoadRecords();
            LoadHouses();
            LoadPhone();
            LoadCrime();

            OnServer.Net(EventHandlers, Ev.Ready, (p, id, a) => OnReady(p, id));
            OnServer.Net(EventHandlers, Ev.Spawned, (p, id, a) => OnSpawned(id));
            OnServer.Net(EventHandlers, Ev.Died, (p, id, a) => OnDied(p, id, a.Int(0), a.Hash(1), a.Bool(2)));
            OnServer.Net(EventHandlers, "playerDropped", (p, id, a) => { if (_sessions.TryGetValue(id, out var ses)) Close(ses); });
            On.Event(EventHandlers, "onResourceStop", a => OnStop(a.Str(0)));

            OnServer.Local(EventHandlers, Ev.LRegister, a => OnRegister(a.Str(0), a.Str(1), a.Str(2), a.Str(3), a.Int(4), a.Int(5), a.Bool(6), a.Str(7)));
            OnServer.Local(EventHandlers, Ev.LRpc, a => OnRpc(a.Int(0), a.Int(1), a.Str(2), a.Str(3), a.Int(4)));
            OnServer.Local(EventHandlers, Ev.LSetMode, a => SetMode(a.Int(0), a.Str(1)));
            OnServer.Local(EventHandlers, Ev.LSpawn, a => With(a, ses => Spawn(ses, new Spot(a.Float(1), a.Float(2), a.Float(3), a.Float(4)), a.Int(5))));
            OnServer.Local(EventHandlers, Ev.LPay, a => With(a, ses => Pay(ses, a.Int(1), a.Str(2))));
            OnServer.Local(EventHandlers, Ev.LXp, a => With(a, ses => AddXp(ses, a.Int(1), a.Str(2), a.Bool(3), a.Int(4))));
            OnServer.Local(EventHandlers, Ev.LDeathCost, a => With(a, ses => DeathCost(ses, a.Int(1), a.Int(2), a.Bool(3))));
            OnServer.Local(EventHandlers, Ev.LMoney, a => With(a, ses => AddCash(ses, a.Int(1), L.T("Amministratore"))));
            OnServer.Local(EventHandlers, Ev.LGive, a =>
            {
                int admin = a.Int(3);
                GiveItem(a.Int(0), a.Str(1), a.Int(2), m => { Log(m); if (Srv.Online(admin)) Ui.Notify(Players[admin], "info", m); });
            });
            OnServer.Local(EventHandlers, Ev.LBank, a => With(a, ses => MoveBank(ses, a.Int(1))));

            Cmd.Add("soldi|money", new Action<int, List<object>, string>(CmdMoney), true);
            Cmd.Add("dai|give", new Action<int, List<object>, string>(CmdGive), true);
            Cmd.Add("xp", new Action<int, List<object>, string>((src, args, raw) =>
            {
                if (args.Count < 2 || !int.TryParse(args[0].ToString(), out int id) || !int.TryParse(args[1].ToString(), out int n) || n < 1 || !_sessions.TryGetValue(id, out var ses) || ses.Slot < 0)
                { Fail(L.T("Uso: xp <id> <punti>")); return; }
                AddXp(ses, n, L.T("Amministratore"), false, 0);
                if (src > 0) Audit.Log(src, "comando:xp", ses.CharName + " +" + n); else Audit.Log("console", "comando:xp", ses.CharName + " +" + n);
                Log(ses.Name + ": +" + n + " XP");
            }), true);
            Cmd.Add("salva|save", new Action<int, List<object>, string>((src, args, raw) => { SaveAll(); Backup(); Log(L.T("salvato")); }), true);
            Cmd.Add("stato|serverstate", new Action<int, List<object>, string>((src, args, raw) => PrintStatus()), true);

            PrepareBucket(LobbyBucket);
            Tick += SecondTick;
        }

        private void With(Args a, Action<Session> run) { if (_sessions.TryGetValue(a.Int(0), out var s) && s.Slot >= 0) run(s); }

        // ================================================================== ingresso e uscita
        private void OnReady(Player player, int id)
        {
            if (_sessions.ContainsKey(id)) return;

            string key = GetPlayerIdentifierByType(player.Handle, "license");
            if (string.IsNullOrEmpty(key))
            {
                // Solo in prova locale (sv_lan) puo' mancare la license.
                if (GetConvarInt("ench_dev", 0) != 1) { player.Drop(L.T("Licenza Rockstar non trovata.")); return; }
                key = "dev:" + player.Name;
            }
            var ids = IdsOf(player.Handle);
            var ban = FindBan(ids);
            if (ban != null)
            {
                AddAccess(key, player.Name, "banned", ban.Reason);
                Log(L.T("accesso negato (ban): {0}", key));
                player.Drop(BanMessage(ban));
                return;
            }
            if (!PassedDoor(player, id, key, ids)) return; // risponde da solo appena ha controllato
            var twin = _sessions.Values.FirstOrDefault(o => o.Key == key);
            if (twin != null)
            {
                if (Srv.Online(twin.Id)) { AddAccess(key, player.Name, "denied", L.T("account già collegato")); player.Drop(L.T("Sei già collegato con questo account.")); return; }
                Close(twin);
            }
            AddAccess(key, player.Name, "ok", "");

            var s = new Session { Id = id, Key = key, Name = player.Name };
            _sessions[id] = s;
            player.State.Set(Ev.BagMode, Ev.Lobby, true);
            player.State.Set(Ev.BagPerms, _staff.TryGetValue(key, out var staffEntry) ? staffEntry.Packed : "", true);
            player.TriggerEvent(Ev.CWeather, _weather);
            SendClock(player);
            Studio(s, false);
            Log(L.T("{0} è entrato - {1}", s.Name, s.Key)); // la license serve per add_principal in secrets.cfg
        }

        private void Close(Session s)
        {
            s.Leaving = true;
            RememberPlace(s);
            LeaveMode(s);
            _msgTimes.Remove(s.Id);
            _lastCall.Remove(s.Id);
            if (s.Slot >= 0) Save(s, true);
            _sessions.Remove(s.Id);
        }

        private void OnStop(string name)
        {
            if (name != GetCurrentResourceName() || GetResourceState(name) == "started") return;
            // Riavvio a server acceso: per chi gioca vale come un'uscita (posto in città, auto, cella e preparazioni in corso), poi rientra da solo.
            foreach (var s in _sessions.Values.ToArray()) On.Try("chiusura", () => Close(s));
            CleanupOutVehicles();
            SaveAll();
            WriteFeedbackFile();
        }

        // ================================================================== modalità
        private void OnRegister(string id, string resource, string label, string desc, int bucket, int max, bool killPays, string instance)
        {
            if (string.IsNullOrEmpty(id) || id == Ev.Lobby) return;
            if (_modes.TryGetValue(id, out var old) && old.Instance == instance) return;
            // Modalità riavviata: chi c'era dentro torna alla lobby.
            if (old != null) KickToLobby(id);
            _modes[id] = new Mode { Id = id, Resource = resource, Label = label, Desc = desc, Bucket = bucket, Max = max, KillPays = killPays, Instance = instance };
            PrepareBucket(bucket);
            Log(L.T("modalità pronta: {0}", label));
            PublishModes();
        }

        private static void PrepareBucket(int bucket)
        {
            // Niente traffico e passanti: e' la voce che pesa di piu' su un PC lento. "set ench_traffic 1" li riaccende nella lobby.
            // Nell'RP si accendono a parte con "ench_rp_traffic"; "relaxed" serve perche' il traffico lo creano i client.
            bool city = bucket == FullRpBucket || bucket == SemiRpBucket;
            bool traffic = bucket == LobbyBucket ? GetConvarInt("ench_traffic", 0) == 1 : city && GetConvarInt("ench_rp_traffic", 0) == 1;
            SetRoutingBucketPopulationEnabled(bucket, traffic);
            SetRoutingBucketEntityLockdownMode(bucket, city ? GetConvar("ench_rp_lockdown", traffic ? "relaxed" : "strict") : traffic ? "relaxed" : "strict");
        }

        private void SetMode(int id, string mode)
        {
            if (string.IsNullOrEmpty(mode) || !_sessions.TryGetValue(id, out var s)) return;
            Player p = Players[id];
            if (s.Slot < 0 || s.InStudio) { Ui.Notify(p, "warn", L.T("Prima finisci col personaggio")); return; }
            if (s.Jailed) { Ui.Notify(p, "warn", L.T("Sei in cella")); return; }
            // Stessa modalità: si esce e si rientra, dal punto iniziale. Non in città, dove l'uscita e l'ingresso salvano e ricaricano il personaggio.
            bool again = s.Mode == mode;
            if (again && Ev.IsRp(mode)) { Ui.Notify(p, "info", L.T("Sei già qui")); return; }
            string[] block = (GetStateBagValue("player:" + id, Ev.BagModeBlock) as object as string ?? "").Split(new[] { '|' }, 2);
            if (block.Length == 2 && block[0].Split(',').Contains(mode)) { Ui.Notify(p, "warn", block[1]); return; }
            long now = GetGameTimer();
            if (now - s.LastMode < 3000) { Ui.Notify(p, "warn", L.T("Aspetta qualche secondo prima di cambiare ancora")); return; }

            Mode m = null;
            if (mode != Ev.Lobby)
            {
                if (!_modes.TryGetValue(mode, out m)) { Ui.Notify(p, "error", L.T("Modalità non disponibile")); return; }
                if (_sessions.Values.Count(o => o != s && o.Mode == mode) >= m.Max) { Ui.Notify(p, "warn", L.T("{0} è piena", m.Label)); return; }
            }
            s.LastMode = now;
            LeaveMode(s);
            // I client puliscono punti, effetti e schermate solo quando la modalità cambia: per loro si passa dalla lobby.
            if (again && m != null) p.TriggerEvent(Ev.CMode, Ev.Lobby);
            EnterMode(s, m);
        }

        private void LeaveMode(Session s)
        {
            if (s.Mode == Ev.Lobby) return;
            StoreHand(s);
            AbortCraft(s); // preparazione in corso annullata con rimborso
            HandleVehicleLeave(s);
            CloseStash(s);
            s.Held.Clear();
            RememberPlace(s); // mentre è in casa non salva l'interno come posto in città
            s.HouseInside = "";
            SuspendJail(s);
            string old = s.Mode;
            if (s.InCity)
            {
                // Prima di cambiare modalità: chi ascolta deve ancora poter leggere e salvare i dati di questo giocatore.
                TriggerEvent("nexo:playerUnloaded", s.Id, s.Leaving);
                s.InCity = false;
            }
            s.Mode = Ev.Lobby;
            TriggerEvent(Ev.LLeave, Token.Get(), s.Id, old);
        }

        private void EnterMode(Session s, Mode m)
        {
            s.Lab = null;
            Player p = Players[s.Id];
            s.Mode = m == null ? Ev.Lobby : m.Id;
            s.Alive = false;
            s.DeadSeconds = 0;
            s.LastSpot = null;
            p.State.Set(Ev.BagMode, s.Mode, true);
            SetPlayerRoutingBucket(p.Handle, m == null ? LobbyBucket : m.Bucket);
            p.TriggerEvent(Ev.CTeam, -1);
            p.TriggerEvent(Ev.CMode, s.Mode);
            if (m == null) Spawn(s, _lobby, 0);
            else TriggerEvent(Ev.LEnter, Token.Get(), s.Id, m.Id, s.Place(m.Id)); // la modalità risponde con LSpawn
            PublishModes();
        }

        private void KickToLobby(string mode)
        {
            foreach (var s in _sessions.Values.Where(o => o.Mode == mode).ToArray())
            {
                if (!Srv.Online(s.Id)) continue;
                LeaveMode(s);
                EnterMode(s, null);
                Ui.ClearMatch(Players[s.Id]);
                Ui.Notify(Players[s.Id], "warn", L.T("Modalità chiusa: sei tornato alla lobby"));
            }
        }

        /// <summary>Elenco modalità per il menu F5, letto da ench_nui.</summary>
        private void PublishModes()
        {
            string json = "[" + string.Join(",", _modes.Values.OrderBy(m => m.Bucket).Select(m => Json.Obj(
                "id", m.Id, "label", m.Label, "desc", m.Desc, "max", m.Max,
                "players", _sessions.Values.Count(s => s.Mode == m.Id)))) + "]";
            if (json == _lastModesJson) return;
            _lastModesJson = json;
            GlobalState.Set(Ev.GlobalModes, json, false);
        }

        // ================================================================== comparse e morti
        private void Spawn(Session s, Spot spot, int protectMs)
        {
            if (!string.IsNullOrEmpty(s.HouseInside)) LeaveHouse(s, false); // morte o altro: si esce dall'istanza della casa
            s.Alive = false;
            s.DeadSeconds = 0;
            s.LastSpot = spot;
            Players[s.Id].TriggerEvent(Ev.CSpawn, spot.X, spot.Y, spot.Z, spot.H, protectMs);
        }

        private void OnSpawned(int id)
        {
            if (!_sessions.TryGetValue(id, out var s) || s.Alive) return;
            if (s.LastSpot == null) return; // nessuna comparsa in corso
            s.Alive = true;
            s.DeadSeconds = 0;
            Up(s);
        }

        /// <summary>In piedi: dopo una comparsa, o rialzato da uno script medico di altri.</summary>
        private void Up(Session s)
        {
            if (s.Mode != Ev.Lobby) TriggerEvent(Ev.LSpawned, Token.Get(), s.Id, s.Mode);
            if (!Ev.IsRp(s.Mode)) return;
            if (s.InCity) TriggerEvent("nexo:playerUp", s.Id);
            else { s.InCity = true; TriggerEvent("nexo:playerLoaded", s.Id); ResumeJail(s); }
        }

        private void OnDied(Player player, int id, int killerId, int weapon, bool head)
        {
            if (!_sessions.TryGetValue(id, out var s) || !s.Alive || s.Jailed) return;
            long now = GetGameTimer();
            if (now - s.LastDeath < 1000) return;
            s.LastDeath = now;
            s.Alive = false;
            CloseStash(s);
            StoreHand(s);
            AbortCraft(s);
            s.DeadSeconds = 0;

            // L'uccisore lo dichiara la vittima: vale solo se e' vivo, nella stessa partita e a distanza credibile.
            Session k = null;
            if (killerId != id && _sessions.TryGetValue(killerId, out var c) && c.Mode == s.Mode && c.Mode != Ev.Lobby
                && GetPlayerRoutingBucket(killerId.ToString()) == GetPlayerRoutingBucket(player.Handle)
                && Vector3.Distance(Srv.Position(killerId), Srv.Position(id)) < 1000f) k = c;

            if (s.Mode == Ev.Lobby) { Spawn(s, _lobby, 0); return; }

            // Statistiche, premi ed elenco uccisioni valgono solo dove le eliminazioni contano: non in Drift ne' nell'RP.
            bool pvp = _modes.TryGetValue(s.Mode, out var m) && m.KillPays;
            if (pvp)
            {
                s.Deaths++;
                s.Dirty = true;
                player.State.Set(Ev.BagDeaths, s.Deaths, true);
            }
            if (pvp && k != null)
            {
                k.Kills++;
                k.Dirty = true;
                Players[k.Id].State.Set(Ev.BagKills, k.Kills, true);
                KillXp(k, s, now);
                PayKill(k, s, now);
            }
            if (!ForeignDeath(s)) Ui.Push(player, Json.Obj("action", "death", "by", k == null || Ev.IsRp(s.Mode) ? null : k.Name));
            if (!Ev.IsRp(s.Mode)) KillFeed(s, k, weapon, head && k != null);
            TriggerEvent(Ev.LKilled, Token.Get(), id, k == null ? id : k.Id, weapon, s.Mode);
            if (s.InCity) TriggerEvent("nexo:playerDown", id, k == null ? 0 : k.Id, weapon);
        }

        /// <summary>set ench_rp_death 0 = nell'RP morte e soccorsi li gestisce uno script di altri.</summary>
        private static bool ForeignDeath(Session s) => Ev.IsRp(s.Mode) && GetConvarInt("ench_rp_death", 1) == 0;

        private void KillFeed(Session victim, Session killer, int weapon, bool head)
        {
            string json = Json.Obj("action", "kill", "killer", killer == null ? null : killer.Name, "victim", victim.Name,
                "weapon", Weapons.Label(weapon), "head", head, "killerId", killer == null ? 0 : killer.Id, "victimId", victim.Id);
            int bucket = GetPlayerRoutingBucket(victim.Id.ToString());
            foreach (var o in _sessions.Values)
                if (o.Mode == victim.Mode && GetPlayerRoutingBucket(o.Id.ToString()) == bucket) Ui.Push(Players[o.Id], json);
        }

        // ================================================================== ogni secondo
        private async Task SecondTick()
        {
            await Delay(1000);
            _ticks++;
            try
            {
                foreach (var s in _sessions.Values.ToArray())
                {
                    if (!Srv.Online(s.Id)) { Close(s); continue; }
                    if (s.Jailed && GetGameTimer() >= s.JailUntil) ReleasePlayer(s, null, L.T("fine pena"));
                    if (s.Alive && Ev.IsLife(s.Mode)) Needs(s);
                    if (_ticks % 30 == 0) RememberPlace(s);
                    if (_ticks % 10 == 0 && s.Jailed) SaveJail(s, false);
                    if (s.Alive || s.InStudio) continue;
                    // Rialzato da uno script medico o da un pannello admin, senza passare dalle nostre comparse.
                    if (s.InCity && s.DeadSeconds >= 2 && GetEntityHealth(GetPlayerPed(s.Id.ToString())) > 100) { s.Alive = true; s.DeadSeconds = 0; Up(s); continue; }
                    if (ForeignDeath(s) && s.InCity) { s.DeadSeconds++; continue; }
                    // Rete di sicurezza: nessuno resta a terra o a schermo nero se una modalità non risponde.
                    if (++s.DeadSeconds >= (s.Mode == Ev.RpFull ? 45 : 15)) Spawn(s, s.LastSpot ?? _lobby, 2000);
                }
                foreach (var m in _modes.Values.ToArray())
                {
                    if (GetResourceState(m.Resource) == "started") continue;
                    _modes.Remove(m.Id);
                    KickToLobby(m.Id);
                    Log(L.T("modalità spenta: {0}", m.Label));
                }
                WatchStashes();
                WatchHands();
                WatchVehicles();
                TickCrafts();
                if (_ticks % 10 == 0) SweepExpiredRents();
                if (_ticks % 10 == 0) WriteFeedbackFile();
                if (_ticks % 60 == 0) SweepExpiredBans();
                PublishModes();
                if (_ticks % 10 == 1) PublishBoards();
                if (_ticks % 30 == 0) foreach (var s in _sessions.Values) if (s.Slot >= 0 && s.Dirty) Save(s, false);
                if (_ticks % 30 == 0) FlushResourceKvp();
                if (_ticks % 1800 == 0) Backup();
            }
            catch (Exception ex) { Log("tick: " + ex); }
        }

        // ================================================================== comandi
        private void CmdMoney(int source, List<object> args, string raw)
        {
            if (args.Count < 2 || !int.TryParse(args[0].ToString(), out int id) || !int.TryParse(args[1].ToString(), out int amount)
                || !_sessions.TryGetValue(id, out var s) || s.Slot < 0) { Fail(L.T("Uso: soldi <id> <importo, anche negativo>")); return; }
            AddCash(s, amount, L.T("Comando soldi"));
            string detail = s.CharName + " " + (amount >= 0 ? "+" : "") + amount;
            if (source > 0) Audit.Log(source, "comando:soldi", detail); else Audit.Log("console", "comando:soldi", detail);
            Log(L.T("{0}: contanti {1}", s.Name, s.Cash));
        }

        private void PrintStatus()
        {
            Log(L.T("modalità: {0}", string.Join(", ", _modes.Values.Select(m => m.Label))));
            foreach (var s in _sessions.Values)
                Log(L.T("{0} {1} | {2} | {3} | vivo={4} | ${5} + ${6} | {7}/{8}", s.Id, s.Name, (s.Slot < 0 ? L.T("sceglie il personaggio") : s.CharName), s.Mode, s.Alive, s.Cash, s.Bank, s.Kills, s.Deaths));
        }

        /// <summary>Righe scritte da un comando lanciato dal pannello admin (null = nessuno in ascolto).</summary>
        private static List<string> _output;
        private static bool _failed;

        private static void Log(string msg) { _output?.Add(msg); Print(msg); }
        private static void Print(string msg) => Debug.WriteLine("[ench_core] " + msg);
        /// <summary>Comando non riuscito: in console è una riga normale, nel pannello un errore.</summary>
        private static void Fail(string msg) { _failed = true; Log(msg); }
    }
}
