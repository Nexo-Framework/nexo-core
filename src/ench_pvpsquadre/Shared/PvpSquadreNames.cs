namespace Nexo
{
    /// <summary>Nomi di eventi e identificativo della modalita' PvP Squadre (3v3 / 4v4 / 5v5).</summary>
    internal static class PvpSquadreNames
    {
        public const string Mode = "pvpsquadre";
        /// <summary>Client -> server: azione del menu F6 ("sync", "select|...", "join|...", "vote|...", "leave").</summary>
        public const string ServerAction = "ench_pvpsquadre:server:action";
        /// <summary>Server -> client: JSON gia' pronto per la NUI (action "pvpsquadre").</summary>
        public const string ClientState = "ench_pvpsquadre:client:state";
        /// <summary>Server -> client: squadra di cui mettere la divisa, -1 = fuori dalla partita.</summary>
        public const string ClientKit = "ench_pvpsquadre:client:kit";
        /// <summary>Evento locale del client: il menu F6 chiama toMod('pvpsquadre', ...).</summary>
        public const string LocalAction = "ench_nui:client:mod:pvpsquadre";
    }
}
