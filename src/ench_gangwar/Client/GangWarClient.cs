using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>Disegna le zone e le indicazioni di distanza, solo durante Gang War.</summary>
    public sealed class GangWarClient : BaseScript
    {
        private sealed class Zone { public Vector3 C; public float R; public int Owner, Progress; public string Name; }
        private readonly List<Zone> _zones = new List<Zone>();
        private readonly KillShow _kills;
        private readonly GangNpcs _npcs;
        private bool _on;

        public GangWarClient()
        {
            CamEnd.Listen(EventHandlers);
            On.Event(EventHandlers, Ev.CMode, a =>
            {
                bool on = a.Str(0) == "gangwar";
                if (on == _on) return;
                _on = on;
                _zones.Clear();
                if (on) { Tick += Draw; _kills.Enter(); } else { Tick -= Draw; _kills.Leave(); _npcs.Leave(); }
            });
            _kills = new KillShow(EventHandlers);
            _npcs = new GangNpcs(EventHandlers);
            On.Event(EventHandlers, "ench_gangwar:client:carSpot", a => SendSpot());
            // Scelta della banda dal menu NUI (toMod('gangwar', 'pick', numero)).
            On.Event(EventHandlers, "ench_nui:client:mod:gangwar", a =>
            {
                if (_on && a.Str(0) == "pick" && int.TryParse(a.Str(1), out int team)) TriggerServerEvent("ench_gangwar:server:pick", team);
            });
            On.Event(EventHandlers, "onClientResourceStop", a => { if (a.Str(0) == GetCurrentResourceName()) { _kills.Leave(); _npcs.Leave(); } });
            On.Event(EventHandlers, "ench_gangwar:client:zones", a => OnZones(a.Str(0) ?? ""));
        }

        private void OnZones(string data)
        {
            _zones.Clear();
            foreach (string row in data.Split(';'))
            {
                var p = row.Split(',');
                if (p.Length < 7) continue;
                _zones.Add(new Zone { C = new Vector3(F(p[0]), F(p[1]), F(p[2])), R = F(p[3]), Owner = (int)F(p[4]), Progress = (int)F(p[5]), Name = p[6] });
            }
        }

        /// <summary>Strada libera piu' vicina, per l'auto chiesta dal telefono. Senza strada manda zeri: il server avvisa.</summary>
        private static void SendSpot()
        {
            Vector3 me = GetEntityCoords(PlayerPedId(), true), at = Vector3.Zero;
            float heading = 0f;
            for (int n = 1; n <= 8; n++)
            {
                Vector3 p = Vector3.Zero;
                float h = 0f;
                int lanes = 0;
                if (!GetNthClosestVehicleNodeWithHeading(me.X, me.Y, me.Z, n, ref p, ref h, ref lanes, 1, 3f, 0f)) break;
                if (IsAnyVehicleNearPoint(p.X, p.Y, p.Z, 4f)) continue;
                at = p;
                heading = h;
                break;
            }
            TriggerServerEvent("ench_gangwar:server:carSpot", at.X, at.Y, at.Z, heading);
        }

        private static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);

        private Task Draw()
        {
            _kills.Step();
            _npcs.Step();
            Vector3 me = GetEntityCoords(PlayerPedId(), true);
            foreach (var z in _zones)
            {
                int r = 220, g = 220, b = 220;
                if (z.Owner == 0) { r = 168; g = 85; b = 247; }
                else if (z.Owner == 1) { r = 34; g = 197; b = 94; }
                else if (z.Owner == 2) { r = 239; g = 68; b = 68; }
                float d = (float)Math.Sqrt((me.X - z.C.X) * (me.X - z.C.X) + (me.Y - z.C.Y) * (me.Y - z.C.Y));
                if (d < 300f)
                    DrawMarker(1, z.C.X, z.C.Y, z.C.Z - 2f, 0f, 0f, 0f, 0f, 0f, 0f, z.R * 2f, z.R * 2f, 5f, r, g, b, 60, false, false, 2, false, null, null, false);

                // La minimappa e' nascosta: il nome resta visibile da lontano.
                float sx = 0f, sy = 0f;
                if (!GetScreenCoordFromWorldCoord(z.C.X, z.C.Y, z.C.Z + 12f, ref sx, ref sy)) continue;
                SetTextFont(4);
                SetTextScale(0.35f, 0.35f);
                SetTextColour(r, g, b, 230);
                SetTextOutline();
                SetTextCentre(true);
                SetTextEntry("STRING");
                AddTextComponentString(z.Name + "~n~" + (int)d + " m" + (z.Progress > 0 ? "  " + z.Progress + "%" : ""));
                DrawText(sx, sy);
            }
            return Task.FromResult(0);
        }
    }
}
