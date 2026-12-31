using System;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>
    /// Emblema di Catalyst sopra il giocatore quando entra in una modalita' speciale (file nexo_icone.ypt). Lo vede solo lui, una volta per ingresso.
    /// Parte solo se il manifest di nexo_effetti_gara dice emblemi 'si', cioe' quando il file esportato c'e'.
    /// </summary>
    internal sealed class ModeEmblem
    {
        private const string Resource = "nexo_effetti_gara";
        private const int WaitMs = 900, GiveUpMs = 15000, StayMs = 5000;
        private static readonly string[] Modes = { "gangwar", "survival", "drift", "ipower", "battleroyale" };
        private readonly FxGuard _guard = new FxGuard("effetti_icone", "nexo_icone");
        private string _mode = "";
        private int _from, _until, _unloadAt;

        /// <summary>L'emblema parte alla prima comparsa dopo il cambio di modalita'.</summary>
        public void Enter(string mode)
        {
            _from = 0;
            _mode = Array.IndexOf(Modes, mode) >= 0 && GetResourceMetadata(Resource, "emblemi", 0) == "si" ? mode : "";
            _until = GetGameTimer() + GiveUpMs * 4; // la scelta della squadra puo' durare un po'
        }

        public void Spawned()
        {
            if (_mode == "") return;
            _from = GetGameTimer() + WaitMs;
            _until = _from + GiveUpMs;
        }

        /// <summary>Circa una volta al secondo.</summary>
        public void Update()
        {
            int now = GetGameTimer();
            if (_unloadAt != 0 && now > _unloadAt) { _unloadAt = 0; _guard.Unload(); }
            if (_mode == "") return;
            if (now > _until) { _mode = ""; _unloadAt = now; return; }
            if (_from == 0 || now < _from || _guard.Off || !IsScreenFadedIn()) return;
            _guard.Load();
            string name = "icona_" + _mode;
            if (!_guard.Use(name)) return;
            Vector3 at = GetEntityCoords(PlayerPedId(), false);
            StartParticleFxNonLoopedAtCoord(name, at.X, at.Y, at.Z - 1f, 0f, 0f, 0f, 1f, false, false, false);
            _mode = "";
            _unloadAt = now + StayMs;
        }
    }
}
