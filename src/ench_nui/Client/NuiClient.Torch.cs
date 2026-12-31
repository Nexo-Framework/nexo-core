using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>
    /// Torcia del telefono: pulsante nella pagina, resta accesa anche a telefono chiuso. La luce va dove guarda il giocatore.
    /// Se il personaggio tiene il telefono davanti a sé (lo fa un modulo a parte) parte dalla mano e il braccio segue la direzione;
    /// altrimenti parte dal petto. Tenendo premuto il tasto destro la visuale si ferma: il mouse muove il telefono e la rotella fa lo zoom.
    /// Gli altri la vedono dallo state bag Ev.BagTorch, scritto dal server.
    /// </summary>
    public sealed partial class NuiClient
    {
        private const string HoldDict = "cellphone@", HoldClip = "cellphone_text_read_base";
        private const int HandBone = 28422, ShoulderRight = 40269, ShoulderLeft = 45509, ArmLeft = 3, ArmRight = 4;
        private const int TorchSendMs = 200, TorchScanMs = 500, TorchOthers = 6;
        private const float TorchSee = 60f, TorchSide = 70f, TorchReach = 0.46f;

        private sealed class Beam { public int Ped; public float Yaw, Pitch, ToYaw, ToPitch; }
        private readonly Dictionary<int, Beam> _beams = new Dictionary<int, Beam>();
        private readonly Beam _myBeam = new Beam();
        private bool _torch;
        /// <summary>Spenti mentre il tasto destro muove il telefono: visuale, colpi, corpo a corpo, cambio arma.</summary>
        private static readonly int[] HandStops = { LookX, LookY, Shoot, ZoomOut, ZoomIn, 16, 17, WheelKey, 140, 141, 142, 257, 261, 262, 263, 264 };
        private const float ZoomMax = 5f;
        private bool _handOn;
        private float _handYaw, _handPitch, _zoom = 1f, _zoomTo = 1f; // direzione rispetto al corpo; ingrandimento
        private int _zoomCam = -1;
        private string _zoomSent = "1";
        private string _torchSent = "";
        private int _torchSendAt, _torchScanAt;

        private void AddTorch()
        {
            Callback("torch", (data, cb) => { SetTorch(Flag(data, "on")); cb(new Dictionary<string, object> { { "ok", true }, { "on", _torch } }); });
            // Nessun tasto (L si premeva per sbaglio): c'è il pulsante. Il comando ha cambiato nome, così L già salvato da FiveM non lo richiama.
            RegisterCommand("ench_luce_telefono", new Action<int, List<object>, string>((s, a, r) => { if (!_outsideOpen && _spawned && _menu == null) SetTorch(!_torch); }), false);
            Tick += TorchTick;
        }

        private void SetTorch(bool on)
        {
            if (on && (!_spawned || IsEntityDead(PlayerPedId()))) on = false;
            if (on != _torch)
            {
                _torch = on;
                if (on) TorchAim(PlayerPedId(), out _myBeam.Yaw, out _myBeam.Pitch);
                TriggerEvent("ench_nui:client:torch", on);
            }
            SendNuiMessage(Json.Obj("action", "torch", "on", _torch));
        }

        private Task TorchTick()
        {
            int now = GetGameTimer(), me = PlayerPedId();
            if (_torch && (!_spawned || IsEntityDead(me))) SetTorch(false);
            bool lit = _torch && TorchFree(me);
            HandControl(me, lit && _menu == null && !_photoOn && !IsPauseMenuActive() && !IsNuiFocused() && Holding(me));
            if (lit)
            {
                TorchAim(me, out _myBeam.ToYaw, out _myBeam.ToPitch);
                _myBeam.Ped = me;
                Follow(_myBeam);
                if (_photoOn) PhotoBeam();
                else DrawBeam(_myBeam, _menu == null, 90);
            }
            TellTorch(lit, now);
            if (now >= _torchScanAt) { _torchScanAt = now + TorchScanMs; ScanTorches(me); }
            int shadow = 91;
            foreach (var pair in _beams)
            {
                ReadBeam(pair.Key, pair.Value);
                Follow(pair.Value);
                if (DoesEntityExist(pair.Value.Ped) && TorchFree(pair.Value.Ped)) DrawBeam(pair.Value, true, shadow++);
            }
            return lit || _beams.Count > 0 || _zoomCam != -1 || _zoom > 1f ? Task.FromResult(0) : Delay(100);
        }

        /// <summary>Con le mani occupate la luce si spegne da sola e poi torna.</summary>
        private static bool TorchFree(int ped)
            => !IsEntityDead(ped) && !IsPedRagdoll(ped) && !IsPedInAnyVehicle(ped, true) && !IsPedSwimming(ped) && !IsPedClimbing(ped) && !IsPedShooting(ped)
            && !IsPedInMeleeCombat(ped) && !(ped == PlayerPedId() && IsPlayerFreeAiming(PlayerId()));

        /// <summary>Dove punta: come guarda il giocatore, senza passare dietro la schiena. Col telefono in uso, davanti ai piedi.</summary>
        private void TorchAim(int ped, out float yaw, out float pitch)
        {
            float heading = GetEntityHeading(ped);
            if (_menu != null) { yaw = heading; pitch = -12f; return; }
            if (_handOn) { yaw = heading + _handYaw; pitch = _handPitch; return; }
            Vector3 look = GetFinalRenderedCamRot(2);
            yaw = heading + Limit(Turn(look.Z - heading), -TorchSide, TorchSide);
            pitch = Limit(look.X + 4f, -55f, 55f);
        }

        private static float Turn(float degrees) { degrees %= 360f; return degrees > 180f ? degrees - 360f : degrees < -180f ? degrees + 360f : degrees; }

        private static void Follow(Beam b)
        {
            float k = 1f - (float)Math.Exp(-Math.Min(GetFrameTime(), 0.1f) / 0.09f);
            b.Yaw += Turn(b.ToYaw - b.Yaw) * k;
            b.Pitch += (b.ToPitch - b.Pitch) * k;
        }

        private static Vector3 Direction(float yaw, float pitch)
        {
            double z = yaw * Math.PI / 180, x = pitch * Math.PI / 180;
            return new Vector3((float)(-Math.Sin(z) * Math.Cos(x)), (float)(Math.Cos(z) * Math.Cos(x)), (float)Math.Sin(x));
        }

        private static void DrawBeam(Beam b, bool arm, int shadow)
        {
            Vector3 dir = Direction(b.Yaw, b.Pitch), from;
            if (Holding(b.Ped))
            {
                if (arm) Reach(b.Ped, ArmRight, HandPoint(b));
                from = GetPedBoneCoords(b.Ped, HandBone, 0f, 0f, 0f) + dir * 0.12f;
            }
            else from = GetOffsetFromEntityInWorldCoords(b.Ped, 0.12f, 0.30f, 0.30f);
            DrawSpotLightWithShadow(from.X, from.Y, from.Z, dir.X, dir.Y, dir.Z, 255, 250, 236, 28f, 5f, 0f, 30f, 14f, shadow);
            DrawLightWithRange(from.X, from.Y, from.Z, 255, 250, 236, 0.7f, 0.6f);
        }

        private static bool Holding(int ped) => IsEntityPlayingAnim(ped, HoldDict, HoldClip, 3);

        /// <summary>
        /// Dove va la mano destra: davanti alla spalla, nella direzione della luce. Verso sinistra il braccio passerebbe dentro il petto:
        /// lì la mano resta avanti, si sposta solo fino a metà corpo, e a girare del tutto è la luce.
        /// </summary>
        private static Vector3 HandPoint(Beam b)
        {
            double left = Turn(b.Yaw - GetEntityHeading(b.Ped)) * Math.PI / 180, tilt = b.Pitch * Math.PI / 180;
            double x = -Math.Sin(left) * Math.Cos(tilt) * TorchReach, y = Math.Cos(left) * Math.Cos(tilt) * TorchReach, z = Math.Sin(tilt) * TorchReach - 0.04;
            if (left > 0)
            {
                double turn = Math.Min(left / 0.5, 1); // piena da circa 30 gradi
                x = Math.Max(x, -0.22);
                y = Math.Max(y, 0.42 * turn);
                double free = Math.Sqrt(Math.Max(0, 0.25 - x * x - y * y)); // il braccio non arriva oltre mezzo metro
                z = Math.Max(-free, Math.Min(free, z));
            }
            Vector3 shoulder = GetPedBoneCoords(b.Ped, ShoulderRight, 0f, 0f, 0f), zero = GetOffsetFromEntityInWorldCoords(b.Ped, 0f, 0f, 0f);
            return shoulder + GetOffsetFromEntityInWorldCoords(b.Ped, (float)x, (float)y, (float)z) - zero;
        }

        // ================================================================== tasto destro: muove il telefono, rotella: zoom
        private void HandControl(int ped, bool can)
        {
            bool hand = false;
            if (can)
            {
                DisableControlAction(0, Aiming, true); // con il telefono in mano non si mira: il tasto è suo
                hand = IsDisabledControlPressed(0, Aiming);
            }
            if (hand)
            {
                foreach (int c in HandStops) DisableControlAction(0, c, true);
                if (!_handOn)
                {
                    _handYaw = Turn(_myBeam.Yaw - GetEntityHeading(ped));
                    _handPitch = _myBeam.Pitch;
                }
                float speed = _padOn ? PhotoPad * Math.Min(GetFrameTime(), 0.1f) : PhotoMouse;
                speed /= _zoom;
                _handYaw = Limit(_handYaw - GetDisabledControlNormal(0, LookX) * speed, -TorchSide, TorchSide);
                _handPitch = Limit(_handPitch - GetDisabledControlNormal(0, LookY) * speed, -55f, 55f);
                if (IsDisabledControlJustPressed(0, ZoomIn)) _zoomTo = Math.Min(ZoomMax, _zoomTo * 1.25f);
                else if (IsDisabledControlJustPressed(0, ZoomOut)) _zoomTo = Math.Max(1f, _zoomTo / 1.25f);
            }
            else _zoomTo = 1f;
            if (_handOn != hand) TriggerEvent("ench_nui:client:hand", hand);
            _handOn = hand;
            Zoom();
        }

        /// <summary>La prima persona di ench_camera stringe la sua telecamera; sulle visuali di GTA se ne mette una uguale con meno campo.</summary>
        private void Zoom()
        {
            if (_zoom == 1f && _zoomTo == 1f && _zoomCam == -1) return;
            _zoom += (_zoomTo - _zoom) * (1f - (float)Math.Exp(-Math.Min(GetFrameTime(), 0.1f) / 0.08f));
            if (Math.Abs(_zoom - _zoomTo) < 0.01f) _zoom = _zoomTo;
            string text = _zoom.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
            if (text != _zoomSent) { _zoomSent = text; TriggerEvent("ench_nui:client:zoom", text); }
            int rendering = GetRenderingCam();
            if (_zoom == 1f || (rendering != -1 && rendering != _zoomCam)) { EndZoomCam(); return; }
            if (_zoomCam == -1)
            {
                _zoomCam = CreateCam("DEFAULT_SCRIPTED_CAMERA", true);
                if (_zoomCam == -1) return;
                SetCamNearClip(_zoomCam, 0.05f);
            }
            Vector3 at = GetGameplayCamCoord(), rot = GetGameplayCamRot(2);
            if (GetFollowPedCamViewMode() == 4) at += Direction(rot.Z, 0f) * 0.12f; // prima persona di GTA: davanti al viso, che con questa telecamera si vede
            SetCamCoord(_zoomCam, at.X, at.Y, at.Z);
            SetCamRot(_zoomCam, rot.X, rot.Y, rot.Z, 2);
            SetCamFov(_zoomCam, (float)(Math.Atan(Math.Tan(GetGameplayCamFov() * Math.PI / 360) / _zoom) * 360 / Math.PI));
            if (rendering == -1) CamEnd.Show(_zoomCam, 0);
        }

        private void EndZoomCam()
        {
            if (_zoomCam == -1) return;
            CamEnd.Stop(_zoomCam, 0);
            _zoomCam = -1;
        }

        /// <summary>Con la fotocamera aperta la torcia fa da flash fisso: illumina quello che si inquadra, il viso nei selfie.</summary>
        private void PhotoBeam()
        {
            Vector3 from = GetCamCoord(_photoCam), rot = GetCamRot(_photoCam, 2), dir = Direction(rot.Z, rot.X);
            if (_selfie) DrawSpotLight(from.X, from.Y, from.Z, dir.X, dir.Y, dir.Z, 255, 250, 236, 5f, 2f, 0f, 45f, 20f);
            else DrawSpotLight(from.X, from.Y, from.Z, dir.X, dir.Y, dir.Z, 255, 250, 236, 28f, 5f, 0f, 38f, 14f);
        }

        /// <summary>Porta la mano verso un punto. Vale per un solo fotogramma: smettendo, il braccio torna da solo all'animazione.</summary>
        private static void Reach(int ped, int arm, Vector3 to)
        {
            SetPedCanArmIk(ped, true);
            SetIkTarget(ped, arm, 0, -1, to.X, to.Y, to.Z, 1, 250, 300); // 1 = il punto è per l'osso della mano
        }

        // ================================================================== gli altri giocatori
        private void TellTorch(bool lit, int now)
        {
            if (now < _torchSendAt) return;
            string text = lit ? (int)Math.Round(_photoOn ? GetEntityHeading(PlayerPedId()) : _myBeam.Yaw) / 4 * 4 + ";" + (int)Math.Round(_photoOn ? 0f : _myBeam.Pitch) / 4 * 4 : "";
            if (text == _torchSent) return;
            _torchSent = text;
            _torchSendAt = now + TorchSendMs;
            TriggerServerEvent(Ev.Torch, text);
        }

        private static void ReadBeam(int id, Beam b)
        {
            string[] p = (GetStateBagValue("player:" + id, Ev.BagTorch) as object as string ?? "").Split(';');
            if (p.Length != 2 || !int.TryParse(p[0], out int yaw) || !int.TryParse(p[1], out int pitch)) return;
            b.ToYaw = yaw;
            b.ToPitch = pitch;
        }

        private void ScanTorches(int me)
        {
            Vector3 here = GetEntityCoords(me, false);
            var keep = new HashSet<int>();
            foreach (Player p in Players)
            {
                int ped = GetPlayerPed(p.Handle);
                if (keep.Count >= TorchOthers || ped == me || ped == 0 || !DoesEntityExist(ped)) continue;
                if (((GetStateBagValue("player:" + p.ServerId, Ev.BagTorch) as object as string) ?? "") == "") continue;
                if ((GetEntityCoords(ped, false) - here).Length() > TorchSee || !IsEntityVisible(ped)) continue;
                keep.Add(p.ServerId);
                if (_beams.TryGetValue(p.ServerId, out var known)) { known.Ped = ped; continue; }
                var b = new Beam { Ped = ped, Yaw = GetEntityHeading(ped) };
                ReadBeam(p.ServerId, b);
                b.Yaw = b.ToYaw;
                b.Pitch = b.ToPitch;
                _beams[p.ServerId] = b;
            }
            foreach (int id in new List<int>(_beams.Keys)) if (!keep.Contains(id)) _beams.Remove(id);
        }
    }
}
