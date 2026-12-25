using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>Posizioni dei maxischermi: data/schermi.txt, pubblicate a tutti. /schermo le cambia mentre si gioca.</summary>
    public sealed class ScreenServer : BaseScript
    {
        private const string File = "data/schermi.txt";
        private readonly List<string> _comments = new List<string>();
        private readonly List<string[]> _screens = new List<string[]>();

        public ScreenServer()
        {
            foreach (string raw in (LoadResourceFile(GetCurrentResourceName(), File) ?? "").TrimStart('\uFEFF').Split('\n'))
            {
                string line = raw.Trim();
                var p = line.Split('|');
                if (line.StartsWith("#", StringComparison.Ordinal)) _comments.Add(line);
                else if (p.Length == 4 && Spot.TryParse(p[1], out _) && Number(p[2]) > 0f) _screens.Add(p);
                else if (line.Length > 0) Debug.WriteLine(L.T("[ench_nui] riga non valida in schermi.txt: {0}", line));
            }
            Publish();
            Cmd.Add("schermo|screen", new Action<int, List<object>, string>((src, args, raw) => On.Try("schermo", () => Command(src, args.Count > 0 ? args[0].ToString() : ""))), true);
            OnServer.Local(EventHandlers, Ev.LScreen, a => On.Try("schermo", () => Command(a.Int(0), a.Str(1) ?? "")));
        }

        private static float Number(string s) => float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out float f) ? f : 0f;

        private void Publish() => GlobalState.Set(Ev.GlobalScreens, string.Join(";", _screens.Select(s => string.Join("|", s))), true);

        private void Command(int src, string arg)
        {
            if (src <= 0) { Debug.WriteLine(L.T("Il comando schermo si usa in gioco.")); return; }
            string mode = GetStateBagValue("player:" + src, Ev.BagMode) as object as string ?? Ev.Lobby;
            var me = Srv.Position(src);
            // Lo schermo vicino della stessa modalita' viene spostato, non raddoppiato.
            var near = _screens.Where(s => s[0] == mode).Select(s => { Spot.TryParse(s[1], out var at); return new { S = s, D = at.Distance2D(me) }; }).Where(x => x.D < 150f).OrderBy(x => x.D).FirstOrDefault();
            if (near != null) _screens.Remove(near.S);
            if (arg == "remove") arg = "via";
            if (arg != "via")
            {
                float width = Number(arg);
                if (width < 2f || width > 40f) width = near == null ? 9f : Number(near.S[2]);
                float h = GetEntityHeading(GetPlayerPed(src.ToString()));
                double rad = h * Math.PI / 180;
                float d = width * 1.1f + 2f;
                _screens.Add(new[] { mode, string.Format(CultureInfo.InvariantCulture, "{0:0.0},{1:0.0},{2:0.0},{3:0}", me.X - Math.Sin(rad) * d, me.Y + Math.Cos(rad) * d, me.Z - 1f, (h + 180f) % 360f),
                    width.ToString("0.#", CultureInfo.InvariantCulture), "2.5" });
            }
            string text = string.Join("\n", _comments.Concat(_screens.Select(s => string.Join("|", s)))) + "\n";
            SaveResourceFile(GetCurrentResourceName(), File, text, Encoding.UTF8.GetByteCount(text));
            Publish();
            Ui.Notify(Players[src], "ok", arg == "via" ? L.T("Schermo tolto") : L.T("Schermo piazzato e salvato"));
        }
    }
}
