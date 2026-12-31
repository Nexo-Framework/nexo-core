using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>
    /// Editor della posizione degli oggetti in mano (da ENCH 2): anteprima sul proprio personaggio, visibile solo da chi la usa, con una telecamera
    /// che gira intorno. La pagina manda i valori a ogni modifica; salvare per tutti lo fa il server (admin:handSave).
    /// </summary>
    public sealed partial class NuiClient
    {
        private const string HandMenu = "handedit", OfferDict = "mp_common", OfferClip = "givetake1_a";
        private const int HandRight = 28422, HandLeft = 60309, HandLoop = 49;
        private const float OfferAt = 0.32f;

        private bool _poseOn;
        private int _handCam, _handObject, _handToken;
        private float _handAngle = 20f, _handFar = 1.3f;
        private string _handCode = "", _handModel = "", _handDict, _handClip;
        private bool _handOffer;
        private HandPose _handPose;

        private void AddHandEditor()
        {
            Callback("openMenu", (data, cb) =>
            {
                string menu = Text(data, "menu");
                bool ok = _spawned && (menu == "lab" && _mode == Ev.Lobby || menu == HandMenu && HandReady() || menu == "inventory" && BagAllowed);
                cb(ok ? Ok() : Fail(menu == HandMenu ? L.T("Mettiti in piedi, fuori da veicoli e acqua, e riprova") : L.T("Il laboratorio si apre dalla lobby")));
                if (ok) SetMenu(menu);
            });
            // code, values (HandPose), angle, distance (cm), offer = braccio disteso. Risponde model = false se il gioco non conosce quel modello.
            Callback("handPreview", (data, cb) =>
            {
                var pose = HandPose.Parse(Text(data, "values"));
                string code = Text(data, "code");
                if (_menu != HandMenu || pose == null || HandPose.Default(code) == null) { cb(Fail(L.T("Valori non validi"))); return; }
                string model = pose.Model.Length > 0 ? pose.Model : ItemProps.Of(HandPose.ItemOf(code));
                bool known = IsModelInCdimage((uint)GetHashKey(model)) && IsModelValid((uint)GetHashKey(model));
                cb(new Dictionary<string, object> { { "ok", true }, { "model", known } });
                _handAngle = Math.Max(-180, Math.Min(180, Conv.Long(data.TryGetValue("angle", out var a) ? a : null)));
                _handFar = Math.Max(60, Math.Min(300, Conv.Long(data.TryGetValue("distance", out var d) ? d : null))) / 100f;
                bool offer = data.TryGetValue("offer", out var o) && o is bool b && b;
                _handPose = pose;
                if (!_poseOn) { _poseOn = true; TriggerEvent("ench_nui:client:view", HandMenu, true); }
                if (code != _handCode || offer != _handOffer) { _handCode = code; _handOffer = offer; PlayHandPose(); }
                if (!known) { _handModel = ""; ++_handToken; RemoveHandObject(); }
                else if (model != _handModel) { _handModel = model; LoadHandObject(model); }
                else HookHandObject();
            });
            RegisterCommand("laboratorio", new Action<int, List<object>, string>((s, a, r) =>
            {
                if (_spawned && _menu == null && _mode == Ev.Lobby) SetMenu("lab");
                else SendNuiMessage(Json.Obj("action", "notify", "kind", "warn", "text", L.T("Il laboratorio si apre dalla lobby")));
            }), false);
            On.Event(EventHandlers, "onClientResourceStop", a => { if (a.Str(0) == GetCurrentResourceName()) EndHandEditor(); });
            Tick += HandEditorTick;
        }

        private static bool HandReady()
        {
            int ped = PlayerPedId();
            return !IsEntityDead(ped) && !IsPedInAnyVehicle(ped, true) && !IsPedSwimming(ped) && !IsPedRagdoll(ped);
        }

        private async void PlayHandPose()
        {
            int ped = PlayerPedId();
            StopHandPose(ped);
            string item = HandPose.ItemOf(_handCode), dict = null, clip = null;
            if (_handCode[0] == 'u') { var use = HandPose.Uses[item]; dict = use.Dict; clip = use.Clip; }
            else if (_handOffer) { dict = OfferDict; clip = OfferClip; }
            if (dict == null) return;
            string code = _handCode;
            RequestAnimDict(dict);
            for (int end = GetGameTimer() + 1500; !HasAnimDictLoaded(dict) && GetGameTimer() < end;) await Delay(10);
            if (!_poseOn || code != _handCode || !HasAnimDictLoaded(dict)) return;
            _handDict = dict;
            _handClip = clip;
            SetCurrentPedWeapon(ped, unchecked((uint)GetHashKey("WEAPON_UNARMED")), true);
            TaskPlayAnim(ped, dict, clip, 4f, -4f, -1, HandLoop, 0f, false, false, false);
        }

        private void StopHandPose(int ped)
        {
            if (_handDict == null) return;
            SetEntityAnimSpeed(ped, _handDict, _handClip, 1f);
            StopAnimTask(ped, _handDict, _handClip, 3f);
            RemoveAnimDict(_handDict);
            _handDict = null;
        }

        private async void LoadHandObject(string name)
        {
            int token = ++_handToken;
            uint model = (uint)GetHashKey(name);
            RequestModel(model);
            for (int end = GetGameTimer() + 3000; !HasModelLoaded(model) && GetGameTimer() < end;) await Delay(20);
            if (token != _handToken || !_poseOn) return;
            RemoveHandObject();
            if (!HasModelLoaded(model)) { _handModel = ""; return; }
            Vector3 at = GetEntityCoords(PlayerPedId(), true);
            _handObject = CreateObjectNoOffset(model, at.X, at.Y, at.Z, false, false, false);
            SetModelAsNoLongerNeeded(model);
            if (_handObject == 0) return;
            SetEntityCollision(_handObject, false, false);
            HookHandObject();
        }

        private void HookHandObject()
        {
            if (_handObject == 0 || !DoesEntityExist(_handObject)) return;
            int ped = PlayerPedId();
            float[] n = _handPose.N;
            AttachEntityToEntity(_handObject, ped, GetPedBoneIndex(ped, _handPose.Right ? HandRight : HandLeft), n[0], n[1], n[2], n[3], n[4], n[5], true, true, false, true, 1, true);
        }

        private void RemoveHandObject()
        {
            if (_handObject != 0 && DoesEntityExist(_handObject)) { SetEntityAsMissionEntity(_handObject, true, true); DeleteEntity(ref _handObject); }
            _handObject = 0;
        }

        /// <summary>A ogni fotogramma, solo con l'editor aperto.</summary>
        private Task HandEditorTick()
        {
            if (!_poseOn) return Delay(200);
            if (_menu != HandMenu) { EndHandEditor(); return Task.FromResult(0); }
            if (!HandReady()) { SetMenu(null); EndHandEditor(); return Task.FromResult(0); }
            int ped = PlayerPedId();
            if (_handDict != null)
            {
                if (!IsEntityPlayingAnim(ped, _handDict, _handClip, 3)) TaskPlayAnim(ped, _handDict, _handClip, 4f, -4f, -1, HandLoop, 0f, false, false, false);
                else if (_handDict == OfferDict && GetEntityAnimCurrentTime(ped, _handDict, _handClip) >= OfferAt) SetEntityAnimSpeed(ped, _handDict, _handClip, 0f);
            }
            Vector3 at = GetEntityCoords(ped, true);
            double turn = (GetEntityHeading(ped) + _handAngle) * Math.PI / 180.0;
            if (_handCam == 0)
            {
                _handCam = CreateCam("DEFAULT_SCRIPTED_CAMERA", true);
                SetCamFov(_handCam, 40f);
                CamEnd.Show(_handCam, 0);
            }
            // Un po' di lato, cosi' il personaggio non finisce sotto al pannello.
            float x = at.X - (float)Math.Sin(turn) * _handFar, y = at.Y + (float)Math.Cos(turn) * _handFar;
            float sx = (float)Math.Cos(turn) * _handFar * 0.22f, sy = (float)Math.Sin(turn) * _handFar * 0.22f;
            SetCamCoord(_handCam, x + sx, y + sy, at.Z + 0.55f);
            PointCamAtCoord(_handCam, at.X + sx, at.Y + sy, at.Z + 0.35f);
            return Task.FromResult(0);
        }

        private void EndHandEditor()
        {
            if (!_poseOn) return;
            _poseOn = false;
            ++_handToken;
            StopHandPose(PlayerPedId());
            RemoveHandObject();
            _handCode = _handModel = "";
            if (_handCam != 0)
            {
                CamEnd.Stop(_handCam, 0);
                _handCam = 0;
            }
            TriggerEvent("ench_nui:client:view", HandMenu, false);
        }
    }
}
