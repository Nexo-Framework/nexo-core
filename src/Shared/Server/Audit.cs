using System;
using CitizenFX.Core;

namespace Nexo
{
    /// <summary>
    /// Helper condiviso per il registro azioni/moderazione (M1.5): ogni risorsa server C# scrive con Audit.Log(...)
    /// e ench_core accoda la riga nel suo KVP "actions" (tetto e rotazione). Evento locale con token (Ev.LAudit).
    /// </summary>
    internal static class Audit
    {
        public static void Log(string who, string action, string detail)
            => BaseScript.TriggerEvent(Ev.LAudit, Token.Get(), who ?? "", action ?? "", detail ?? "");

        /// <summary>Chi = "player:Nome#id" se il giocatore è collegato, altrimenti "sistema".</summary>
        public static void Log(int id, string action, string detail) => Log(PlayerLabel(id), action, detail);

        public static void Log(Player p, string action, string detail)
            => Log(p is null ? "sistema" : PlayerLabel(int.TryParse(p.Handle, out int id) ? id : 0), action, detail);

        public static string PlayerLabel(int id) => Srv.Online(id) ? "player:" + Srv.NameOf(id) + "#" + id : "sistema";
    }
}
