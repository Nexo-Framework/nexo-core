using System;
using System.Threading.Tasks;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>
    /// Impostazioni del menu pausa di ENCH 2: FPS Boost, distanza di rendering, contatore FPS, HUD, vista, voce e "Pad friendly".
    /// Restano nel FiveM del giocatore (KVP, 0 = mai scelto: vale il gioco com'è). Le opzioni di GTA (risoluzione, texture, volumi, mouse)
    /// stanno in NuiClient.Gta.cs.
    /// </summary>
    public sealed partial class NuiClient
    {
        private const string KvpBoost = "nexo_fps_boost", KvpLod = "nexo_lod", KvpFps = "nexo_fps_mostra", KvpHud = "nexo_hud", KvpView = "nexo_vista", KvpVoice = "nexo_voce", KvpPad = "nexo_pad";
        private const int LodNormal = 100, LodMin = 50, LodMax = 150, VoiceResetMs = 500, FpsEveryMs = 500;
        private const float BoostMaxLod = 0.65f, BoostLights = 15f, NormalLights = 100f;
        private const string MinimapResource = "nexo_minimappa";

        private bool _boost, _boostOn, _showFps, _viewDone, _padOnly;
        private int _lod = LodNormal, _voice, _view, _voiceResetAt;
        private int _frames, _framesFrom, _fps = -1;

        private void AddSettings()
        {
            _boost = GetResourceKvpInt(KvpBoost) == 1;
            int lod = GetResourceKvpInt(KvpLod);
            _lod = lod >= LodMin && lod <= LodMax ? lod : LodNormal;
            _showFps = GetResourceKvpInt(KvpFps) == 1;
            _hudWanted = GetResourceKvpInt(KvpHud) != 1; // 1 = nascosto, 2 = visibile
            _view = GetResourceKvpInt(KvpView);          // 1 = terza persona, 2 = prima
            _voice = Math.Max(0, Math.Min(3, GetResourceKvpInt(KvpVoice)));
            _padOnly = GetResourceKvpInt(KvpPad) == 1;
            _framesFrom = GetGameTimer();
            ApplyBoost(_boost);
            ApplyVoice();

            Callback("setting", (data, cb) =>
            {
                cb(Ok());
                Change(Text(data, "key"), (int)Conv.Long(data.TryGetValue("value", out var v) ? v : null));
                SendSettings();
            });
            // La minimappa segue l'HUD: se riparte da sola le si ripete la scelta.
            On.Event(EventHandlers, "onClientResourceStart", a => { if (a.Str(0) == MinimapResource) SendHudWanted(); });
            On.Event(EventHandlers, "ench_core:client:spawned", a =>
            {
                if (_viewDone) return;
                _viewDone = true;
                ApplyView();
            });
            On.Event(EventHandlers, "onClientResourceStop", a =>
            {
                if (a.Str(0) != GetCurrentResourceName()) return;
                ApplyBoost(false);
                if (_voiceResetAt != 0) MumbleSetActive(true);
            });
            AddGtaPages();
            Tick += SettingsTick;
        }

        private void Change(string key, int value)
        {
            switch (key)
            {
                case "boost": _boost = value == 1; SetResourceKvpInt(KvpBoost, value == 1 ? 1 : 0); ApplyBoost(_boost); break;
                case "lod": _lod = Math.Max(LodMin, Math.Min(LodMax, value)); SetResourceKvpInt(KvpLod, _lod); break;
                case "fps":
                    _showFps = value == 1;
                    SetResourceKvpInt(KvpFps, value == 1 ? 1 : 0);
                    _frames = 0; _fps = -1; _framesFrom = GetGameTimer();
                    break;
                case "hud": _hudWanted = value == 1; SetResourceKvpInt(KvpHud, _hudWanted ? 2 : 1); SendHudWanted(); break;
                case "view": _view = value == 2 ? 2 : 1; SetResourceKvpInt(KvpView, _view); ApplyView(); break;
                case "voice": _voice = Math.Max(1, Math.Min(3, value)); SetResourceKvpInt(KvpVoice, _voice); ApplyVoice(); break;
                case "voiceReset": if (_voiceResetAt == 0) { _voiceResetAt = GetGameTimer() + VoiceResetMs; MumbleSetActive(false); } break;
                case "pad": _padOnly = value == 1; SetResourceKvpInt(KvpPad, value == 1 ? 1 : 0); SendDevice(); break;
            }
        }

        private void SendSettings()
            => SendNuiMessage(Json.Obj("action", "settings", "boost", _boost, "lod", _lod, "showFps", _showFps, "fps", _fps, "hud", _hudWanted, "view", _view, "voice", _voice, "gta", GtaStarted, "gtaFailed", _gtaFailed));

        private void SendHudWanted() => TriggerEvent("ench_nui:client:hudWanted", _hudWanted);

        private void SendDevice() => SendNuiMessage(Json.Obj("action", "padDevice", "on", _padOn, "only", _padOnly));

        // ================================================================== ogni fotogramma, solo se serve
        private Task SettingsTick()
        {
            if (_voiceResetAt != 0 && GetGameTimer() >= _voiceResetAt)
            {
                _voiceResetAt = 0;
                MumbleSetActive(true);
                ApplyVoice();
            }
            if (!_boost && _lod == LodNormal && !_showFps) return Delay(200);
            if (_boost || _lod != LodNormal) OverrideLodscaleThisFrame(_boost ? Math.Min(_lod / 100f, BoostMaxLod) : _lod / 100f);
            if (_showFps) CountFrame();
            return Task.FromResult(0);
        }

        /// <summary>Fotogrammi del gioco, non della pagina. Al massimo due messaggi al secondo, e solo se il numero cambia.</summary>
        private void CountFrame()
        {
            _frames++;
            // GetGameTimer e non Stopwatch: FiveM lo vieta agli script client e l'intera risorsa non parte.
            int now = GetGameTimer(), ms = now - _framesFrom;
            if (ms < FpsEveryMs) return;
            int fps = (int)Math.Round(_frames * 1000.0 / ms);
            _frames = 0;
            _framesFrom = now;
            if (fps == _fps) return;
            _fps = fps;
            SendNuiMessage(Json.Obj("action", "fps", "fps", fps));
        }

        // ================================================================== effetti
        /// <summary>
        /// Meno ombre e meno luci lontane. ENCH 2 chiamava anche DisableOcclusionThisFrame: disegna anche quello che è coperto dai muri, quindi
        /// costa fotogrammi invece di darne, e qui non c'è.
        /// </summary>
        private void ApplyBoost(bool on)
        {
            if (on == _boostOn) return;
            _boostOn = on;
            if (on)
            {
                SetTimecycleModifier("yell_tunnel_nodirect");
                SetTimecycleModifierStrength(0.35f);
                CascadeShadowsClearShadowSampleType();
                CascadeShadowsSetAircraftMode(false);
                CascadeShadowsEnableEntityTracker(true);
                CascadeShadowsSetDynamicDepthMode(false);
                CascadeShadowsSetEntityTrackerScale(0f);
                CascadeShadowsSetDynamicDepthValue(0f);
                CascadeShadowsSetCascadeBoundsScale(0f);
                SetLightsCutoffDistanceTweak(BoostLights);
                return;
            }
            ClearTimecycleModifier();
            CascadeShadowsEnableEntityTracker(false);
            CascadeShadowsSetDynamicDepthMode(true);
            CascadeShadowsSetEntityTrackerScale(5f);
            CascadeShadowsSetDynamicDepthValue(5f);
            CascadeShadowsSetCascadeBoundsScale(5f);
            CascadeShadowsInitSession(); // per ultima: rimette i valori del gioco
            SetLightsCutoffDistanceTweak(NormalLights);
        }

        /// <summary>Sussurra 3 m, normale 10 m, urla 25 m. Finché non si sceglie resta la distanza del server.</summary>
        private void ApplyVoice()
        {
            if (_voice == 0) return;
            float meters = _voice == 1 ? 3f : _voice == 3 ? 25f : 10f;
            MumbleSetTalkerProximity(meters);
            NetworkSetTalkerProximity(meters);
        }

        /// <summary>Visuale di GTA a piedi e in veicolo: poi V la cambia come sempre.</summary>
        private void ApplyView()
        {
            if (_view == 0) return;
            SetFollowPedCamViewMode(_view == 2 ? 4 : 1);
            SetFollowVehicleCamViewMode(_view == 2 ? 4 : 1);
        }
    }
}
