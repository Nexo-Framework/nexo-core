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
        private const int ControlWeaponWheel = 37;
        private const int ControlAttack = 24;

        private bool _started, _playing, _dressed, _down;
        private bool _lobby = true, _jailed;
        private int _spawnId;
        private int _protectUntil, _frozenUntil;

        public ClientMain()
        {
            On.Event(EventHandlers, Ev.CSpawn, a => OnSpawn(a.Float(0), a.Float(1), a.Float(2), a.Float(3), a.Int(4)));
            On.Event(EventHandlers, Ev.CLoadout, a => OnLoadout(a.Str(0) ?? "", a.Int(1)));
            On.Event(EventHandlers, Ev.CMode, a => _lobby = a.Str(0) == Ev.Lobby);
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
            AddStudio();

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

            SetTextChatEnabled(false); // la chat e' la nostra (ench_nui, tasto T)
            SetMaxWantedLevel(0);
            for (int i = 1; i <= 15; i++) EnableDispatchService(i, false);
            DisplayRadar(false);
            NetworkOverrideClockTime(12, 0, 0);
            ApplyWeather(WeatherRules.Default);
            TriggerServerEvent(Ev.Ready);
            Tick += FrameTick;
            Tick += WatchTick;
        }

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
            _playing = _down = false;
            try
            {
                if (!IsScreenFadedOut()) { DoScreenFadeOut(150); await Delay(160); }
                if (id != _spawnId) return;

                CloseStudio();
                EndClothPreview();
                if (_lookChanged || !_dressed) { await ApplyLook(); _dressed = true; }
                if (id != _spawnId) return;

                RequestCollisionAtCoord(x, y, z);
                NetworkResurrectLocalPlayer(x, y, z, heading, true, false);
                int ped = PlayerPedId();
                ClearPedTasksImmediately(ped);
                FreezeEntityPosition(ped, true);
                SetEntityCoordsNoOffset(ped, x, y, z, false, false, false);
                RemoveAllPedWeapons(ped, true);
                ClearPlayerWantedLevel(PlayerId());

                int limit = GetGameTimer() + 8000;
                while (!HasCollisionLoadedAroundEntity(ped) && GetGameTimer() < limit)
                {
                    RequestCollisionAtCoord(x, y, z);
                    await Delay(50);
                }
                if (id != _spawnId) return;
                PutOnGround(ped, x, y, z);

                SetPedMaxHealth(ped, 200);
                SetEntityHealth(ped, 200);
                SetPedArmour(ped, 0);
                SetPlayerHealthRechargeMultiplier(PlayerId(), 0f);
                NetworkSetFriendlyFireOption(true);
                SetCanAttackFriendly(ped, true, false);
                ClearPedBloodDamage(ped);
                SetPlayerInvincible(PlayerId(), protectMs > 0);
                _protectUntil = protectMs > 0 ? GetGameTimer() + protectMs : 0;
                if (GetGameTimer() >= _frozenUntil) FreezeEntityPosition(ped, false);

                ShutdownLoadingScreen();
                ShutdownLoadingScreenNui();
                DoScreenFadeIn(250);
                _playing = true;
                TriggerEvent("ench_core:client:spawned"); // locale: la NUI toglie la schermata di morte
                TriggerServerEvent(Ev.Spawned);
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
            int id = _spawnId, ped = PlayerPedId();
            if (ground) StopNoclip(true);
            try
            {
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
                int limit = GetGameTimer() + 5000;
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
            if (amount <= 0) ClearPedBloodDamage(ped);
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
        }

        /// <summary>Arresto/rilascio (M4): in cella il ped è ammanettato e bloccato, niente armi né fuga; al rilascio torna dove era.</summary>
        private void OnJail(bool jailed, float x, float y, float z, float h, int seconds, string reason)
        {
            int ped = PlayerPedId();
            _jailed = jailed;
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
                FreezeEntityPosition(ped, false);
                SetPlayerInvincible(PlayerId(), false);
                SetEntityCoordsNoOffset(ped, x, y, z, false, false, false);
            }
        }

        // ================================================================== ogni frame: solo il minimo
        private Task FrameTick()
        {
            if (_noclip) NoclipFrame();
            foreach (int id in HiddenHud) HideHudComponentThisFrame(id);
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
        private async Task WatchTick()
        {
            await Delay(100);
            int ped = PlayerPedId();
            int now = GetGameTimer();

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
            TriggerServerEvent(Ev.Died, killerId, GetPedCauseOfDeath(ped));
        }
    }
}
