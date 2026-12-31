using System;
using System.Collections.Generic;
using System.Linq;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>
    /// Effetto del NOS dagli scarichi (Catalyst, nos_fiamma, nos_plasma e nos_scintille, ognuno in due meta' _a e _b: GTA regge al massimo 7 strati per effetto). Si sceglie da F1 nel Drift (ench_nui, modulo "nos"),
    /// con grandezza e colore per ognuno. Lo vede solo chi guida.
    /// </summary>
    internal sealed class NosEffects
    {
        private const string KvpStyle = "nos_effetto", KvpLook = "nos_aspetto_", None = "nessuno";
        private const int TryMs = 3000, MaxPipes = 4;
        private static readonly string[] Parts = { "_a", "_b" };
        private static readonly string[] Bones = { "exhaust", "exhaust_2", "exhaust_3", "exhaust_4", "exhaust_5", "exhaust_6" };
        private readonly FxGuard _guard = new FxGuard("effetti_nos");
        private readonly Dictionary<string, NosLook> _looks = NosLook.Styles.ToDictionary(s => s, s => NosLook.Parse(GetResourceKvpString(KvpLook + s)) ?? NosLook.Default(s));
        private readonly List<int> _running = new List<int>();
        private string _style = GetResourceKvpString(KvpStyle);
        private int _veh, _tryUntil, _loadAt;

        public NosEffects(EventHandlerDictionary handlers)
        {
            if (!NosLook.Styles.Contains(_style) && _style != None) _style = NosLook.Styles[0];
            if (_guard.Off) _style = None;
            On.Event(handlers, "ench_nui:client:mod:nos", a => OnPage(a.Str(0) ?? "", a.Str(1) ?? ""));
        }

        /// <summary>"scegli" con lo stile, "salva" con "stile|grandezza|colore", "prova" per vederlo tre secondi.</summary>
        private void OnPage(string what, string text)
        {
            var p = text.Split(new[] { '|' }, 2);
            bool known = NosLook.Styles.Contains(p[0]);
            switch (what)
            {
                case "leggi": Push(); return;
                case "scegli":
                    if (!known && p[0] != None) return;
                    _style = p[0];
                    SetResourceKvp(KvpStyle, _style);
                    _guard.TakeCrash();
                    _guard.Turn(_style == None);
                    Stop();
                    Push();
                    return;
                case "salva":
                    var look = known && p.Length > 1 ? NosLook.Parse(p[1]) : null;
                    if (look == null) return;
                    _looks[p[0]] = look;
                    SetResourceKvp(KvpLook + p[0], look.ToString());
                    Stop();
                    return;
                case "prova":
                    _tryUntil = GetGameTimer() + TryMs;
                    return;
            }
        }

        private void Push() => BaseScript.TriggerEvent(Ev.CPush, Json.Obj("action", "nosFx", "style", _style,
            "looks", new Json.Raw("{" + string.Join(",", NosLook.Styles.Select(s => "\"" + s + "\":" + _looks[s].ToJson().Text)) + "}")));

        /// <summary>Ogni fotogramma nel Drift: veh = auto guidata (0 = nessuna).</summary>
        public void Step(int veh, bool boosting)
        {
            int now = GetGameTimer();
            if (now > _loadAt)
            {
                _loadAt = now + 1000;
                if (_guard.TakeCrash())
                    BaseScript.TriggerEvent(Ev.CPush, Json.Obj("action", "notify", "kind", "info", "text", L.T("Il gioco si era chiuso durante l'effetto del NOS: l'ho spento. Si riaccende da F1, Effetti NOS")));
                _guard.Load();
            }
            bool on = veh != 0 && _style != None && (boosting || now < _tryUntil);
            if (!on || veh != _veh) Stop();
            if (on && _running.Count == 0) Start(veh);
        }

        private void Start(int veh)
        {
            _veh = veh;
            NosLook look = _looks[_style];
            foreach (Vector3 at in Pipes(veh))
            foreach (string part in Parts)
            {
                string effect = "nos_" + _style + part;
                if (!_guard.Use(effect)) return;
                int fx = StartParticleFxLoopedOnEntity(effect, veh, at.X, at.Y, at.Z, 0f, 0f, 0f, look.Size / 100f, false, false, false);
                if (fx == 0) continue;
                SetParticleFxLoopedColour(fx, look.R, look.G, look.B, false);
                _running.Add(fx);
            }
        }

        /// <summary>Uscite degli scarichi viste dall'auto; se il modello non le ha, un punto dietro in basso.</summary>
        private static List<Vector3> Pipes(int veh)
        {
            var pipes = new List<Vector3>();
            foreach (string name in Bones)
            {
                int bone = GetEntityBoneIndexByName(veh, name);
                if (bone == -1 || pipes.Count == MaxPipes) continue;
                Vector3 w = GetWorldPositionOfEntityBone(veh, bone);
                pipes.Add(GetOffsetFromEntityGivenWorldCoords(veh, w.X, w.Y, w.Z));
            }
            if (pipes.Count > 0) return pipes;
            Vector3 min = Vector3.Zero, max = Vector3.Zero;
            GetModelDimensions((uint)GetEntityModel(veh), ref min, ref max);
            pipes.Add(new Vector3(max.X * 0.5f, min.Y, min.Z + 0.35f));
            return pipes;
        }

        public void Stop()
        {
            foreach (int fx in _running) if (DoesParticleFxLoopedExist(fx)) StopParticleFxLooped(fx, false);
            _running.Clear();
        }

        public void Leave()
        {
            Stop();
            _tryUntil = 0;
            _guard.Unload();
        }
    }
}
