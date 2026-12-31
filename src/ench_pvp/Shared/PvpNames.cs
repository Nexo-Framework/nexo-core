namespace Nexo
{
    /// <summary>Nomi di eventi e identificativo della modalita' PvP su mappe IC.</summary>
    internal static class PvpNames
    {
        public const string Mode = "pvp";
        /// <summary>Client -> server: azione scelta nel menu F6 ("sync", "select|...", "join|...", "leave").</summary>
        public const string ServerAction = "ench_pvp:server:action";
        /// <summary>Server -> client: JSON gia' pronto per la NUI (action "pvp").</summary>
        public const string ClientState = "ench_pvp:client:state";
        /// <summary>Server -> client: squadra di cui mettere la divisa, -1 = fuori dalla partita.</summary>
        public const string ClientKit = "ench_pvp:client:kit";
        /// <summary>Evento locale del client: il menu F6 chiama toMod('pvp', ...).</summary>
        public const string LocalAction = "ench_nui:client:mod:pvp";
    }
}
