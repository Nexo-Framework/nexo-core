using System.Collections.Generic;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>
    /// Effetti di Catalyst (risorsa nexo_effetti_gara, file nexo_gara.ypt e nexo_uccisioni.ypt) usati con prudenza: la prima volta di ognuno si lascia un segno in memoria,
    /// e se il gioco si chiude in quel momento, al rientro restano spenti finche' il giocatore non li riaccende.
    /// </summary>
    internal sealed class FxGuard
    {
        private const string Resource = "nexo_effetti_gara";
        private const int TrialMs = 6000;
        private readonly string Asset, _kvpOff, _kvpTrial;
        private readonly HashSet<string> _seen = new HashSet<string>();
        private int _trialEnd;
        public bool Off { get; private set; }
        private bool _crashed;

        public FxGuard(string key, string asset = "nexo_gara")
        {
            Asset = asset;
            _kvpOff = key + "_spenti";
            _kvpTrial = key + "_prova";
            Off = GetResourceKvpInt(_kvpOff) == 1;
            if (GetResourceKvpInt(_kvpTrial) != 1) return;
            _crashed = true;
            Turn(true);
            SetResourceKvpInt(_kvpTrial, 0);
        }

        public void Turn(bool off) { Off = off; SetResourceKvpInt(_kvpOff, off ? 1 : 0); }

        /// <summary>Vero una volta sola se l'ultima volta il gioco si e' chiuso durante un effetto.</summary>
        public bool TakeCrash() { bool was = _crashed; _crashed = false; return was; }

        /// <summary>Da chiamare circa una volta al secondo dove servono gli effetti.</summary>
        public void Load()
        {
            if (_trialEnd != 0 && GetGameTimer() > _trialEnd) Clear();
            if (!Off && GetResourceState(Resource) == "started" && !HasNamedPtfxAssetLoaded(Asset)) RequestNamedPtfxAsset(Asset);
        }

        public void Unload()
        {
            if (_trialEnd != 0) Clear();
            if (HasNamedPtfxAssetLoaded(Asset)) RemoveNamedPtfxAsset(Asset);
        }

        private void Clear() { _trialEnd = 0; SetResourceKvpInt(_kvpTrial, 0); }

        /// <summary>Se si puo' mostrare l'effetto prepara il file per la prossima chiamata: va seguita subito da StartParticleFx.</summary>
        public bool Use(string effect)
        {
            if (Off || GetResourceState(Resource) != "started" || !HasNamedPtfxAssetLoaded(Asset)) return false;
            if (_seen.Add(effect)) { _trialEnd = GetGameTimer() + TrialMs; SetResourceKvpInt(_kvpTrial, 1); }
            UseParticleFxAssetNextCall(Asset);
            return true;
        }
    }
}
