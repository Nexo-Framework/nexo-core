using System;
using System.Collections.Generic;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>Comandi con un nome italiano e uno inglese ("soldi|money"): funzionano sempre entrambi, qualunque sia la lingua.</summary>
    internal static class Cmd
    {
        /// <summary>Comandi di questa risorsa per nome: il pannello admin li usa senza passare dalla console.</summary>
        public static readonly Dictionary<string, Action<int, List<object>, string>> All = new Dictionary<string, Action<int, List<object>, string>>(StringComparer.OrdinalIgnoreCase);

        /// <param name="restricted">true = serve il permesso command.nome, da dare a tutti e due i nomi in server.cfg.</param>
        public static void Add(string names, Action<int, List<object>, string> run, bool restricted)
        {
            foreach (string name in names.Split('|')) { All[name] = run; RegisterCommand(name, run, restricted); }
        }
    }
}
