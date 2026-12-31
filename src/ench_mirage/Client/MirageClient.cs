using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>
    /// Cambio delle moto di Moto Sprint, e solo li': automatico o manuale con frizione. I conti sono in Gearbox e BikeBrakes, i valori di ogni moto in data/mirage.txt.
    /// In manuale il gioco vede una marcia sola, con il rapporto di quella scelta: cosi' non cambia mai da solo.
    /// </summary>
    public sealed class MirageClient : BaseScript
    {
        private const string Kvp = "mirage_manuale", KvpNoClutch = "mirage_senza_frizione", Sprint = "moto";
        private const int PadHoldMs = 400; // sul pad automatico/manuale vuole B tenuto: un tocco per sbaglio mentre si cambia non fa niente
        private readonly Dictionary<int, GearSetup> _sets; // modello -> valori
        private GearSetup _set;                            // quelli della moto guidata
        private Gearbox _box;
        private readonly AutoClutch _auto = new AutoClutch();
        private BikeBrakes _brakes;
        private bool _manual = GetResourceKvpInt(Kvp) == 1, _noClutch = GetResourceKvpInt(KvpNoClutch) == 1, _clutchKey, _told, _sprint, _held, _off, _pedals;
        private float _clutch, _lever, _trigger, _front, _rear, _frontKey, _rearKey, _frontMax, _rearMax; // leva della frizione, parte del tasto, parte di LT; freno davanti e dietro
        private readonly RightStick _right = new RightStick();
        private StickPedals _stick => _right.Pedals;
        private int _keysAt, _warnAt, _bike, _sent = -1, _hud = GearSetup.HudOff, _sentAt;
        private readonly PadButton _padUp = new PadButton(PadButton.RB), _padDown = new PadButton(PadButton.LB), _padMode = new PadButton(PadButton.B, PadHoldMs);
        // prova su strada: scritta nel log del client quando si scende
        private float _best;
        private int _from, _t100, _t200, _t300, _fullFrom, _full;

        private readonly DashPage _dash; // cruscotto (html/): si vede solo in sella

        public MirageClient()
        {
            _sets = GearSetup.All(LoadResourceFile(GetCurrentResourceName(), "data/mirage.txt")).GroupBy(s => GetHashKey(s.Model)).ToDictionary(g => g.Key, g => g.First());
            Use(_sets.Values.First());
            Bind("ench_marcia_su", L.T("NEXO Moto: marcia su"), "UP", () => Change(1));
            Bind("ench_marcia_giu", L.T("NEXO Moto: marcia giù"), "DOWN", () => Change(-1));
            Bind("ench_cambio", L.T("NEXO Moto: cambio automatico o manuale"), "U", Toggle);
            Bind("ench_moto_senza_frizione", L.T("NEXO Moto: togli o rimetti la frizione"), "O", () => { if (Free) SetNoClutch(!_noClutch); });
            On.Event(EventHandlers, "ench_nui:client:ready", a => PushGears());
            On.Event(EventHandlers, "ench_nui:client:mod:cambiomoto", a =>
            {
                string what = a.Str(0);
                if (what == "leggi") PushGears();
                else if (!_sprint) return;
                else if (what == "manuale") SetManual(!_manual);
                else if (what == "frizione") SetNoClutch(!_noClutch);
            });
            RegisterCommand("+ench_frizione", new Action<int, List<object>, string>((s, a, r) => _clutchKey = true), false);
            RegisterCommand("-ench_frizione", new Action<int, List<object>, string>((s, a, r) => _clutchKey = false), false);
            RegisterKeyMapping("+ench_frizione", L.T("NEXO Moto: frizione (tieni premuto)"), "keyboard", "X");
            On.Event(EventHandlers, "onClientResourceStop", a => { if (a.Str(0) == GetCurrentResourceName()) Leave(); });
            _dash = new DashPage("moto", "cruscotto", EventHandlers);
            Tick += Watch;
        }

        private void Use(GearSetup set)
        {
            _set = set;
            _set.NoClutch = _noClutch;
            _box = new Gearbox(set);
            _brakes = new BikeBrakes(set);
        }

        private static void Bind(string command, string label, string key, Action run)
        {
            RegisterCommand(command, new Action<int, List<object>, string>((s, a, r) => On.Try(command, run)), false);
            RegisterKeyMapping(command, label, "keyboard", key);
        }

        // ------------------------------------------------------------------ comandi
        private bool Free => _bike != 0 && !IsPauseMenuActive() && !IsNuiFocused();

        private void Change(int step)
        {
            if (!Free || !_manual) return;
            if (!_box.Shift(step, _noClutch ? 0 : _clutch, Kmh()))
            {
                bool grind = _set.NeedClutch && !_noClutch && _clutch < Gearbox.ClutchIn && _box.Gear + step >= 0 && _box.Gear + step <= _set.Gears;
                float health = GetVehicleEngineHealth(_bike);
                if (grind && !_box.Stalled && health > 850) SetVehicleEngineHealth(_bike, Math.Max(850, health - _set.Grind));
                if (grind && GetGameTimer() > _warnAt) { _warnAt = GetGameTimer() + 4000; Say(L.T("Tira la frizione per cambiare marcia")); }
                PlaySoundFrontend(-1, "ERROR", "HUD_FRONTEND_DEFAULT_SOUNDSET", true);
                return;
            }
            PlaySoundFrontend(-1, "NAV_UP_DOWN", "HUD_FRONTEND_DEFAULT_SOUNDSET", true);
            Apply();
        }

        private void Toggle()
        {
            if (Free) SetManual(!_manual);
        }

        /// <summary>Dal tasto, dal pad, dal menu F6 o dalla guida F1.</summary>
        private void SetManual(bool on)
        {
            _manual = on;
            SetResourceKvpInt(Kvp, on ? 1 : 0);
            Changed();
        }

        /// <summary>Togliere la frizione ha senso solo cambiando a mano: accende anche il manuale.</summary>
        private void SetNoClutch(bool off)
        {
            _noClutch = _set.NoClutch = off;
            SetResourceKvpInt(KvpNoClutch, off ? 1 : 0);
            if (off && !_manual) { _manual = true; SetResourceKvpInt(Kvp, 1); }
            Changed();
        }

        private void Changed()
        {
            PushGears();
            if (_bike == 0) return;
            ResetGears();
            Engine(true);
            Apply();
            Hint();
        }

        /// <summary>Stato dei pulsanti nel menu F6 e nella guida F1.</summary>
        private void PushGears() => TriggerEvent(Ev.CPush, Json.Obj("action", "gearbox", "id", "moto", "manual", _manual, "clutch", !_noClutch));

        /// <summary>Da fermi si parte in folle; senza frizione direttamente in prima, cosi' al via basta il gas.</summary>
        private void ResetGears()
        {
            _box.Reset(Kmh());
            _auto.Reset();
            if (_noClutch && _box.Gear == 0) _box.Shift(1, 1, 0);
        }

        /// <summary>
        /// Controller in manuale: LT frizione (tolta la frizione, LT frena con tutte e due le ruote), levetta destra giù freno dietro e su freno davanti, tutti con la pressione vera; LB marcia giù,
        /// RB marcia su, B tenuto automatico o manuale. Da tastiera S e' il freno dietro e SPAZIO quello davanti.
        /// Dentro un menu i pulsanti non contano e i pedali restano com'erano.
        /// </summary>
        private void Pad(float dt)
        {
            bool free = Free;
            _lever = GearSetup.Clamp(_lever + (_clutchKey ? 9f : -3.5f) * dt, 0, 1); // il tasto non ha pressione: la leva torna in un terzo di secondo
            if (!IsUsingKeyboard(0)) _keysAt = GetGameTimer(); // un tocco al mouse non deve far scattare la frizione tenuta sul controller
            _pedals = _manual && GetGameTimer() - _keysAt < 400;
            if (!_pedals) { _stick.Release(); _trigger = 0; }
            else
            {
                DisableControlAction(0, 72, true); // LT per il gioco e' il freno: qui e' la frizione
                DisableControlAction(0, 76, true); // RB per il gioco e' il freno a mano: qui e' la marcia su
                if (free)
                {
                    _trigger = Math.Max(GetControlNormal(0, 72), GetDisabledControlNormal(0, 72));
                    if (!IsControlPressed(0, 19) && !IsDisabledControlPressed(0, 19)) // freccia giù tenuta: la levetta e' della ruota dei menu
                        _right.Read();
                }
                if (_stick.Pedals) { DisableControlAction(0, 1, true); DisableControlAction(0, 2, true); }
            }
            _clutch = Math.Max(_lever, _noClutch ? 0 : _trigger);
            if (_manual)
            {
                // I due freni li calcola BikeBrakes: quelli del gioco agirebbero su tutte e due le ruote.
                bool s = !_pedals && free && (IsControlPressed(0, 72) || IsDisabledControlPressed(0, 72)), space = !_pedals && free && (IsControlPressed(0, 76) || IsDisabledControlPressed(0, 76));
                DisableControlAction(0, 72, true);
                DisableControlAction(0, 76, true);
                _rearKey = Key(_rearKey, s, dt, 0.85f); // un tasto non ha pressione: sale in un terzo di secondo e non arriva a bloccare la ruota
                _frontKey = Key(_frontKey, space, dt, 0.9f);
                // Senza frizione LT, o il pedale del volante, frena con tutte e due le ruote e si ferma prima di bloccarle. In folle da fermi solo dietro: cammina indietro.
                float both = _noClutch ? _trigger : 0;
                _rear = Math.Max(Math.Max(_rearKey, _stick.Brake), both * 0.6f);
                _front = Math.Max(Math.Max(_frontKey, _stick.HandBrake), _box.Gear == 0 ? 0 : both * 0.87f);
            }
            else _rear = _front = _rearKey = _frontKey = 0;
            if (_padUp.Step(free)) Change(1);
            if (_padDown.Step(free)) Change(-1);
            if (_padMode.Step(free)) Toggle();
        }

        private static float Key(float v, bool down, float dt, float max) => GearSetup.Clamp(v + (down ? 3f : -8f) * dt, 0, max);

        private void Hint()
        {
            bool pad = !IsUsingKeyboard(0);
            Say(_manual && _noClutch
                ? pad ? L.T("Cambio manuale senza frizione: RB marcia su, LB marcia giù, LT frena. Tieni B per tornare automatico")
                    : L.T("Cambio manuale senza frizione: FRECCIA SU e GIÙ le marce, O rimette la frizione")
                : _manual
                ? pad ? L.T("Cambio manuale: LT la frizione, LB marcia giù, RB marcia su, levetta destra giù il freno dietro e su quello davanti. Tieni B per tornare automatico")
                    : L.T("Cambio manuale: FRECCIA SU e GIÙ le marce, X la frizione, S il freno dietro, SPAZIO quello davanti, U torna automatico")
                : pad ? L.T("Cambio automatico: tieni premuto B per il manuale con la frizione")
                    : L.T("Cambio automatico: premi U per il manuale con la frizione"));
        }

        private static void Say(string text) => TriggerEvent(Ev.CPush, Json.Obj("action", "notify", "kind", "info", "text", text));

        // ------------------------------------------------------------------ moto guidata
        private float Kmh() => GetEntitySpeed(_bike) * 3.6f;

        private async Task Watch()
        {
            await Delay(300);
            On.Try("mirage", () =>
            {
                bool sprint = (GetStateBagValue("player:" + GetPlayerServerId(PlayerId()), Ev.BagMode) as object as string) == Sprint;
                if (sprint != _sprint) { _sprint = sprint; _told = false; } // a ogni ingresso si ricordano i tasti
                int ped = PlayerPedId(), veh = sprint ? GetVehiclePedIsIn(ped, false) : 0;
                if (veh != 0 && (!_sets.ContainsKey(GetEntityModel(veh)) || GetPedInVehicleSeat(veh, -1) != ped || IsEntityDead(ped))) veh = 0;
                if (veh != _bike)
                {
                    Leave();
                    if (veh != 0) Enter(veh);
                }
                if (sprint) Others();
                if (_bike != 0) { Apply(); Share(); }
            });
        }

        private void Enter(int veh)
        {
            _bike = veh;
            Use(_sets[GetEntityModel(veh)]);
            _sent = -1;
            _best = 0; _fullFrom = _full = 0; _from = _t100 = _t200 = _t300 = 0;
            ResetGears();
            Apply();
            Tick += Frame;
            if (!_told) { _told = true; Hint(); }
        }

        private void Leave()
        {
            if (_bike == 0) return;
            Tick -= Frame;
            Engine(true);
            Hold(false);
            if (DoesEntityExist(_bike)) Natural(_bike, _set);
            if (_sent > 0) TriggerServerEvent(GearSetup.SGear, NetworkGetNetworkIdFromEntity(_bike), 0);
            if (_manual) Debug.WriteLine(string.Format(System.Globalization.CultureInfo.InvariantCulture, "[ench_mirage] levetta destra: menu {0:0.00}, script {1:0.00}, visuale {2:0.00}; freno piu' forte davanti {3:0.00}, dietro {4:0.00}", _right.Seen[0], _right.Seen[1], _right.Seen[2], _frontMax, _rearMax));
            _right.Seen[0] = _right.Seen[1] = _right.Seen[2] = _frontMax = _rearMax = 0;
            if (_best > 60) Debug.WriteLine(string.Format(System.Globalization.CultureInfo.InvariantCulture, "[ench_mirage] " + _set.Id + ": massima {0:0} km/h; 0-100 {1:0.0} s, 0-200 {2:0.0} s, 0-300 {3:0.0} s (0 = non raggiunta), cambio {4}, gas pieno di seguito {5:0.0} s",
                _best, _t100 / 1000f, _t200 / 1000f, _t300 / 1000f, !_manual ? "automatico" : _noClutch ? "manuale senza frizione" : "manuale", _full / 1000f));
            _bike = 0;
            _clutchKey = false;
            _clutch = _lever = _trigger = _front = _rear = _frontKey = _rearKey = 0;
            _pedals = false;
            _stick.Release();
            Hud(GearSetup.HudOff);
            _dash.Show(false);
        }

        /// <summary>Manda i valori alla pagina del cruscotto, al massimo 30 volte al secondo e solo se sono cambiati.</summary>
        private void Dash(float kmh, float gas, bool back)
        {
            _dash.Show(true);
            if (!_dash.Due()) return;
            int gear = _manual ? (_box.Gear == 0 ? GearSetup.HudNeutral : _box.Gear) : back ? 0 : Math.Max(1, GetVehicleCurrentGear(_bike));
            string json = Json.Obj("action", "moto", "show", true, "max", (int)_set.MaxRpm,
                "rpm", _manual ? _set.Tacho(_box.Engine) : _set.TachoGame(GetVehicleCurrentRpm(_bike)),
                "speed", (int)Math.Round(kmh), "gear", gear, "manual", _manual, "stalled", _manual && _box.Stalled,
                "clutch", Math.Round(_manual ? _noClutch ? _auto.Lever : _clutch : 0, 2), "front", Math.Round(_manual ? _front : Math.Max(0, GetControlNormal(0, 72)), 2), "rear", Math.Round(_manual ? _rear : Math.Max(GetControlNormal(0, 72), GetControlNormal(0, 76)), 2),
                "locked", _manual && _brakes.Lock, "gas", Math.Round(gas, 2),
                "steer", Math.Round(-GetControlNormal(0, 59) * 20, 1));
            _dash.Send(json);
        }

        /// <summary>Tutti i rapporti veri: cambia il gioco.</summary>
        private static void Natural(int veh, GearSetup set)
        {
            for (int g = 1; g <= set.Gears; g++) SetVehicleGearRatio(veh, g, set.Ratio(g));
            if (GetVehicleHighGear(veh) != set.Gears) SetVehicleHighGear(veh, set.Gears);
        }

        /// <summary>Un rapporto solo, quello della marcia scelta.</summary>
        private static void Fixed(int veh, GearSetup set, int gear)
        {
            SetVehicleGearRatio(veh, 1, set.Ratio(gear));
            if (GetVehicleHighGear(veh) != 1) SetVehicleHighGear(veh, 1);
            if (GetVehicleCurrentGear(veh) > 1) { SetVehicleCurrentGear(veh, 1); SetVehicleNextGear(veh, 1); }
        }

        private void Apply()
        {
            if (_bike == 0) return;
            // Rapporto sempre dell'ultima marcia: tiro e limitatore di ogni marcia li calcola Gearbox, il gioco da solo non fermava la prima.
            if (_manual) Fixed(_bike, _set, _set.Gears); else Natural(_bike, _set);
        }

        private Task Frame()
        {
            On.Try("mirage", () =>
            {
                int veh = _bike;
                if (veh == 0 || !DoesEntityExist(veh)) return;
                float dt = Math.Min(0.05f, GetFrameTime());
                Pad(dt);
                float kmh = Kmh(), pitch = GetEntityPitch(veh);
                float gas = GetControlNormal(0, 71), stop = _manual ? Math.Max(_front, _rear) : GetControlNormal(0, 72), ahead = GetEntitySpeedVector(veh, true).Y;
                bool brake = stop > 0.1f, ground = IsVehicleOnAllWheels(veh) || !IsEntityInAir(veh);
                bool back = ahead < -0.5f;
                if (!IsUsingKeyboard(0)) DisableControlAction(0, 80, true); // B: telecamera da film, qui e' del cambio
                if (_manual)
                {
                    DisableControlAction(0, 73, true);  // X: abbassarsi
                    DisableControlAction(0, 27, true);  // freccia su: telefono di GTA
                    if (!IsInputDisabled(2))            // controller: i tre pulsanti sono del cambio
                    {
                        DisableControlAction(0, 68, true); DisableControlAction(0, 69, true); DisableControlAction(0, 70, true);
                        DisableControlAction(0, 99, true); DisableControlAction(0, 100, true);
                    }
                    float roll = back ? 0 : kmh, clutch = !_noClutch ? _clutch
                        : Math.Max(_lever, _auto.Step(dt, _box.Engine, _box.Gear == 0 ? 0 : roll / _set.Speeds[_box.Gear - 1], IsEntityPositionFrozen(veh)));
                    int was = _box.Gear;
                    _box.Step(dt, roll, gas, clutch, brake, pitch, ground);
                    if (_noClutch && was > 0 && _box.Gear == 0) ResetGears(); // rimessa in pista di colpo: Gearbox torna in folle, qui si riparte in prima
                    Engine(!_box.Stalled || _box.Cranking);
                    if (_box.Power <= 0) SetVehicleClutch(veh, 0f);
                    SetVehicleCurrentRpm(veh, _box.Rpm);
                    float push = _box.Push;
                    // Due freni, uno per ruota. Da fermi in folle quello dietro fa camminare indietro la moto, e li' lavora il gioco.
                    bool walk = _box.Gear == 0 && ahead < 0.8f && _rear > 0 && _front <= 0.1f;
                    _brakes.Step(dt, kmh, pitch, IsVehicleOnAllWheels(veh), ground, GetEntityRoll(veh), _front, walk ? 0 : _rear);
                    if (walk) { EnableControlAction(0, 72, true); SetControlNormal(0, 72, _rear); }
                    if (stop > 0.02f) SetVehicleBrakeLights(veh, true);
                    if (_brakes.Slow > 0)
                    {
                        push -= Math.Sign(ahead) * _brakes.Slow;
                        _frontMax = Math.Max(_frontMax, _front);
                        _rearMax = Math.Max(_rearMax, _rear);
                    }
                    if (push != 0) Thrust.Along(veh, push, dt, ahead);
                    // Quasi fermi un freno qualsiasi tiene la moto; in corsa il freno a mano del gioco blocca solo la ruota dietro.
                    Hold(_brakes.Lock || !walk && brake && Math.Abs(ahead) < 0.8f);
                    if (_box.Lift > 0) Lift(veh, _noClutch ? _box.Lift * 0.5f : _box.Lift, 0.7f); // alla partenza la frizione automatica non deve impennare come chi la lascia di colpo
                    if (_brakes.Dive > 0) Lift(veh, _brakes.Dive, -0.7f);
                    if (_brakes.Settle > 0) Lift(veh, -_brakes.Settle, 0.7f);
                }
                else
                {
                    Engine(true);
                    Hold(false);
                    _box.Auto(dt, kmh, gas, brake, pitch, ground);
                }
                // In retromarcia, o frenando, la spinta la decide il gioco; con la frizione tirata non ne arriva mai.
                if (_manual ? !(back || _box.Gear == 0 && brake) : !back && !brake) SetVehicleCheatPowerIncrease(veh, _box.Power);
                Hud(!_manual ? GearSetup.HudOff : _box.Gear == 0 ? GearSetup.HudNeutral : back && GetVehicleCurrentGear(veh) == 0 ? 0 : _box.Gear);
                if (_manual && _set.Bars && !IsPauseMenuActive()) Bars(gas);
                Dash(kmh, gas, back);
                Clock(kmh);
                Full(gas > 0.9f && !brake);
            });
            return Task.FromResult(0);
        }

        /// <summary>Spinta verticale (m/s2) davanti (at positivo) o dietro: alza o abbassa una ruota.</summary>
        private static void Lift(int veh, float up, float at) => ApplyForceToEntity(veh, 0, 0f, 0f, up, 0f, at, 0f, 0, true, true, true, false, true);

        /// <summary>Accende o spegne davvero il motore, e lo dice quando si spegne.</summary>
        private void Engine(bool on)
        {
            if (on != _off) { if (!on && GetIsVehicleEngineRunning(_bike)) SetVehicleEngineOn(_bike, false, true, true); return; }
            _off = !on;
            if (!DoesEntityExist(_bike)) return;
            SetVehicleEngineOn(_bike, on, !on, !on);
            if (!on) Say(L.T("Motore spento: tira la frizione e dai gas per riaccenderlo"));
        }

        private void Hold(bool on)
        {
            if (on == _held) return;
            _held = on;
            if (DoesEntityExist(_bike)) SetVehicleHandbrake(_bike, on);
        }

        /// <summary>Quattro colonnine a destra: quanto sono premuti frizione, freno davanti, freno dietro e gas.</summary>
        private void Bars(float gas)
        {
            Bar(0, "F", _clutch, 34, 211, 238);
            Bar(1, "A", _front, 250, 204, 21);
            Bar(2, "P", _rear, 248, 113, 113);
            Bar(3, "G", gas, 74, 222, 128);
        }

        private static void Bar(int i, string name, float v, int r, int g, int b)
        {
            const float W = 0.007f, H = 0.11f, Bottom = 0.66f;
            float x = 0.945f + i * 0.0125f, h = H * GearSetup.Clamp(v, 0, 1);
            DrawRect(x, Bottom - H / 2, W, H, 0, 0, 0, 140);
            if (h > 0.001f) DrawRect(x, Bottom - h / 2, W, h, r, g, b, 230);
            SetTextFont(4);
            SetTextScale(0f, 0.3f);
            SetTextColour(255, 255, 255, 220);
            SetTextCentre(true);
            BeginTextCommandDisplayText("STRING");
            AddTextComponentSubstringPlayerName(name);
            EndTextCommandDisplayText(x, Bottom + 0.003f);
        }

        private void Hud(int gear)
        {
            if (gear == _hud) return;
            _hud = gear;
            TriggerEvent(GearSetup.CHud, gear);
        }

        /// <summary>Il gas pieno piu' lungo: dice se la strada bastava per arrivare alla massima.</summary>
        private void Full(bool on)
        {
            if (!on) { _fullFrom = 0; return; }
            if (_fullFrom == 0) _fullFrom = GetGameTimer();
            _full = Math.Max(_full, GetGameTimer() - _fullFrom);
        }

        private void Clock(float kmh)
        {
            if (kmh > _best) _best = kmh;
            if (kmh < 2) { _from = GetGameTimer(); return; }
            if (_from == 0) return;
            int t = GetGameTimer() - _from;
            if (_t100 == 0 && kmh >= 100) _t100 = t;
            if (_t200 == 0 && kmh >= 200) _t200 = t;
            if (_t300 == 0 && kmh >= 299) _t300 = t;
        }

        // ------------------------------------------------------------------ gli altri
        private void Share()
        {
            int gear = _manual ? Math.Max(1, _box.Gear) : 0, now = GetGameTimer();
            if (gear == _sent || now - _sentAt < 250 || !NetworkGetEntityIsNetworked(_bike)) return;
            if (gear == 0 && _sent == -1) { _sent = 0; return; }
            _sent = gear;
            _sentAt = now;
            TriggerServerEvent(GearSetup.SGear, NetworkGetNetworkIdFromEntity(_bike), gear);
        }

        /// <summary>Le moto degli altri: stessi rapporti di chi le guida, cosi' il motore suona ai giri giusti.</summary>
        private void Others()
        {
            foreach (Vehicle v in World.GetAllVehicles())
            {
                int h = v.Handle;
                if (h == _bike || !_sets.TryGetValue(GetEntityModel(h), out var set)) continue;
                int gear = 0;
                if (NetworkGetEntityIsNetworked(h)) gear = (int)Conv.Long(GetStateBagValue("entity:" + NetworkGetNetworkIdFromEntity(h), GearSetup.Bag) as object);
                if (gear > 0 && gear <= set.Gears) Fixed(h, set, gear); else Natural(h, set);
            }
        }
    }
}
