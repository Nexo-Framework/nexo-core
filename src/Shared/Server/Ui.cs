using System.Globalization;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>Messaggi verso l'interfaccia dei giocatori.</summary>
    internal static class Ui
    {
        public static void Push(Player p, string json) => p.TriggerEvent(Ev.CPush, json);

        /// <param name="kind">info | ok | warn | error | money</param>
        public static void Notify(Player p, string kind, string text)
            => Push(p, Json.Obj("action", "notify", "kind", kind, "text", text));

        /// <param name="kind">info | enter (ingresso in una modalità) | win | lose | record | level: ognuno ha la sua animazione (web/src/modules/hud/Moments.tsx)</param>
        public static void Announce(Player p, string title, string sub, int ms, string kind = "info")
            => Push(p, Json.Obj("action", "announce", "title", title, "sub", sub, "ms", ms, "kind", kind));

        public static void ClearMatch(Player p) => Push(p, Json.Obj("action", "match", "match", null));
    }

    /// <summary>Punto di comparsa: "x,y,z,h" nei file data/*.txt (si leggono in gioco con /pos).</summary>
    internal sealed class Spot
    {
        public float X, Y, Z, H;

        public Spot(float x, float y, float z, float h) { X = x; Y = y; Z = z; H = h; }

        public static bool TryParse(string s, out Spot spot)
        {
            spot = null;
            var p = s.Split(',');
            if (p.Length < 3) return false;
            var v = new float[4];
            for (int i = 0; i < p.Length && i < 4; i++)
                if (!float.TryParse(p[i].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out v[i])) return false;
            spot = new Spot(v[0], v[1], v[2], v[3]);
            return true;
        }

        public float Distance2D(Vector3 v)
        {
            float dx = v.X - X, dy = v.Y - Y;
            return (float)System.Math.Sqrt(dx * dx + dy * dy);
        }
    }

    internal static class Srv
    {
        public static bool Online(int handle) => !string.IsNullOrEmpty(GetPlayerName(handle.ToString()));

        public static string NameOf(int handle) => GetPlayerName(handle.ToString()) ?? "?";

        public static Vector3 Position(int handle)
        {
            int ped = GetPlayerPed(handle.ToString());
            return ped == 0 ? new Vector3(0f, 0f, 0f) : GetEntityCoords(ped);
        }
    }
}
