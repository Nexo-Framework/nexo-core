using System;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>
    /// Firma degli eventi interni tra risorse.
    /// Nel C# di Legacy qualsiasi evento gestito dal server puo' essere chiamato anche da un client:
    /// per questo gli eventi interni portano un segreto casuale, creato da ench_core a ogni avvio
    /// e leggibile solo dalle risorse del server (convar non replicata). Senza token giusto si ignora tutto.
    /// </summary>
    internal static class Token
    {
        private const string Name = "ench_token";

        public static void Create() => SetConvar(Name, Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N"));
        public static string Get() => GetConvar(Name, "");

        public static bool Ok(string token)
        {
            string t = Get();
            return t.Length > 0 && token == t;
        }
    }
}
