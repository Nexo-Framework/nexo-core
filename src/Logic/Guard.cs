using System;
using System.Collections.Generic;
using System.Linq;

namespace Nexo
{
    /// <summary>Secchiello di gettoni: consente raffiche brevi e ferma chi insiste.</summary>
    internal sealed class RateBucket
    {
        private readonly double _perSecond, _burst;
        private double _left;
        private long _last;

        public RateBucket(double perSecond, double burst, long now) { _perSecond = perSecond; _burst = burst; _left = burst; _last = now; }

        public bool Take(long now)
        {
            Refill(now);
            if (_left < 1) return false;
            _left--;
            return true;
        }

        public bool Full(long now) { Refill(now); return _left >= _burst; }

        private void Refill(long now)
        {
            if (now > _last) _left = Math.Min(_burst, _left + (now - _last) / 1000.0 * _perSecond);
            _last = now;
        }
    }

    /// <summary>Un secchiello per giocatore.</summary>
    internal sealed class RateLimiter
    {
        private readonly Dictionary<int, RateBucket> _who = new Dictionary<int, RateBucket>();
        private double _rate, _burst;

        public bool Take(int id, double perSecond, double burst, long now)
        {
            if (perSecond != _rate || burst != _burst) { _who.Clear(); _rate = perSecond; _burst = burst; }
            if (!_who.TryGetValue(id, out var b))
            {
                // Chi e' uscito o sta fermo ha il secchiello pieno: si puo' dimenticare.
                if (_who.Count >= 256) foreach (int old in _who.Where(k => k.Value.Full(now)).Select(k => k.Key).ToArray()) _who.Remove(old);
                _who[id] = b = new RateBucket(perSecond, burst, now);
            }
            return b.Take(now);
        }
    }

    /// <summary>Lo stesso avviso si ripete al massimo ogni tanto: registro e admin non vanno sommersi.</summary>
    internal sealed class Quiet
    {
        private readonly Dictionary<string, long> _last = new Dictionary<string, long>();

        public bool Say(string key, long now, int everyMs)
        {
            if (_last.TryGetValue(key, out long t) && now - t < everyMs) return false;
            if (_last.Count >= 512) foreach (string old in _last.Where(k => now - k.Value >= everyMs).Select(k => k.Key).ToArray()) _last.Remove(old);
            _last[key] = now;
            return true;
        }
    }

    internal static class GuardRules
    {
        public const int Off = 0, Warn = 1, Block = 2;
        /// <summary>Tipo di popolazione di cio' che crea uno script (il traffico e i passanti ne hanno altri).</summary>
        public const int ScriptEntity = 7;

        /// <summary>Un valore sconosciuto vale "avvisa": non spegne la guardia e non blocca nessuno.</summary>
        public static int Mode(string v)
        {
            v = (v ?? "").Trim();
            return v == "0" ? Off : v == "2" ? Block : Warn;
        }

        public static string Name(int mode) => mode == Off ? L.T("spenta") : mode == Block ? L.T("blocca") : L.T("avvisa soltanto");

        public static List<string> Models(string text)
            => (text ?? "").Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries).Select(m => m.ToLowerInvariant()).Distinct().ToList();
    }
}
