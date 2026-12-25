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
        private bool _on;

        public GangWarClient()
        {
            On.Event(EventHandlers, Ev.CMode, a =>
            {
                bool on = a.Str(0) == "gangwar";
                if (on == _on) return;
                _on = on;
                _zones.Clear();
                if (on) Tick += Draw; else Tick -= Draw;
            });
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

        private static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);

        private Task Draw()
        {
            Vector3 me = GetEntityCoords(PlayerPedId(), true);
            foreach (var z in _zones)
            {
                int r = 220, g = 220, b = 220;
                if (z.Owner == 0) { r = 168; g = 85; b = 247; }
                else if (z.Owner == 1) { r = 34; g = 197; b = 94; }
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
