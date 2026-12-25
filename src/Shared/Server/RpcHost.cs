using System;
using System.Collections.Generic;
using System.Linq;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>
    /// Risponde alle richieste della NUI da qualsiasi risorsa, senza toccare ench_nui:
    /// frequenza e giocatore li controlla ench_nui, qui arriva solo la richiesta buona.
    /// Va richiamato Announce ogni pochi secondi, cosi' un riavvio di ench_nui non perde i nomi.
    /// </summary>
    internal sealed class RpcHost
    {
        /// <summary>Errore da mostrare al giocatore.</summary>
        public sealed class UserError : Exception { public UserError(string m) : base(m) { } }

        private sealed class Entry { public int CooldownMs; public Func<int, string, int, string> Run; }
        private readonly Dictionary<string, Entry> _all = new Dictionary<string, Entry>();
        private readonly Action<string, object[]> _fire;

        public RpcHost(EventHandlerDictionary eh, Action<string, object[]> fire, Func<int, Player> player)
        {
            _fire = fire;
            OnServer.Local(eh, Ev.LRpcCall, a =>
            {
                int id = a.Int(0), request = a.Int(1);
                if (!_all.TryGetValue(a.Str(2) ?? "", out var e) || !Srv.Online(id)) return;
                bool ok = false;
                string result;
                try { result = e.Run(id, a.Str(3) ?? "", a.Int(4)); ok = true; }
                catch (UserError x) { result = x.Message; }
                catch (Exception x) { Debug.WriteLine("[" + GetCurrentResourceName() + "] " + a.Str(2) + ": " + x); result = L.T("Errore del server"); }
                player(id).TriggerEvent("ench_nui:client:rpc", request, ok, result);
            });
        }

        /// <param name="run">id giocatore, testo, numero -> JSON</param>
        public void Add(string name, int cooldownMs, Func<int, string, int, string> run) => _all[name] = new Entry { CooldownMs = cooldownMs, Run = run };

        public void Announce() { foreach (var e in _all.ToArray()) _fire(Ev.LRpcAdd, new object[] { Token.Get(), e.Key, e.Value.CooldownMs }); }
    }
}
