using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>
    /// Limite totale di messaggi che un giocatore puo' mandare a questa risorsa (sicurezza.cfg): giocando non ci si arriva.
    /// Con ench_guard 1 avvisa e lascia passare, con 2 scarta i messaggi in piu'.
    /// </summary>
    internal static class Flood
    {
        private static readonly RateLimiter Limiter = new RateLimiter();
        private static readonly Quiet Said = new Quiet();
        private static long _read = -1;
        private static int _mode, _rate;

        /// <summary>false = messaggio da scartare.</summary>
        public static bool Pass(int id, string name)
        {
            long now = GetGameTimer();
            if (_read < 0 || now - _read > 5000)
            {
                _read = now;
                _mode = GuardRules.Mode(GetConvar("ench_guard", "1"));
                _rate = GetConvarInt("ench_guard_events", 30);
            }
            if (_mode == GuardRules.Off || _rate <= 0 || Limiter.Take(id, _rate, _rate * 4, now)) return true;
            bool block = _mode == GuardRules.Block;
            if (Said.Say(id.ToString(), now, 10000))
                BaseScript.TriggerEvent(Ev.LGuard, Token.Get(), id, "messaggi", L.T("manda troppi messaggi a {0} ({1})", GetCurrentResourceName(), name), block);
            return !block;
        }
    }
}
