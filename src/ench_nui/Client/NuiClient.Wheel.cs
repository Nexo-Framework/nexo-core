using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>
    /// Ruota delle armi di ENCH 2: nelle modalità PvP si tiene TAB, si punta col mouse e si lascia.
    /// Mostra solo le armi che si hanno addosso; se sono tante ogni spicchio e' un tipo e la rotella cambia arma. Niente focus della NUI: il gioco continua a leggere mouse e tasto.
    /// </summary>
    public sealed partial class NuiClient
    {
        private const int WheelKey = 37, LookX = 1, LookY = 2;
        private const float WheelDead = 0.16f, WheelSpeed = 4f;
        /// <summary>Camera, fuoco e cambio arma: fermi solo a ruota aperta.</summary>
        private static readonly int[] WheelBlocks = { LookX, LookY, 24, 257, 14, 15, 16, 17, 174, 175, 261, 262 };
        private const int WheelNext = 14, WheelPrev = 15, PadPrev = 174, PadNext = 175, WheelSingles = 14;

        private static readonly string[] WheelWeapons =
        {
            "WEAPON_KNIFE", "knife", "Coltello", "WEAPON_BAT", "knife", "Mazza", "WEAPON_MACHETE", "knife", "Machete", "WEAPON_TAIKO_HAMMER", "hammer", "Martello Taiko",
            "WEAPON_PISTOL", "pistol", "Pistola", "WEAPON_COMBATPISTOL", "pistol", "Pistola da combattimento", "WEAPON_APPISTOL", "pistol", "Pistola AP",
            "WEAPON_HEAVYPISTOL", "pistol", "Pistola pesante", "WEAPON_PISTOL50", "pistol", "Pistola .50", "WEAPON_REVOLVER", "pistol", "Revolver",
            "WEAPON_MICROSMG", "smg", "Micro SMG", "WEAPON_SMG", "smg", "SMG", "WEAPON_ASSAULTSMG", "smg", "SMG d'assalto",
            "WEAPON_PUMPSHOTGUN", "shotgun", "Fucile a pompa", "WEAPON_SAWNOFFSHOTGUN", "shotgun", "Death Eater", "WEAPON_ASSAULTRIFLE", "rifle", "Fucile d'assalto", "WEAPON_CARBINERIFLE", "rifle", "Carabina",
            "WEAPON_ADVANCEDRIFLE", "rifle", "Fucile avanzato", "WEAPON_SPECIALCARBINE", "rifle", "Carabina speciale", "WEAPON_BULLPUPRIFLE", "rifle", "Bullpup",
            "WEAPON_COMBATMG", "rifle", "Mitragliatrice pesante", "WEAPON_MARKSMANRIFLE", "sniper", "Fucile da tiratore", "WEAPON_SNIPERRIFLE", "sniper", "Fucile di precisione", "WEAPON_HEAVYSNIPER", "sniper", "Fucile pesante",
        };

        private sealed class WheelGun { public uint Hash; public string Type, Label; }
        private readonly List<uint> _wheel = new List<uint>();
        /// <summary>Solo con tante armi: una lista per spicchio.</summary>
        private readonly List<List<WheelGun>> _wheelTypes = new List<List<WheelGun>>();
        /// <summary>Ultima arma guardata di ogni tipo: riaprendo la ruota e' ancora quella.</summary>
        private readonly Dictionary<string, uint> _wheelLast = new Dictionary<string, uint>();
        private bool _wheelOpen, _wheelWait;
        private int _wheelAt = -1;
        private float _wheelX, _wheelY;

        private void AddWheel() => Tick += WheelTick;

        /// <summary>Dove TAB non serve all'inventario e le armi le dà la modalità.</summary>
        private bool WheelAllowed => _spawned && _hub.Count == 0 && _menu == null && !BagAllowed && !ForeignBag && !Ev.IsLife(_mode) && !IsPauseMenuActive() && !IsNuiFocused() && !IsEntityDead(PlayerPedId());

        private Task WheelTick()
        {
            if (!_wheelOpen && Ev.IsLife(_mode)) return Delay(250);
            DisableControlAction(0, WheelKey, true);
            bool held = IsDisabledControlPressed(0, WheelKey);
            if (!held) _wheelWait = false;
            if (!_wheelOpen) { if (held && !_wheelWait && WheelAllowed) OpenWheel(); return Task.FromResult(0); }
            if (!WheelAllowed) { CloseWheel(false); _wheelWait = true; return Task.FromResult(0); }

            foreach (int c in WheelBlocks) DisableControlAction(0, c, true);
            AimWheel();
            int at = _wheelX * _wheelX + _wheelY * _wheelY < WheelDead * WheelDead ? -1 : Slice(_wheelX, _wheelY, _wheel.Count);
            if (at != _wheelAt) { _wheelAt = at; SendNuiMessage(Json.Obj("action", "wheelAt", "at", at)); }
            if (_wheelTypes.Count > 0) TurnWheel();
            if (!held) CloseWheel(true);
            return Task.FromResult(0);
        }

        /// <summary>Il mouse sposta il punto; la levetta dà già una direzione, e tornando al centro resta l'ultima.</summary>
        private void AimWheel()
        {
            float x = GetDisabledControlNormal(0, LookX), y = GetDisabledControlNormal(0, LookY);
            if (_padOn)
            {
                if (x * x + y * y > 0.25f) { _wheelX = x; _wheelY = y; }
                return;
            }
            _wheelX += x * WheelSpeed;
            _wheelY += y * WheelSpeed;
            float far = (float)Math.Sqrt(_wheelX * _wheelX + _wheelY * _wheelY);
            if (far > 1f) { _wheelX /= far; _wheelY /= far; }
        }

        /// <summary>Spicchio puntato: 0 in alto, poi in senso orario.</summary>
        private static int Slice(double x, double y, int count)
        {
            double step = 2 * Math.PI / count, angle = Math.Atan2(y, x) + Math.PI / 2 + step / 2;
            if (angle < 0) angle += 2 * Math.PI;
            return (int)(angle / step) % count;
        }

        private void OpenWheel()
        {
            int ped = PlayerPedId();
            var guns = new List<WheelGun>();
            _wheel.Clear();
            _wheelTypes.Clear();
            void Add(string name, string icon, string label, string type = null)
            {
                uint hash = (uint)GetHashKey(name);
                if (_wheel.Contains(hash) || !HasPedGotWeapon(ped, hash, false)) return;
                _wheel.Add(hash);
                guns.Add(new WheelGun { Hash = hash, Type = type ?? icon, Label = label });
            }
            // Prima le armi dei moduli, col loro nome; poi quelle di GTA.
            foreach (string[] w in WeaponList.Parse(GetConvar(WeaponList.Convar, ""))) Add(w[0], w[1], w[2], GunBook.All.FirstOrDefault(g => g.Name == w[0])?.Type);
            for (int i = 0; i < WheelWeapons.Length; i += 3) Add(WheelWeapons[i], WheelWeapons[i + 1], L.T(WheelWeapons[i + 2]), GunBook.All.FirstOrDefault(g => g.Name == WheelWeapons[i])?.Type);
            foreach (GunBook.Gun g in GunBook.All) Add(g.Name, g.Type, L.T(g.Label));
            if (_wheel.Count < 2) { _wheelWait = true; return; } // con un'arma sola non c'e' niente da scegliere
            _wheelOpen = true;
            _wheelAt = -1;
            _wheelX = _wheelY = 0f;
            if (guns.Count <= WheelSingles)
            {
                SendNuiMessage(Json.Obj("action", "wheel", "items", Json.Arr(guns.Select(g => Json.Obj("icon", g.Type, "label", g.Label, "ammo", WheelAmmo(ped, g.Hash))))));
                return;
            }
            foreach (string type in GunBook.Types)
            {
                var list = guns.Where(g => g.Type == type).ToList();
                if (list.Count > 0) _wheelTypes.Add(list);
            }
            _wheel.Clear();
            uint now = (uint)GetSelectedPedWeapon(ped);
            foreach (var list in _wheelTypes)
            {
                WheelGun held = list.FirstOrDefault(g => g.Hash == now);
                if (held != null) _wheelLast[held.Type] = now;
                _wheel.Add(_wheelLast.TryGetValue(list[0].Type, out uint last) && list.Any(g => g.Hash == last) ? last : list[0].Hash);
            }
            SendWheelTypes();
        }

        private static int WheelAmmo(int ped, uint hash) => GetWeaponClipSize(hash) > 1 ? GetAmmoInPedWeapon(ped, hash) : -1;

        private void SendWheelTypes()
        {
            int ped = PlayerPedId();
            SendNuiMessage(Json.Obj("action", "wheel", "items", Json.Arr(_wheelTypes.Select((list, i) =>
            {
                int k = list.FindIndex(g => g.Hash == _wheel[i]);
                return Json.Obj("icon", list[k].Type, "label", list[k].Label, "ammo", WheelAmmo(ped, _wheel[i]), "type", GunBook.TypeLabel(list[k].Type), "n", k + 1, "of", list.Count);
            }))));
            if (_wheelAt >= 0) SendNuiMessage(Json.Obj("action", "wheelAt", "at", _wheelAt));
        }

        /// <summary>Rotella (o frecce del pad): un'altra arma dello stesso tipo.</summary>
        private void TurnWheel()
        {
            if (_wheelAt < 0 || _wheelAt >= _wheelTypes.Count) return;
            bool next = IsDisabledControlJustPressed(0, WheelNext) || _padOn && IsDisabledControlJustPressed(0, PadNext);
            bool back = IsDisabledControlJustPressed(0, WheelPrev) || _padOn && IsDisabledControlJustPressed(0, PadPrev);
            if (next == back) return;
            var list = _wheelTypes[_wheelAt];
            int k = (list.FindIndex(g => g.Hash == _wheel[_wheelAt]) + (next ? 1 : list.Count - 1)) % list.Count;
            _wheel[_wheelAt] = _wheelLast[list[k].Type] = list[k].Hash;
            SendWheelTypes();
        }

        private void CloseWheel(bool take)
        {
            _wheelOpen = false;
            SendNuiMessage(Json.Obj("action", "wheel", "items", Json.Arr(Enumerable.Empty<string>())));
            if (take && _wheelAt >= 0 && _wheelAt < _wheel.Count) SetCurrentPedWeapon(PlayerPedId(), _wheel[_wheelAt], true);
        }
    }
}
