using System;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>
    /// Uccisioni della Gang War: effetto di Catalyst sul corpo (lo sceglie chi uccide, da F1) e, per chi muore, cam di morte
    /// che dal corpo passa a chi l'ha ucciso, con nome, arma e distanza.
    /// </summary>
    internal sealed class KillShow
    {
        private const string KvpEffect = "uccisioni_effetto", Asset = "nexo_uccisioni", Mark = "morte_killer";
        private const int BodyMs = 1300, BoneHead = 31086;
        private readonly FxGuard _guard = new FxGuard("effetti_uccisioni", Asset);
        private string _effect = GetResourceKvpString(KvpEffect);
        private int _loadAt;

        private bool _show, _onKiller;
        private int _cam = -1, _from, _killer, _npc, _mark;
        private float _side, _far;
        private Vector3 _body;

        public KillShow(EventHandlerDictionary handlers)
        {
            if (!GangWarRules.EffectOk(_effect ?? "")) _effect = GangWarRules.Effects[0];
            On.Event(handlers, "ench_gangwar:client:killed", a => OnKilled(a.Int(0), a.Int(1), a.Str(2) ?? "", a.Int(3), a.Str(4) ?? "", a.Int(5), a.Str(6) ?? "", a.Int(7), a.Int(8), a.Int(9)));
            On.Event(handlers, "ench_gangwar:client:npcDown", a =>
            {
                int net = a.Int(0), ped = NetworkDoesNetworkIdExist(net) ? NetworkGetEntityFromNetworkId(net) : 0;
                if (ped != 0 && DoesEntityExist(ped)) Play(a.Str(1) ?? "", GetEntityCoords(ped, false), a.Int(2));
            });
            On.Event(handlers, "ench_nui:client:mod:uccisioni", a => OnPage(a.Str(0) ?? "", a.Str(1) ?? ""));
            On.Event(handlers, "ench_core:client:spawned", a => End());
        }

        public void Enter() => BaseScript.TriggerServerEvent("ench_gangwar:server:effect", _effect);

        public void Leave()
        {
            End();
            _guard.Unload();
        }

        // ------------------------------------------------------------------ scelta da F1
        private void OnPage(string what, string text)
        {
            switch (what)
            {
                case "leggi": Push(); return;
                case "scegli":
                    if (!GangWarRules.EffectOk(text)) return;
                    _effect = text;
                    SetResourceKvp(KvpEffect, text);
                    BaseScript.TriggerServerEvent("ench_gangwar:server:effect", text);
                    Push();
                    return;
                case "mostra": // gli effetti di tutti, compresa la cam di morte
                    _guard.TakeCrash();
                    _guard.Turn(text != "1");
                    Push();
                    return;
                case "prova":
                    Vector3 at = GetOffsetFromEntityInWorldCoords(PlayerPedId(), 0f, 4f, 0f);
                    Play(_effect, at, GetPlayerTeam(PlayerId()));
                    return;
            }
        }

        private void Push() => BaseScript.TriggerEvent(Ev.CPush, Json.Obj("action", "killFx", "style", _effect, "on", !_guard.Off));

        // ------------------------------------------------------------------ uccisione
        private void OnKilled(int victim, int killer, string name, int team, string weapon, int meters, string effect, int ms, int npc, int gang)
        {
            int player = GetPlayerFromServerId(victim);
            int ped = player == -1 ? 0 : GetPlayerPed(player);
            if (ped != 0 && DoesEntityExist(ped)) Play(effect, GetEntityCoords(ped, false), gang);
            if (victim != GetPlayerServerId(PlayerId()) || !IsEntityDead(PlayerPedId())) return;

            int bone = 0;
            bool head = (killer != 0 || npc != 0) && GetPedLastDamageBone(PlayerPedId(), ref bone) && bone == BoneHead;
            BaseScript.TriggerEvent(Ev.CPush, Json.Obj("action", "deathCam", "card", new Json.Raw(Json.Obj(
                "by", name, "team", team, "weapon", weapon, "meters", meters, "head", head, "ms", ms))));
            End(false);
            Start(killer, npc);
        }

        /// <summary>L'effetto parte da terra, sotto al punto dato, col colore della gang di chi e' caduto.</summary>
        private void Play(string effect, Vector3 at, int gang)
        {
            if (Array.IndexOf(GangWarRules.Effects, effect) < 0) return;
            float ground = 0f, z = GetGroundZFor_3dCoord(at.X, at.Y, at.Z + 0.6f, ref ground, false) && Math.Abs(ground - at.Z) < 3f ? ground : at.Z - 0.9f;
            string name = "uccisione_" + effect;
            if (!_guard.Use(name)) return;
            float[] tint = GangWarRules.Tint(gang);
            SetParticleFxNonLoopedColour(tint[0], tint[1], tint[2]);
            StartParticleFxNonLoopedAtCoord(name, at.X, at.Y, z, 0f, 0f, 0f, 1f, false, false, false);
        }

        // ------------------------------------------------------------------ cam di morte
        private void Start(int killer, int npc)
        {
            if (GetRenderingCam() != -1) return; // la telecamera e' di un altro script: resta la sua, la scheda si vede lo stesso
            BaseScript.TriggerEvent("ench_nui:client:view", "morte", true); // prima persona e visuali speciali si fermano
            _show = true;
            _onKiller = false;
            _killer = killer;
            _npc = npc;
            _from = GetGameTimer();
            _body = GetEntityCoords(PlayerPedId(), false);
            _far = 0f;
            _cam = CreateCam("DEFAULT_SCRIPTED_CAMERA", true);
            if (_cam == -1) { End(false); return; }
            SetCamFov(_cam, 50f);
            Step();
            if (_cam != -1) CamEnd.Show(_cam, 300);
        }

        private int KillerPed()
        {
            int player = _killer == 0 ? -1 : GetPlayerFromServerId(_killer);
            int ped = player != -1 ? GetPlayerPed(player) : _npc != 0 && NetworkDoesNetworkIdExist(_npc) ? NetworkGetEntityFromNetworkId(_npc) : 0;
            return ped != 0 && DoesEntityExist(ped) && ped != PlayerPedId() && !IsEntityDead(ped) ? ped : 0;
        }

        /// <summary>Ogni fotogramma durante la Gang War.</summary>
        public void Step()
        {
            int now = GetGameTimer();
            if (now > _loadAt)
            {
                _loadAt = now + 1000;
                if (_guard.TakeCrash())
                    BaseScript.TriggerEvent(Ev.CPush, Json.Obj("action", "notify", "kind", "info", "text", L.T("Il gioco si era chiuso durante un effetto delle uccisioni: li ho spenti. Si riaccendono da F1, Effetti uccisioni")));
                _guard.Load();
            }
            if (!_show) return;
            if (!IsEntityDead(PlayerPedId())) { End(); return; }

            int killer = now - _from > BodyMs ? KillerPed() : 0;
            if (killer == 0) { OnBody(now); return; }
            if (!_onKiller) TurnToKiller(killer);

            bool car = IsPedInAnyVehicle(killer, false);
            Vector3 aim = GetEntityCoords(killer, false) + new Vector3(0f, 0f, car ? 0.6f : 0.45f);
            SetFocusPosAndVel(aim.X, aim.Y, aim.Z, 0f, 0f, 0f); // chi spara da lontano: il mondo si carica intorno a lui
            Orbit(aim, _side + (now - _from - BodyMs) * 0.018f, car ? 7f : 2.9f, car ? 1.8f : 0.45f, killer);
        }

        private void OnBody(int now)
        {
            if (_onKiller) { _onKiller = false; StopMark(); ClearFocus(); _far = 0f; } // e' uscito o e' morto: si torna sul corpo
            _body = GetEntityCoords(PlayerPedId(), false);
            Orbit(_body, GetEntityHeading(PlayerPedId()) + (now - _from) * 0.02f, 3.2f, 1.7f, PlayerPedId());
        }

        private void TurnToKiller(int killer)
        {
            _onKiller = true;
            _far = 0f;
            _side = GetEntityHeading(killer) + 65f; // di tre quarti davanti: si vedono viso e arma
            if (!_guard.Use(Mark)) return;
            _mark = StartParticleFxLoopedOnEntity(Mark, killer, 0f, 0f, -0.95f, 0f, 0f, 0f, 1f, false, false, false);
        }

        /// <summary>Gira intorno al punto; davanti a un muro si avvicina invece di attraversarlo.</summary>
        private void Orbit(Vector3 aim, float degrees, float distance, float up, int skip)
        {
            double a = degrees * Math.PI / 180.0;
            var way = new Vector3((float)Math.Cos(a) * distance, (float)Math.Sin(a) * distance, up);
            bool hit = false;
            Vector3 end = Vector3.Zero, normal = Vector3.Zero;
            int thing = 0;
            Vector3 eye = aim + way;
            int probe = StartExpensiveSynchronousShapeTestLosProbe(aim.X, aim.Y, aim.Z, eye.X, eye.Y, eye.Z, 1 | 16, skip, 4);
            GetShapeTestResult(probe, ref hit, ref end, ref normal, ref thing);
            float want = hit ? Math.Max(0.25f, (end - aim).Length() / way.Length() - 0.12f) : 1f;
            _far = _far == 0f || want < _far ? want : Math.Min(want, _far + GetFrameTime() * 0.8f);
            eye = aim + way * _far;
            SetCamCoord(_cam, eye.X, eye.Y, eye.Z);
            PointCamAtCoord(_cam, aim.X, aim.Y, aim.Z);
        }

        private void StopMark()
        {
            if (_mark != 0 && DoesParticleFxLoopedExist(_mark)) StopParticleFxLooped(_mark, false);
            _mark = 0;
        }

        private void End(bool card = true)
        {
            if (card) BaseScript.TriggerEvent(Ev.CPush, Json.Obj("action", "deathCam", "card", null));
            StopMark();
            if (_onKiller) ClearFocus();
            _onKiller = false;
            if (_cam != -1)
            {
                CamEnd.Stop(_cam, 0);
                _cam = -1;
            }
            if (_show) BaseScript.TriggerEvent("ench_nui:client:view", "morte", false);
            _show = false;
        }
    }
}
