using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>
    /// Mirino di ENCH 2 (/mirino): lo disegna la NUI con le scelte del giocatore, che restano nel suo FiveM.
    /// Qui si dice solo se si mira, quanto si allarga e se sotto c'e' qualcuno. Spento, resta quello di GTA; ma GTA lo toglie
    /// quando la visuale e' di uno script (sporgenza): li' la pagina ne disegna uno semplice, al centro.
    /// </summary>
    public sealed partial class NuiClient
    {
        private const int AimControl = 25, FireControl = 24, Reticle = 14;
        /// <summary>Armi da fuoco e da lancio (IsPedArmed) e "sta puntando l'arma" (GetPedConfigFlag).</summary>
        private const int Guns = 6, FlagAimingGun = 78;
        /// <summary>Dopo un colpo dal fianco il mirino resta almeno questo tempo, e al massimo l'altro se GTA tiene ancora l'arma alzata (ms).</summary>
        private const int HipMin = 900, HipMax = 4000;
        private static readonly int Unarmed = GetHashKey("WEAPON_UNARMED");
        /// <summary>Fucili con un'ottica: li' il reticolo si sceglie a parte.</summary>
        private static readonly HashSet<int> Snipers = new HashSet<int> { GetHashKey("WEAPON_SNIPERRIFLE"), GetHashKey("WEAPON_HEAVYSNIPER"), GetHashKey("WEAPON_HEAVYSNIPER_MK2"), GetHashKey("WEAPON_MARKSMANRIFLE"), GetHashKey("WEAPON_MARKSMANRIFLE_MK2") };

        private bool _aimOn, _aimAlways, _aimCar = true, _aimFists, _aimScope, _aimEnemy, _sideCam, _aimOff;
        private float _bloom;
        private int _nextEnemyAt, _firedAt = -HipMax;
        private bool _enemy;
        private string _aimSent = "";
        private int _aimKey = -1;

        private void AddAim()
        {
            RegisterCommand("mirino", new Action<int, List<object>, string>((s, a, r) => { if (_spawned) SetMenu("mirino"); }), false);
            // Scelte lette dalla pagina: acceso, sempre visibile, anche in auto, anche a mani nude, ottica, colore sul nemico.
            On.Event(EventHandlers, "ench_nui:client:mod:mirino", a =>
            {
                string f = a.Str(1) ?? "";
                if (a.Str(0) != "prefs" || f.Length != 6) return;
                _aimOn = f[0] == '1'; _aimAlways = f[1] == '1'; _aimCar = f[2] == '1'; _aimFists = f[3] == '1'; _aimScope = f[4] == '1'; _aimEnemy = f[5] == '1';
                _aimSent = "";
            });
            // Un modulo mira con una sua telecamera in terza persona e i colpi vanno al centro dello schermo.
            On.Event(EventHandlers, "ench_nui:client:aimCam", a => _sideCam = a.Bool(0));
            // Un modulo spegne il mirino (regole del PvP): non lo disegna nemmeno la pagina. Resta l'ottica dei fucili.
            On.Event(EventHandlers, "ench_nui:client:aimOff", a => _aimOff = a.Bool(0));
            Tick += AimTick;
        }

        private Task AimTick()
        {
            bool side = _sideCam && GetRenderingCam() != -1;
            if (!_aimOn && !_aimScope && !side)
            {
                if (_aimSent != "") { _aimSent = ""; SendNuiMessage(Json.Obj("action", "aim", "show", false, "scope", false, "spread", 0, "enemy", false)); }
                return Delay(50);
            }
            int ped = PlayerPedId(), me = PlayerId(), weapon = GetSelectedPedWeapon(ped);
            bool armed = weapon != 0 && weapon != Unarmed;
            bool aiming = armed && (IsPlayerFreeAiming(me) || IsControlPressed(0, AimControl));
            uint carWeapon = 0;
            bool carGun = IsPedInAnyVehicle(ped, false) && GetCurrentPedVehicleWeapon(ped, ref carWeapon);
            bool scopeAim = aiming;
            aiming = aiming || (armed && !carGun && HipFire(ped));
            bool hidden = _menu != null || _wheelOpen || !_spawned || IsEntityDead(ped) || IsPauseMenuActive() || IsNuiFocused();
            bool sniper = Snipers.Contains(weapon), scoped = sniper && scopeAim && IsFirstPersonAimCamActive();
            bool scope = _aimScope && scoped && !hidden;
            bool show = !_aimOff && (_aimOn || (side && aiming)) && !hidden && (!scoped || side) && (armed || _aimFists) && (aiming || _aimAlways || (!armed && _aimFists)) && (_aimCar || aiming || !IsPedInAnyVehicle(ped, false));

            float dt = Math.Min(0.1f, GetFrameTime());
            _bloom = Math.Max(0f, _bloom - dt * 7f);
            if (show && armed && IsPedShooting(ped)) _bloom = Math.Min(4f, _bloom + dt * 22f);
            if (!show) _enemy = false;
            else if ((_aimEnemy || !_aimOn) && GetGameTimer() >= _nextEnemyAt)
            {
                _nextEnemyAt = GetGameTimer() + 80;
                int target = 0;
                _enemy = GetEntityPlayerIsFreeAimingAt(me, ref target) && target != 0 && IsEntityAPed(target) && !IsPedDeadOrDying(target, false);
            }
            // Con il mirino personale acceso quello di GTA non torna mai, nemmeno per un attimo. Restano suoi l'ottica dei fucili
            // (se non ha scelto un reticolo) e il puntatore delle armi montate sui veicoli.
            if (show || scope || (_aimOn && armed && !scoped && !carGun)) HideHudComponentThisFrame(Reticle);

            int spread = (int)Math.Round(_bloom * 1.5f), key = spread * 8 + (show ? 1 : 0) + (scope ? 2 : 0) + (_enemy ? 4 : 0);
            if (_aimSent != "" && key == _aimKey) return Task.FromResult(0); // uguale a prima: niente testo da comporre
            _aimKey = key;
            string json = Json.Obj("action", "aim", "show", show, "scope", scope, "spread", spread, "enemy", _enemy);
            _aimSent = json;
            SendNuiMessage(json);
            return Task.FromResult(0);
        }

        /// <summary>Spara senza mirare (solo il tasto sinistro), o ha appena sparato e tiene ancora l'arma alzata.</summary>
        private bool HipFire(int ped)
        {
            if (!IsPedArmed(ped, Guns)) return false;
            int now = GetGameTimer();
            if (IsControlPressed(0, FireControl) || IsPedShooting(ped)) _firedAt = now;
            int since = now - _firedAt;
            return since < HipMin || (since < HipMax && GetPedConfigFlag(ped, FlagAimingGun, true));
        }
    }
}
