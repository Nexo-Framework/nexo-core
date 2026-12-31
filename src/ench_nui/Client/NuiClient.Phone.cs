using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>
    /// GPS e fotocamera del telefono. Il GPS manda la posizione solo con l'app aperta. La fotocamera mette una telecamera al posto
    /// dell'obiettivo: la pagina disegna il mirino, cattura l'immagine e la tiene sul PC del giocatore. Nessuna foto passa dal server.
    /// </summary>
    public sealed partial class NuiClient
    {
        private const string PhotoDict = "cellphone@self", PhotoClip = "selfie";
        private const int Shoot = 24, Aiming = 25, ZoomOut = 14, ZoomIn = 15;
        private const float FovBack = 50f, FovSelfie = 58f, FovMin = 12f, FovSelfieMin = 34f, FovMax = 62f, FovSelfieMax = 72f, PhotoMouse = 6f, PhotoPad = 110f;
        private const int LookFast = 2 | 16 | 32 | 2048; // si gira in fretta, collo libero, anche se il punto è fuori vista
        /// <summary>Con la fotocamera aperta si può solo camminare e parlare.</summary>
        private static readonly int[] PhotoKeeps = { 21, 30, 31, 32, 33, 34, 35, 249 };

        private bool _gpsOn, _photoOn, _selfie, _photoClipOn;
        private string _lastGps = "", _lastPhoto = "";
        private int _nextGps, _photoCam = -1, _photoPed, _photoShots, _photoLookAt;
        private const float SelfieArm = 0.60f, SelfieFar = 0.66f, SelfieNear = 0.40f; // dalla spalla all'obiettivo; dal viso all'obiettivo
        private int _selfieArm, _selfieArmAt;
        private float _photoYaw, _photoPitch, _photoFov;

        private static bool Flag(IDictionary<string, object> data, string key) => data.TryGetValue(key, out var v) && v is bool b && b;

        private void AddPhone()
        {
            Callback("gps", (data, cb) => { cb(Ok()); _gpsOn = _menu == "phone" && Flag(data, "on"); _lastGps = ""; });
            // Tocco sulla mappa del telefono: segnaposto e percorso di GTA. Senza "on" lo toglie.
            Callback("gpsPin", (data, cb) =>
            {
                cb(Ok());
                if (!Flag(data, "on")) { DeleteWaypoint(); return; }
                long x = Conv.Long(data.TryGetValue("x", out var a) ? a : null), y = Conv.Long(data.TryGetValue("y", out var b) ? b : null);
                if (Math.Abs(x) < 10000 && Math.Abs(y) < 10000) SetNewWaypoint(x, y);
            });
            Callback("photoMode", (data, cb) =>
            {
                if (!Flag(data, "on")) { EndPhoto(); cb(Ok()); return; }
                string no = StartPhoto();
                cb(no == null ? Ok() : Fail(no));
            });
            Callback("photoFlip", (data, cb) => { cb(Ok()); FlipPhoto(); });
            Callback("photoZoom", (data, cb) => { cb(Ok()); ZoomPhoto(Flag(data, "closer")); });
            // Solo l'esito, per capire dalla console F8 se la cattura funziona: mai l'immagine.
            Callback("photoResult", (data, cb) =>
            {
                cb(Ok());
                string text = Text(data, "text");
                Debug.WriteLine("[ench_nui] foto: " + (text.Length > 120 ? text.Substring(0, 120) : text));
            });
            Tick += PhoneTick;
        }

        private Task PhoneTick()
        {
            if (_photoOn) PhotoFrame();
            if (_gpsOn && _menu != "phone") _gpsOn = false;
            if (_gpsOn && GetGameTimer() >= _nextGps) SendGps();
            return _photoOn ? Task.FromResult(0) : Delay(50);
        }

        private void SendGps()
        {
            _nextGps = GetGameTimer() + 200;
            int ped = PlayerPedId(), blip = GetFirstBlipInfoId(8);
            Vector3 pos = GetEntityCoords(ped, false), pin = blip != 0 ? GetBlipInfoIdCoord(blip) : new Vector3(0f, 0f, 0f);
            string json = Json.Obj("action", "gps", "x", (int)Math.Round(pos.X), "y", (int)Math.Round(pos.Y), "heading", (int)Math.Round(GetEntityHeading(ped)) % 360,
                "pin", blip != 0, "pinX", (int)Math.Round(pin.X), "pinY", (int)Math.Round(pin.Y));
            if (json == _lastGps) return;
            _lastGps = json;
            SendNuiMessage(json);
        }

        // ================================================================== fotocamera
        private string StartPhoto()
        {
            if (_photoOn) return null;
            if (_menu != "phone") return L.T("La fotocamera non si apre. Riprova.");
            int ped = PlayerPedId();
            if (IsEntityDead(ped) || IsPedInAnyVehicle(ped, true) || IsPedRagdoll(ped) || IsPedSwimming(ped)) return L.T("La fotocamera si usa solo a piedi.");
            TriggerEvent("ench_nui:client:view", "foto", true); // prima persona e visuali speciali si fermano
            _photoCam = CreateCam("DEFAULT_SCRIPTED_CAMERA", false);
            if (_photoCam == -1) { TriggerEvent("ench_nui:client:view", "foto", false); return L.T("La fotocamera non si apre. Riprova."); }
            _photoOn = true;
            _photoPed = ped;
            _selfie = _photoClipOn = false;
            _photoYaw = _photoPitch = 0f;
            _photoFov = FovBack;
            SetCamNearClip(_photoCam, 0.05f);
            PlacePhoto(ped);
            SetCamActive(_photoCam, true);
            CamEnd.Show(_photoCam, 0);
            SetNuiFocus(true, false); // la tastiera resta alla pagina, il mouse torna al gioco
            SetNuiFocusKeepInput(true);
            SendPhoto();
            return null;
        }

        private void EndPhoto()
        {
            if (!_photoOn) return;
            _photoOn = false;
            CamEnd.Stop(_photoCam, 0);
            _photoCam = -1;
            if (DoesEntityExist(_photoPed)) { StopSelfie(); TaskClearLookAt(_photoPed); }
            RemoveAnimDict(PhotoDict);
            TriggerEvent("ench_nui:client:view", "foto", false);
            if (_menu == "phone") SetNuiFocus(true, true);
            SetNuiFocusKeepInput(_keepInput); // dopo SetNuiFocus, che lo azzera
            SendPhoto();
        }

        private void StopSelfie()
        {
            if (_photoClipOn) StopAnimTask(_photoPed, PhotoDict, PhotoClip, 3f);
            _photoClipOn = false;
        }

        private void FlipPhoto()
        {
            if (!_photoOn) return;
            _selfie = !_selfie;
            _photoYaw = _photoPitch = 0f;
            _photoFov = _selfie ? FovSelfie : FovBack;
            if (_selfie) RequestAnimDict(PhotoDict);
            else StopSelfie();
            SendPhoto();
        }

        private void ZoomPhoto(bool closer)
        {
            if (!_photoOn) return;
            _photoFov = Math.Max(_selfie ? FovSelfieMin : FovMin, Math.Min(_selfie ? FovSelfieMax : FovMax, _photoFov * (closer ? 0.88f : 1f / 0.88f)));
            SendPhoto();
        }

        /// <summary>Ogni frame con la fotocamera aperta.</summary>
        private void PhotoFrame()
        {
            int ped = PlayerPedId();
            if (ped != _photoPed || _menu != "phone" || IsEntityDead(ped) || IsPedInAnyVehicle(ped, true) || IsPedRagdoll(ped)) { EndPhoto(); return; }
            DisableAllControlActions(0);
            foreach (int c in PhotoKeeps) EnableControlAction(0, c, true);
            HideHudAndRadarThisFrame();
            if (!_selfie) SetEntityLocallyInvisible(ped);
            else if (!_photoClipOn && HasAnimDictLoaded(PhotoDict))
            {
                _photoClipOn = true;
                _selfieArm = 0;
                _selfieArmAt = GetGameTimer() + 600;
                TaskPlayAnim(ped, PhotoDict, PhotoClip, 3f, 3f, -1, 49, 0f, false, false, false);
            }

            if (!_padOn)
            {
                if (IsDisabledControlJustPressed(0, Shoot)) { _photoShots++; SendPhoto(); }
                if (IsDisabledControlJustPressed(0, Aiming)) FlipPhoto();
                if (IsDisabledControlJustPressed(0, ZoomIn)) ZoomPhoto(true);
                else if (IsDisabledControlJustPressed(0, ZoomOut)) ZoomPhoto(false);
            }

            float x = GetDisabledControlNormal(0, LookX), y = GetDisabledControlNormal(0, LookY);
            if (_padOn && Math.Abs(x) < 0.12f) x = 0f;
            if (_padOn && Math.Abs(y) < 0.12f) y = 0f;
            float speed = (_padOn ? PhotoPad * Math.Min(GetFrameTime(), 0.1f) : PhotoMouse) * _photoFov / FovBack; // con lo zoom la mano è più ferma
            if (_selfie)
            {
                // Finché il braccio ci arriva gira la telecamera, poi si volta tutto il personaggio.
                float want = _photoYaw - x * speed;
                _photoYaw = Limit(want, -50f, 50f);
                if (want != _photoYaw) SetEntityHeading(ped, GetEntityHeading(ped) + want - _photoYaw);
            }
            else if (x != 0f) SetEntityHeading(ped, GetEntityHeading(ped) - x * speed); // gira il personaggio: camminando si va dove si inquadra
            _photoPitch = Limit(_photoPitch - y * speed, _selfie ? -25f : -75f, _selfie ? 35f : 75f);
            PlacePhoto(ped);
        }

        private static float Limit(float v, float min, float max) => v < min ? min : v > max ? max : v;

        private void PlacePhoto(int ped)
        {
            Vector3 eye;
            float heading = GetEntityHeading(ped), pitch = _photoPitch;
            if (_selfie)
            {
                // Obiettivo davanti al viso, dove arriva il braccio; il mouse lo fa girare attorno al personaggio, viso e braccio lo seguono.
                double side = _photoYaw * Math.PI / 180 + 0.22, tilt = _photoPitch * Math.PI / 180;
                Vector3 face = GetOffsetFromEntityInWorldCoords(ped, 0f, 0.02f, 0.64f);
                float far = SelfieDistance(side, tilt);
                eye = Around(ped, side, tilt, far);
                if (Blocked(ped, face, eye)) eye = Around(ped, side, tilt, SelfieNear * 0.85f);
                Vector3 look = face - eye;
                heading = (float)(Math.Atan2(-look.X, look.Y) * 180 / Math.PI);
                pitch = (float)(Math.Asin(Limit(look.Z / Math.Max(look.Length(), 0.0001f), -1f, 1f)) * 180 / Math.PI);
                int now = GetGameTimer();
                if (now >= _photoLookAt)
                {
                    _photoLookAt = now + 150;
                    TaskLookAtCoord(ped, eye.X, eye.Y, eye.Z, 900, LookFast, 3);
                }
                if (_photoClipOn && now >= _selfieArmAt)
                {
                    if (_selfieArm == 0) _selfieArm = GetPedBoneCoords(ped, 18905, 0f, 0f, 0f).Z > GetPedBoneCoords(ped, 57005, 0f, 0f, 0f).Z + 0.05f ? ArmLeft : ArmRight; // la mano alzata dall'animazione
                    Reach(ped, _selfieArm, eye - look * 0.05f + new Vector3(0f, 0f, -0.11f)); // il polso sta sotto l'obiettivo, fuori dall'inquadratura
                }
            }
            else eye = GetOffsetFromEntityInWorldCoords(ped, 0f, 0.28f, 0.66f);
            SetCamCoord(_photoCam, eye.X, eye.Y, eye.Z);
            SetCamRot(_photoCam, pitch, 0f, heading, 2);
            SetCamFov(_photoCam, _photoFov);
        }

        /// <summary>Quanto può stare lontano l'obiettivo dal viso senza che il braccio si stacchi dal telefono.</summary>
        private static float SelfieDistance(double side, double tilt)
        {
            float near = SelfieNear, far = SelfieFar;
            for (int i = 0; i < 8; i++)
            {
                double d = (near + far) / 2, flat = Math.Cos(tilt) * d;
                double x = Math.Sin(side) * flat - 0.17, y = 0.02 + Math.Cos(side) * flat, z = 0.14 + Math.Sin(tilt) * d; // spalla destra: 0,17 0 0,50
                if (x * x + y * y + z * z > SelfieArm * SelfieArm) far = (float)d; else near = (float)d;
            }
            return near;
        }

        private static Vector3 Around(int ped, double side, double tilt, float far)
            => GetOffsetFromEntityInWorldCoords(ped, (float)(Math.Sin(side) * Math.Cos(tilt)) * far, 0.02f + (float)(Math.Cos(side) * Math.Cos(tilt)) * far, 0.64f + (float)Math.Sin(tilt) * far);

        private static bool Blocked(int ped, Vector3 from, Vector3 to)
        {
            bool hit = false;
            Vector3 end = default, normal = default;
            int entity = 0;
            GetShapeTestResult(StartExpensiveSynchronousShapeTestLosProbe(from.X, from.Y, from.Z, to.X, to.Y, to.Z, 1 | 16, ped, 4), ref hit, ref end, ref normal, ref entity);
            return hit;
        }

        private void SendPhoto()
        {
            string json = Json.Obj("action", "photo", "on", _photoOn, "selfie", _selfie, "zoom", _photoOn ? (int)Math.Round((_selfie ? FovSelfie : FovBack) / _photoFov * 10f) : 10, "shots", _photoShots);
            if (json == _lastPhoto) return;
            _lastPhoto = json;
            SendNuiMessage(json);
        }
    }
}
