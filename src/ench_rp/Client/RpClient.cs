using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>Negozi e depositi sulla mappa (tasto E), baule delle auto (tasto K). Attivo solo in Full RP e Semi RP.</summary>
    public sealed class RpClient : BaseScript
    {
        private const int ControlUse = 38; // E
        private const int DoorHood = 4, DoorBoot = 5;
        private sealed class Point { public Vector3 At; public string Label, Kind; }
        private readonly List<Point> _points = new List<Point>();
        private readonly List<int> _blips = new List<int>();
        private bool _on;
        private int _near = -1;

        public RpClient()
        {
            On.Event(EventHandlers, Ev.CMode, a => Set(Ev.IsRp(a.Str(0))));
            Target.Init(EventHandlers, id => { if (_on && id.StartsWith("rp:") && int.TryParse(id.Substring(3), out int i) && i >= 0 && i < _points.Count) Use(_points[i]); });
            On.Event(EventHandlers, Ev.CTrunk, a => Lid(a.Int(0), a.Bool(1)));
            RegisterCommand("ench_baule", new Action<int, List<object>, string>((s, a, r) => { if (_on) Trunk(); }), false);
            RegisterKeyMapping("ench_baule", L.T("NEXO: baule dell'auto vicina"), "keyboard", "K");
            On.Event(EventHandlers, "onClientResourceStop", a => { if (a.Str(0) == GetCurrentResourceName()) Set(false); });
            Set(Ev.IsRp(GetStateBagValue("player:" + GetPlayerServerId(PlayerId()), Ev.BagMode) as object as string)); // riavvio a partita in corso
        }

        private void Set(bool on)
        {
            if (on == _on) return;
            _on = on;
            foreach (int b in _blips) { int blip = b; RemoveBlip(ref blip); }
            _blips.Clear();
            _points.Clear();
            Target.Clear("rp:");
            _near = -1;
            if (!on) { Tick -= Look; Tick -= Draw; return; }

            Add(Ev.GlobalShops, L.T("Negozio"), 52, 2, "shop");
            Add(Ev.GlobalCloth, L.T("Abbigliamento"), 73, 4, "cloth");
            Add(Ev.GlobalArmories, L.T("Armeria"), 156, 1, "armory");
            // Con l'inventario di un altro script i depositi sono i suoi.
            if (!ForeignBag) Add(Ev.GlobalDeposits, L.T("Deposito"), 473, 3, "deposit");
            AddGarages();
            AddHouses();
            AddActivities();
            for (int i = 0; i < _points.Count; i++) Target.Set("rp:" + i, _points[i].At, _points[i].Label, L.T("Apri"));
            Tick += Look;
            Tick += Draw;
        }

        /// <summary>Punti delle attività (data/attivita.txt, pubblicati in ench_activity): id|tipo|nome|x,y,z;... Il tasto E apre il pannello Attività.</summary>
        private void AddActivities()
        {
            foreach (string t in (GetStateBagValue("global", Ev.GlobalActivity) as object as string ?? "").Split(';'))
            {
                var p = t.Split('|');
                if (p.Length < 4) continue;
                var pos = p[3].Split(',');
                var inv = System.Globalization.CultureInfo.InvariantCulture;
                if (pos.Length < 3
                    || !float.TryParse(pos[0], System.Globalization.NumberStyles.Float, inv, out float x)
                    || !float.TryParse(pos[1], System.Globalization.NumberStyles.Float, inv, out float y)
                    || !float.TryParse(pos[2], System.Globalization.NumberStyles.Float, inv, out float z)) continue;
                string kind = p[1];
                string label = (kind == "raccolta" ? L.T("Raccolta: ") : kind == "stazione" ? L.T("Stazione: ") : kind == "mercato" ? L.T("Mercato nero: ") : L.T("Attività: ")) + p[2];
                int color = kind == "raccolta" ? 2 : kind == "stazione" ? 5 : kind == "mercato" ? 1 : 4;
                var v = new Vector3(x, y, z);
                _points.Add(new Point { At = v, Label = label, Kind = "attivita" });
                int blip = AddBlipForCoord(x, y, z);
                SetBlipSprite(blip, 1);
                SetBlipColour(blip, color);
                SetBlipScale(blip, 0.8f);
                SetBlipAsShortRange(blip, true);
                BeginTextCommandSetBlipName("STRING");
                AddTextComponentSubstringPlayerName(label);
                EndTextCommandSetBlipName(blip);
                _blips.Add(blip);
            }
        }

        /// <summary>Porte delle case (data/case.txt, pubblicate in ench_houses): id|nome|x,y,z separati da ;. Il tasto E apre l'app Casa.</summary>
        private void AddHouses()
        {
            foreach (string t in (GetStateBagValue("global", Ev.GlobalHouses) as object as string ?? "").Split(';'))
            {
                var p = t.Split('|');
                if (p.Length < 3) continue;
                var pos = p[2].Split(',');
                var inv = System.Globalization.CultureInfo.InvariantCulture;
                if (pos.Length < 3
                    || !float.TryParse(pos[0], System.Globalization.NumberStyles.Float, inv, out float x)
                    || !float.TryParse(pos[1], System.Globalization.NumberStyles.Float, inv, out float y)
                    || !float.TryParse(pos[2], System.Globalization.NumberStyles.Float, inv, out float z)) continue;
                var v = new Vector3(x, y, z);
                _points.Add(new Point { At = v, Label = L.T("Casa: {0}", p[1]), Kind = "casa" });
                int blip = AddBlipForCoord(x, y, z);
                SetBlipSprite(blip, 40);
                SetBlipColour(blip, 2);
                SetBlipScale(blip, 0.8f);
                SetBlipAsShortRange(blip, true);
                BeginTextCommandSetBlipName("STRING");
                AddTextComponentSubstringPlayerName(L.T("Casa: {0}", p[1]));
                EndTextCommandSetBlipName(blip);
                _blips.Add(blip);
            }
        }

        /// <summary>Punti sulla mappa di garage, sequestri e concessionari (data/garage.txt, pubblicati in ench_garages).</summary>
        private void AddGarages()
        {
            foreach (string t in (GetStateBagValue("global", Ev.GlobalGarages) as object as string ?? "").Split(';'))
            {
                var p = t.Split('|');
                if (p.Length < 4) continue;
                var pos = p[3].Split(',');
                var inv = System.Globalization.CultureInfo.InvariantCulture;
                if (pos.Length < 3
                    || !float.TryParse(pos[0], System.Globalization.NumberStyles.Float, inv, out float x)
                    || !float.TryParse(pos[1], System.Globalization.NumberStyles.Float, inv, out float y)
                    || !float.TryParse(pos[2], System.Globalization.NumberStyles.Float, inv, out float z)) continue;
                int sprite = p[0] == "garage" ? 357 : p[0] == "sequestro" ? 50 : 225;
                int color = p[0] == "garage" ? 3 : p[0] == "sequestro" ? 1 : 5;
                if (p[0] == "concessionario") _points.Add(new Point { At = new Vector3(x, y, z), Label = L.T("Catalogo del concessionario"), Kind = "dealer" });
                string label = (p[0] == "garage" ? L.T("Garage: ") : p[0] == "sequestro" ? L.T("Sequestro: ") : L.T("Concessionario: ")) + p[2];
                int blip = AddBlipForCoord(x, y, z);
                SetBlipSprite(blip, sprite);
                SetBlipColour(blip, color);
                SetBlipScale(blip, 0.8f);
                SetBlipAsShortRange(blip, true);
                BeginTextCommandSetBlipName("STRING");
                AddTextComponentSubstringPlayerName(label);
                EndTextCommandSetBlipName(blip);
                _blips.Add(blip);
            }
        }

        private static bool ForeignBag { get { string v = GetConvar("ench_inventory_active", "nexo"); return v != "nexo" && v != ""; } }

        private void Add(string list, string label, int sprite, int color, string kind)
        {
            foreach (string t in (GetStateBagValue("global", list) as object as string ?? "").Split(';'))
            {
                var p = t.Split(',');
                if (p.Length < 3) continue;
                var c = System.Globalization.CultureInfo.InvariantCulture;
                var v = new Vector3(float.Parse(p[0], c), float.Parse(p[1], c), float.Parse(p[2], c));
                _points.Add(new Point { At = v, Label = label, Kind = kind });
                int blip = AddBlipForCoord(v.X, v.Y, v.Z);
                SetBlipSprite(blip, sprite);
                SetBlipColour(blip, color);
                SetBlipScale(blip, 0.8f);
                SetBlipAsShortRange(blip, true);
                BeginTextCommandSetBlipName("STRING");
                AddTextComponentSubstringPlayerName(label);
                EndTextCommandSetBlipName(blip);
                _blips.Add(blip);
            }
        }

        // ================================================================== baule
        /// <summary>Cerca l'auto di cui si e' dietro. Il permesso vero lo da' il server.</summary>
        private static void Trunk()
        {
            int ped = PlayerPedId();
            if (ForeignBag || IsNuiFocused() || IsPauseMenuActive() || IsEntityDead(ped) || IsPedInAnyVehicle(ped, false)) return;
            Vector3 me = GetEntityCoords(ped, true);
            int best = 0;
            float near = 2f;
            foreach (var v in World.GetAllVehicles())
            {
                if (Vector3.Distance(me, v.Position) > 12f) continue;
                Vector3 min = new Vector3(), max = new Vector3();
                GetModelDimensions((uint)GetEntityModel(v.Handle), ref min, ref max);
                Vector3 back = GetOffsetFromEntityInWorldCoords(v.Handle, 0f, min.Y, 0f);
                back.Z = me.Z;
                float d = Vector3.Distance(me, back);
                if (d < near && Math.Abs(v.Position.Z - me.Z) < 3f) { near = d; best = v.Handle; }
            }
            if (best != 0 && NetworkGetEntityIsNetworked(best)) TriggerServerEvent(Ev.Trunk, NetworkGetNetworkIdFromEntity(best));
        }

        /// <summary>Alza o abbassa il portellone. I furgoni non hanno la porta 5: si aprono le due ante dietro.</summary>
        private static async void Lid(int netId, bool open)
        {
            if (!NetworkDoesNetworkIdExist(netId)) return;
            int car = NetworkGetEntityFromNetworkId(netId);
            for (int i = 0; i < 10 && !NetworkHasControlOfEntity(car); i++) { NetworkRequestControlOfEntity(car); await Delay(50); }
            if (!DoesEntityExist(car)) return;
            bool boot = GetEntityBoneIndexByName(car, "boot") != -1;
            foreach (int door in boot ? new[] { DoorBoot } : new[] { 2, 3 })
                if (!boot && GetNumberOfVehicleDoors(car) <= DoorHood) return;
                else if (open) SetVehicleDoorOpen(car, door, false, false);
                else SetVehicleDoorShut(car, door, false);
        }

        /// <summary>Due volte al secondo cerca il punto vicino; il disegno a ogni frame parte solo se c'e'.</summary>
        private async Task Look()
        {
            await Delay(500);
            Vector3 me = GetEntityCoords(PlayerPedId(), true);
            int near = -1;
            for (int i = 0; i < _points.Count; i++) if (Vector3.Distance(me, _points[i].At) < 20f) near = i;
            _near = near;
        }

        private async Task Draw()
        {
            if (_near < 0 || _near >= _points.Count) { await Delay(300); return; }
            var point = _points[_near];
            Vector3 s = point.At;
            DrawMarker(1, s.X, s.Y, s.Z - 1f, 0f, 0f, 0f, 0f, 0f, 0f, 1.4f, 1.4f, 0.5f, 52, 211, 153, 130, false, false, 2, false, null, null, false);
            if (Target.Ready) return; // pallino, scheda e tasto li gestisce nexo_target
            if (Vector3.Distance(GetEntityCoords(PlayerPedId(), true), s) > 2.2f || IsPedInAnyVehicle(PlayerPedId(), false)) return;
            BeginTextCommandDisplayHelp("STRING");
            AddTextComponentSubstringPlayerName("~INPUT_CONTEXT~ " + point.Label);
            EndTextCommandDisplayHelp(0, false, true, -1);
            if (IsControlJustPressed(0, ControlUse)) Use(point);
        }

        private static void Use(Point point)
        {
            if (point.Kind == "deposit") { TriggerServerEvent(Ev.Deposit); return; }
            if (point.Kind == "dealer") TriggerEvent(Ev.CPush, Json.Obj("action", "dealerCar", "model", ""));
            if (point.Kind == "cloth") TriggerEvent("ench_core:client:clothPreview");
            TriggerEvent("ench_nui:client:open", point.Kind);
        }
    }
}
