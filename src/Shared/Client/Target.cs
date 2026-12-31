using System;
using System.Collections.Generic;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>
    /// Punti interattivi di Nexo Target (resources/nexo_target): pallino, selezione e scheda con il tasto.
    /// Set si puo' chiamare a ogni fotogramma: manda qualcosa solo se il punto e' cambiato. Se la risorsa e' spenta Ready e' falso
    /// e chi chiama usa la vecchia scritta di GTA.
    /// </summary>
    internal static class Target
    {
        private sealed class Point { public Vector3 At; public string Text, Sub, Color; public float Use, See, Height, Aim; public bool Key, Car, Kept; }

        private const string Resource = "nexo_target";
        private static readonly Dictionary<string, Point> Points = new Dictionary<string, Point>();
        private static string _own;
        private static int _checkAt;
        private static bool _ready, _wired;

        public static bool Ready
        {
            get
            {
                int now = GetGameTimer();
                if (now >= _checkAt) { _checkAt = now + 1000; _ready = GetResourceState(Resource) == "started"; }
                return _ready;
            }
        }

        /// <summary>use riceve l'id del punto usato: chi ha piu' classi nella stessa risorsa distingue i propri con un prefisso.</summary>
        public static void Init(EventHandlerDictionary eh, Action<string> use)
        {
            _own = GetCurrentResourceName();
            On.Event(eh, "nexo_target:usa", a => { if (a.Str(0) == _own) use(a.Str(1) ?? ""); });
            if (_wired) return;
            _wired = true;
            On.Event(eh, "nexo_target:pronto", a => { foreach (KeyValuePair<string, Point> p in Points) Send(p.Key, p.Value); });
        }

        /// <param name="key">falso = solo un avviso, senza tasto</param>
        /// <param name="car">vero = vale anche in macchina</param>
        public static void Set(string id, Vector3 at, string text, string sub = "", string color = "#34d399", float use = 2.2f, float see = 7f,
            float height = 2.2f, float aim = 0.3f, bool key = true, bool car = false)
        {
            if (Points.TryGetValue(id, out Point p))
            {
                p.Kept = true;
                if (p.Text == text && p.Sub == sub && p.Key == key && p.Car == car && p.Use == use && p.Color == color && Vector3.Distance(p.At, at) < 0.02f) return;
            }
            Points[id] = p = new Point { At = at, Text = text, Sub = sub, Color = color, Use = use, See = see, Height = height, Aim = aim, Key = key, Car = car, Kept = true };
            Send(id, p);
        }

        public static void Remove(string id) { if (Points.Remove(id)) BaseScript.TriggerEvent("nexo_target:togli", _own, id); }

        /// <summary>Toglie i punti con questo prefisso; vuoto = tutti quelli della risorsa.</summary>
        public static void Clear(string prefix = "") => Drop(prefix, false);

        /// <summary>Begin, poi Set per ogni punto ancora valido, poi End: gli altri con quel prefisso spariscono.</summary>
        public static void Begin(string prefix)
        {
            foreach (KeyValuePair<string, Point> p in Points) if (p.Key.StartsWith(prefix, StringComparison.Ordinal)) p.Value.Kept = false;
        }

        public static void End(string prefix) => Drop(prefix, true);

        private static void Drop(string prefix, bool onlyStale)
        {
            if (Points.Count == 0) return;
            List<string> gone = null;
            foreach (KeyValuePair<string, Point> p in Points)
                if (p.Key.StartsWith(prefix, StringComparison.Ordinal) && !(onlyStale && p.Value.Kept)) (gone = gone ?? new List<string>()).Add(p.Key);
            if (gone != null) foreach (string id in gone) Remove(id);
        }

        private static void Send(string id, Point p) => BaseScript.TriggerEvent("nexo_target:metti", _own, Json.Obj("id", id, "x", p.At.X, "y", p.At.Y, "z", p.At.Z,
            "testo", p.Text, "sotto", p.Sub, "colore", p.Color, "usa", p.Use, "vedi", p.See, "alto", p.Height, "mira", p.Aim, "tasto", p.Key, "auto", p.Car));
    }
}
