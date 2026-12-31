using CitizenFX.Core;

namespace Nexo
{
    /// <summary>Come Hook, per gli eventi mandati dai giocatori: il primo argomento del metodo e' sempre chi li ha mandati.</summary>
    internal static class NetHook
    {
        public static void Event(EventHandlerDictionary eh, string name, Delegate run)
            => OnServer.Net(eh, name, (p, id, a) => { var v = Hook.Fit(run, 1, a); v[0] = p; run.DynamicInvoke(v); });
    }
}
