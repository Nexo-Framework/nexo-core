using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>Ingresso, comparse, armi, morte e regole a schermo valide in ogni modalità.</summary>
    public sealed partial class ClientMain : BaseScript
    {
        // Minimappa, scritte di GTA e ruota armi nascoste ovunque: le armi si cambiano con numeri e rotellina.
        private static readonly int[] HiddenHud = { 1, 2, 3, 4, 6, 7, 8, 9, 13, 19, 20, 22 };
        private const int HudWeapon = 2; // icona e munizioni
        private const int ControlWeaponWheel = 37;
        private const int ControlAttack = 24;

        private readonly ModeEmblem _emblem = new ModeEmblem();
        private bool _started, _playing, _dressed, _down;
        private bool _lobby = true, _jailed;
        private int _spawnId;
        private int _tpId;
        private bool _moving; // spostamento lontano a schermo nero: lo riaccende lui
        private int _seatAt, _seated; // quando il server ha mandato l'ultimo veicolo e quando ci siamo saliti
        private int _protectUntil, _frozenUntil;

        public ClientMain()
        {
            On.Event(EventHandlers, Ev.CSpawn, a => OnSpawn(a.Float(0), a.Float(1), a.Float(2), a.Float(3), a.Int(4)));
            On.Event(EventHandlers, Ev.CLoadout, a => OnLoadout(a.Str(0) ?? "", a.Int(1)));
            On.Event(EventHandlers, Ev.CMode, a => { _lobby = a.Str(0) == Ev.Lobby; _emblem.Enter(a.Str(0) ?? ""); });
            On.Event(EventHandlers, "ench_core:client:spawned", a => _emblem.Spawned());
            On.Event(EventHandlers, Ev.CFreeze, a => { _frozenUntil = GetGameTimer() + a.Int(0); FreezeEntityPosition(PlayerPedId(), true); });
            On.Event(EventHandlers, Ev.CTeam, a => OnTeam(a.Int(0)));
            On.Event(EventHandlers, Ev.CVehicle, a => OnVehicle(a.Int(0), a.Bool(1)));
            On.Event(EventHandlers, Ev.CJail, a => OnJail(a.Bool(0), a.Float(1), a.Float(2), a.Float(3), a.Float(4), a.Int(5), a.Str(6)));
            On.Event(EventHandlers, Ev.CTeleport, a => Teleport(a.Float(0), a.Float(1), a.Float(2), a.Bool(3)));
            On.Event(EventHandlers, Ev.CNoclip, a => SetNoclip(a.Bool(0)));
            On.Event(EventHandlers, Ev.CHeal, a => OnHeal(a.Int(0)));
            On.Event(EventHandlers, Ev.CWeapon, a => OnWeapon(a.Str(0) ?? "", a.Int(1)));
            On.Event(EventHandlers, Ev.CHurt, a => OnHurt(a.Int(0), a.Int(1)));
            On.Event(EventHandlers, Ev.CWeather, a => ApplyWeather(a.Str(0)));
            On.Event(EventHandlers, Ev.CClock, a => { _clock = ClockRules.Wrap(a.Int(0)); _clockRuns = a.Bool(1); _clockFrom = GetGameTimer(); ApplyClock(); });
            AddStudio();
            AddHands();

            RegisterCommand("pos", new Action<int, List<object>, string>((s, a, r) =>
            {
                int ped = PlayerPedId();
                Vector3 p = GetEntityCoords(ped, true);
                Debug.WriteLine(string.Format(CultureInfo.InvariantCulture, "{0:0.0},{1:0.0},{2:0.0},{3:0}", p.X, p.Y, p.Z, GetEntityHeading(ped)));
            }), false);

            Tick += StartTick;
        }

        private async Task StartTick()
        {
            await Delay(100);
            if (_started || !NetworkIsSessionStarted()) return;
            _started = true;
            Tick -= StartTick;
            _ = LoadInteriors();

            SetTextChatEnabled(false); // la chat e' la nostra (ench_nui, tasto T)
            SetMaxWantedLevel(0);
            for (int i = 1; i <= 15; i++) EnableDispatchService(i, false);
            DisplayRadar(false);
            ApplyClock();
            ApplyWeather(WeatherRules.Default);
            TriggerServerEvent(Ev.Ready);
            Tick += FrameTick;
            Tick += WatchTick;
            Tick += ClockTick;
        }

        private int _clock = 43200, _clockFrom; // secondi di gioco dalla mezzanotte e momento in cui sono arrivati
        private bool _clockRuns;

        /// <summary>Orario scelto dal server (F10 > Server): qui si ripete ogni secondo, fermo o che scorre, così nessun altro script lo cambia.</summary>
        private void ApplyClock()
        {
            int s = _clockRuns ? ClockRules.Wrap(_clock + (GetGameTimer() - _clockFrom) * (long)ClockRules.Speed / 1000) : _clock;
            NetworkOverrideClockTime(s / 3600, s / 60 % 60, s % 60);
        }

        private async Task ClockTick() { ApplyClock(); _emblem.Update(); await Delay(1000); }

        /// <summary>Meteo scelto dal server (pannello admin): vale per tutti e resta finché il server non lo cambia.</summary>
        private static void ApplyWeather(string kind)
        {
            string weather = WeatherRules.Normalize(kind) ?? WeatherRules.Default;
            ClearOverrideWeather();
            SetWeatherTypeNowPersist(weather);
        }

        // ================================================================== comparsa
        private async void OnSpawn(float x, float y, float z, float heading, int protectMs)
        {
            int id = ++_spawnId; // una comparsa piu' recente annulla quella in corso
            StopNoclip(true);
            _playing = _down = _moving = false;
            // Primo ingresso, stanza dei personaggi o un'altra zona: si guarda solo quando e' tutto caricato. Vicino si ricompare subito.
            bool far = _studio || !_dressed || MapLoad.IsFar(x, y, z);
            try
            {
                if (!IsScreenFadedOut()) { DoScreenFadeOut(150); await Delay(160); }
                if (id != _spawnId) return;

                CloseStudio();
                EndClothPreview();
                bool changed = _lookChanged || !_dressed;
                if (changed) { await ApplyLook(); _dressed = true; }
                if (id != _spawnId) return;

                RequestCollisionAtCoord(x, y, z);
                NetworkResurrectLocalPlayer(x, y, z, heading, true, false);
                int ped = PlayerPedId();
                ClearPedTasksImmediately(ped);
                FreezeEntityPosition(ped, true);
                SetEntityCoordsNoOffset(ped, x, y, z, false, false, false);
                RemoveAllPedWeapons(ped, true);
                ClearPlayerWantedLevel(PlayerId());

                if (far) await MapLoad.Area(x, y, z, () => id == _spawnId);
                int limit = GetGameTimer() + (far ? 1000 : 8000);
                while (!HasCollisionLoadedAroundEntity(ped) && GetGameTimer() < limit)
                {
                    RequestCollisionAtCoord(x, y, z);
                    await Delay(50);
                }
                if (changed) await MapLoad.Dressed(() => id == _spawnId);
                if (id != _spawnId) return;
                PutOnGround(ped, x, y, z);

                SetPedMaxHealth(ped, 200);
                SetEntityHealth(ped, 200);
                SetPedArmour(ped, 0);
                SetPlayerHealthRechargeMultiplier(PlayerId(), 0f);
                NetworkSetFriendlyFireOption(true);
                SetCanAttackFriendly(ped, true, false);
                CleanSkin(ped);
                if (far)
                {
                    // Le modalità danno il veicolo solo dopo la comparsa: lo si aspetta a schermo nero, al riparo dai colpi.
                    SetPlayerInvincible(PlayerId(), true);
                    int asked = GetGameTimer(), tp = _tpId;
                    ShutdownLoadingScreen();
                    ShutdownLoadingScreenNui();
                    TriggerEvent("ench_core:client:spawned"); // locale: la NUI toglie la schermata di morte
                    TriggerServerEvent(Ev.Spawned);
                    while (id == _spawnId && GetGameTimer() < asked + (_seatAt >= asked ? 4000 : 700) && _seated < asked) await Delay(50);
                    if (id != _spawnId) return;
                    ped = PlayerPedId();
                    if (_jailed || tp != _tpId)
                    {
                        // Appena entrato e' stato portato in cella o altrove: fermo e invincibile li gestisce quello spostamento.
                        if (!_jailed) SetPlayerInvincible(PlayerId(), false);
                        _playing = true;
                        if (!_moving) DoScreenFadeIn(250);
                        return;
                    }
                }
                SetPlayerInvincible(PlayerId(), protectMs > 0);
                _protectUntil = protectMs > 0 ? GetGameTimer() + protectMs : 0;
                if (GetGameTimer() >= _frozenUntil) FreezeEntityPosition(ped, false);

                ShutdownLoadingScreen();
                ShutdownLoadingScreenNui();
                DoScreenFadeIn(250);
                _playing = true;
                if (!far)
                {
                    TriggerEvent("ench_core:client:spawned"); // locale: la NUI toglie la schermata di morte
                    TriggerServerEvent(Ev.Spawned);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine(L.T("[ench_core] comparsa: {0}", ex));
                ShutdownLoadingScreen();
                ShutdownLoadingScreenNui();
                DoScreenFadeIn(0);
            }
        }

        /// <summary>Spostamento lontano: resta fermo finche' il terreno non e' caricato, altrimenti si cade sotto la mappa.
        /// ground = true (segnaposto sulla mappa): scende in verticale sul terreno vero dopo aver caricato la zona.</summary>
        private async void Teleport(float x, float y, float z, bool ground = false)
        {
            int id = _spawnId, tp = ++_tpId, ped = PlayerPedId();
            if (ground || _landing) StopNoclip(true);
            Vector3 from = GetEntityCoords(ped, true);
            bool far = Vector3.Distance(new Vector3(from.X, from.Y, 0f), new Vector3(x, y, 0f)) > MapLoad.Far || _moving; // _moving: lo schermo e' gia' nero, tocca a questo riaccenderlo
            try
            {
                if (far)
                {
                    _moving = true;
                    DoScreenFadeOut(150);
                    await Delay(160);
                    if (id != _spawnId || tp != _tpId) return; // la comparsa o lo spostamento piu' recente riaccende lo schermo
                }
                if (ground)
                {
                    float gz = 0f;
                    bool found = GetGroundZFor_3dCoord(x, y, 1000f, ref gz, false);
                    if (!found)
                    {
                        // La zona non e' ancora caricata: si va in alto, si aspetta il terreno e si scende.
                        SetEntityCoordsNoOffset(ped, x, y, 1000f, false, false, false);
                        FreezeEntityPosition(ped, true);
                        int sky = GetGameTimer() + 5000;
                        do { RequestCollisionAtCoord(x, y, 1000f); await Delay(100); }
                        while (id == _spawnId && !HasCollisionLoadedAroundEntity(ped) && GetGameTimer() < sky);
                        if (id != _spawnId) return;
                        found = GetGroundZFor_3dCoord(x, y, 1000f, ref gz, false);
                    }
                    z = found ? gz + 1f : 50f;
                }
                else z += 1f;
                SetEntityCoordsNoOffset(ped, x, y, z, false, false, false);
                FreezeEntityPosition(ped, true);
                if (far) await MapLoad.Area(x, y, z, () => id == _spawnId && tp == _tpId);
                int limit = GetGameTimer() + (far ? 1000 : 5000);
                do { RequestCollisionAtCoord(x, y, z); await Delay(100); }
                while (id == _spawnId && !HasCollisionLoadedAroundEntity(ped) && GetGameTimer() < limit);
                if (id == _spawnId && ground)
                {
                    float gz2 = 0f;
                    if (GetGroundZFor_3dCoord(x, y, z + 2f, ref gz2, false) && Math.Abs(gz2 - z) < 20f) SetEntityCoordsNoOffset(ped, x, y, gz2 + 1f, false, false, false);
                    else PutOnGround(ped, x, y, z);
                }
            }
            catch (Exception ex) { Debug.WriteLine("[ench_core] " + L.T("spostamento: ") + ex); }
            finally { if (far && id == _spawnId && tp == _tpId) { _moving = false; DoScreenFadeIn(250); } }
            if (id == _spawnId && !_jailed && _frozenUntil == 0 && !_noclip) FreezeEntityPosition(ped, false);
        }

        private static void PutOnGround(int ped, float x, float y, float z)
        {
            float ground = 0f;
            if (GetGroundZFor_3dCoord(x, y, z + 1.5f, ref ground, false) && Math.Abs(ground - z) < 6f)
            {
                SetEntityCoordsNoOffset(ped, x, y, ground + 1f, false, false, false);
                return;
            }
            // Punto sbagliato (dentro un muro o sotto terra): il gioco cerca un posto valido vicino.
            var safe = new Vector3();
            if (GetSafeCoordForPed(x, y, z, false, ref safe, 16)) SetEntityCoordsNoOffset(ped, safe.X, safe.Y, safe.Z + 1f, false, false, false);
        }

        // ================================================================== comandi del server
        private void OnLoadout(string weapons, int armor)
        {
            int ped = PlayerPedId();
            RemoveAllPedWeapons(ped, true);
            bool first = true;
            foreach (string w in weapons.Split(','))
            {
                var p = w.Split(':');
                if (p.Length != 2 || !int.TryParse(p[1], out int ammo)) continue;
                uint hash = (uint)GetHashKey(p[0]);
                if (!IsWeaponValid(hash)) continue; // arma di un modulo che qui non c'e'
                GiveWeaponToPed(ped, hash, ammo, false, first);
                if (first) SetCurrentPedWeapon(ped, hash, true);
                first = false;
            }
            SetPedArmour(ped, armor);
        }

        /// <summary>0 = salute piena.</summary>
        private static void OnHeal(int amount)
        {
            int ped = PlayerPedId();
            if (IsEntityDead(ped)) return;
            int max = GetEntityMaxHealth(ped);
            SetEntityHealth(ped, amount <= 0 ? max : Math.Min(max, GetEntityHealth(ped) + amount));
            if (amount <= 0) CleanSkin(ped);
        }

        private static void OnWeapon(string name, int ammo)
        {
            int ped = PlayerPedId();
            uint hash = (uint)GetHashKey(name);
            if (ammo < 0) { RemoveWeaponFromPed(ped, hash); return; } // rotta, buttata o lasciata in un deposito
            if (!HasPedGotWeapon(ped, hash, false)) GiveWeaponToPed(ped, hash, 0, false, true);
            if (ammo > 0) AddAmmoToPed(ped, hash, ammo);
            SetCurrentPedWeapon(ped, hash, true);
        }

        /// <summary>Fame e sete. floor = salute (0..100) sotto cui non si scende, 0 = si puo' morire.</summary>
        private static void OnHurt(int amount, int floor)
        {
            int ped = PlayerPedId(), now = GetEntityHealth(ped);
            if (IsEntityDead(ped) || amount <= 0 || (floor > 0 && now <= 100 + floor)) return;
            SetEntityHealth(ped, floor > 0 ? Math.Max(100 + floor, now - amount) : now - amount);
        }

        private static void OnTeam(int team)
        {
            // Con una squadra i compagni non si feriscono; -1 = tutti contro tutti.
            SetPlayerTeam(PlayerId(), team);
            NetworkSetFriendlyFireOption(team < 0);
            SetCanAttackFriendly(PlayerPedId(), team < 0, false);
        }

        private async void OnVehicle(int netId, bool stock)
        {
            int spawn = _spawnId;
            _seatAt = GetGameTimer();
            for (int i = 0; i < 100 && !NetworkDoesNetworkIdExist(netId); i++) await Delay(50);
            int veh = NetworkDoesNetworkIdExist(netId) ? NetworkGetEntityFromNetworkId(netId) : 0;
            if (veh == 0 || spawn != _spawnId) return;
            SetPedIntoVehicle(PlayerPedId(), veh, -1);
            SetVehicleOnGroundProperly(veh);
            if (!stock)
            {
                SetVehicleModKit(veh, 0);
                foreach (int mod in new[] { 11, 12, 13 }) SetVehicleMod(veh, mod, GetNumVehicleMods(veh, mod) - 1, false); // motore, freni, cambio
                ToggleVehicleMod(veh, 18, true); // turbo
            }
            SetVehicleEngineOn(veh, true, true, false);
            _seated = GetGameTimer();
        }

        /// <summary>Arresto/rilascio (M4): in cella il ped è ammanettato e bloccato, niente armi né fuga; al rilascio torna dove era.</summary>
        private async void OnJail(bool jailed, float x, float y, float z, float h, int seconds, string reason)
        {
            int ped = PlayerPedId();
            _jailed = jailed;
            int id = _spawnId, tp = ++_tpId;
            bool far = _moving || MapLoad.IsFar(x, y, z);
            if (far) { _moving = true; DoScreenFadeOut(0); }
            if (jailed)
            {
                StopNoclip(true);
                _protectUntil = 0; // la fine della protezione da comparsa non deve togliere l'invincibilita' in cella
                SetEntityCoordsNoOffset(ped, x, y, z, false, false, false);
                FreezeEntityPosition(ped, true);
                SetEnableHandcuffs(ped, true);
                SetPlayerInvincible(PlayerId(), true);
                ClearPedTasksImmediately(ped);
            }
            else
            {
                SetEnableHandcuffs(ped, false);
                FreezeEntityPosition(ped, far);
                SetPlayerInvincible(PlayerId(), false);
                SetEntityCoordsNoOffset(ped, x, y, z, false, false, false);
            }
            if (!far) return;
            try { await MapLoad.Area(x, y, z, () => id == _spawnId && tp == _tpId); }
            catch (Exception ex) { Debug.WriteLine("[ench_core] " + L.T("spostamento: ") + ex); }
            if (id != _spawnId || tp != _tpId) return;
            if (!_jailed && _frozenUntil == 0) FreezeEntityPosition(ped, false);
            _moving = false;
            DoScreenFadeIn(250);
        }

        // ================================================================== ogni frame: solo il minimo
        private Task FrameTick()
        {
            if (_noclip) NoclipFrame();
            foreach (int id in HiddenHud) HideHudComponentThisFrame(id);
            // Le munizioni di GTA in alto a destra tornavano anche col riquadro dell'arma nascosto: spente, e il riquadro sta fuori dallo schermo.
            DisplayAmmoThisFrame(false);
            SetHudComponentPosition(HudWeapon, 2f, 2f);
            DisableControlAction(0, ControlWeaponWheel, true);
            if (_jailed)
            {
                DisablePlayerFiring(PlayerId(), true);
                DisableControlAction(0, ControlAttack, true);
                DisableControlAction(0, 25, true); // mirino
                DisableControlAction(0, 140, true); // pugno
                DisableControlAction(0, 141, true);
                DisableControlAction(0, 142, true);
            }
            if (_lobby || _frozenUntil != 0 || _jailed) DisablePlayerFiring(PlayerId(), true);
            return Task.FromResult(0);
        }

        /// <summary>10 volte al secondo: morte, fine protezione, fine blocco.</summary>
        private const int SkinHead = 1, SkinZones = 6;
        private int _facesAt;

        /// <summary>Toglie sangue, lividi e graffi. ClearPedBloodDamage da sola toglie solo il sangue: i segni restavano sul viso anche cambiando aspetto.</summary>
        private static void CleanSkin(int ped)
        {
            ClearPedBloodDamage(ped);
            ResetPedVisibleDamage(ped);
            for (int zone = 0; zone < SkinZones; zone++) ClearPedDamageDecalByZone(ped, zone, "ALL");
        }

        private async Task WatchTick()
        {
            await Delay(100);
            int ped = PlayerPedId();
            int now = GetGameTimer();

            // Lividi e graffi ognuno li vede per conto suo: ogni computer pulisce i visi di tutti i giocatori vicini.
            if (now >= _facesAt)
            {
                _facesAt = now + 2000;
                foreach (var p in Players) ClearPedDamageDecalByZone(GetPlayerPed(p.Handle), SkinHead, "ALL");
            }

            if (_frozenUntil != 0 && now >= _frozenUntil)
            {
                _frozenUntil = 0;
                if (_playing) FreezeEntityPosition(ped, false);
            }
            if (_protectUntil != 0 && (now >= _protectUntil || (_frozenUntil == 0 && IsControlPressed(0, ControlAttack))))
            {
                _protectUntil = 0;
                SetPlayerInvincible(PlayerId(), false);
            }
            if (_down && !IsEntityDead(ped))
            {
                // Rialzato da un altro script: da qui in poi una nuova morte conta di nuovo.
                _down = false;
                _playing = true;
                TriggerEvent("ench_core:client:spawned");
            }
            if (!_playing || !IsEntityDead(ped)) return;

            _playing = false;
            _down = true;
            int killer = GetPedSourceOfDeath(ped);
            if (killer != 0 && IsEntityAVehicle(killer)) killer = GetPedInVehicleSeat(killer, -1);
            int killerId = 0;
            if (killer != 0 && IsEntityAPed(killer) && IsPedAPlayer(killer)) killerId = GetPlayerServerId(NetworkGetPlayerIndexFromPed(killer));
            int bone = 0;
            bool head = killerId != 0 && GetPedLastDamageBone(ped, ref bone) && bone == BoneHead;
            TriggerServerEvent(Ev.Died, killerId, GetPedCauseOfDeath(ped), head);
        }
    }
}
