using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo;

/// <summary>
/// Telecamera dell'auto, spenta finche' non la si accende da F10 > Visuali: sta dietro, guarda avanti alla macchina e ruota col mouse.
/// Mirando, guardando indietro o con V in prima persona torna quella di GTA.
/// </summary>
public sealed partial class CameraClient
{
    private const int CtrlLookBehind = 26, CtrlVehicleAim = 68;
    private int _carCam = -1, _carLookAt;
    private float _carYaw, _carPitch, _carTurn;

    private void CarFrame(int ped, bool wanted)
    {
        int car = wanted ? GetVehiclePedIsIn(ped, false) : 0;
        if (!_visuals.Vehicle.Enabled || car == 0 || !CanSee(ped) || GetFollowVehicleCamViewMode() == 4 || IsControlPressed(0, CtrlLookBehind)
            || IsControlPressed(0, CtrlVehicleAim) || IsPauseMenuActive()) { StopCar(); return; }
        if (_carCam == -1)
        {
            if (GetRenderingCam() != -1) return;
            _carCam = CreateCam("DEFAULT_SCRIPTED_CAMERA", true);
            if (_carCam == -1) return;
            _carTurn = GetEntityHeading(car);
            _carYaw = _carPitch = 0f;
            PlaceCar(car, 1f);
            CamEnd.Show(_carCam, 250);
        }
        else if (GetRenderingCam() != _carCam) { StopCar(); return; }
        float dt = Math.Clamp(GetFrameTime(), 0.001f, 0.1f);
        int now = GetGameTimer();
        if (!IsNuiFocused())
        {
            float x = GetControlNormal(0, CtrlLookX), y = GetControlNormal(0, CtrlLookY), speed = IsUsingKeyboard(2) ? MouseSpeed : PadSpeed * dt;
            if (MathF.Abs(x) + MathF.Abs(y) > 0.01f) _carLookAt = now;
            _carYaw = CameraMath.Wrap(_carYaw - x * speed);
            _carPitch = Math.Clamp(_carPitch - y * speed, -20f, 40f);
        }
        // Mouse fermo e auto in movimento: la visuale torna piano dietro.
        if (now - _carLookAt > 1500 && GetEntitySpeed(car) > 3f)
        {
            _carYaw -= _carYaw * CameraMath.Follow(2.5f, dt);
            _carPitch -= _carPitch * CameraMath.Follow(2.5f, dt);
        }
        PlaceCar(car, CameraMath.Follow(6f, dt));
        SetGameplayCamRelativeHeading(_carYaw); // la radio, i colpi e il ritorno alla visuale di GTA partono da qui
    }

    private void PlaceCar(int car, float follow)
    {
        CarView v = _visuals.Vehicle;
        Vector3 min = default, max = default;
        GetModelDimensions(unchecked((uint)GetEntityModel(car)), ref min, ref max);
        _carTurn = CameraMath.Wrap(_carTurn + CameraMath.Wrap(GetEntityHeading(car) - _carTurn) * follow);
        (float fx, float fy, float fz) = CameraMath.Direction(_carTurn + _carYaw, _carPitch - (float)v.Elevation);
        Vector3 at = GetEntityCoords(car, false);
        var pivot = new Vector3(at.X, at.Y, at.Z + (float)v.PivotHeight);
        float back = (max.Y - min.Y) * (float)v.LengthFactor + (float)v.Distance;
        var eye = new Vector3(pivot.X - fx * back, pivot.Y - fy * back, pivot.Z - fz * back + (float)v.Height);
        eye = KeepOutOfWalls(car, pivot, eye);
        float ahead = (float)v.LookAhead;
        SetCamCoord(_carCam, eye.X, eye.Y, eye.Z);
        PointCamAtCoord(_carCam, pivot.X + fx * ahead, pivot.Y + fy * ahead, pivot.Z + fz * ahead + (float)v.LookUp);
        SetCamFov(_carCam, (float)v.Fov);
    }

    private void StopCar()
    {
        if (_carCam == -1) return;
        int cam = _carCam;
        _carCam = -1;
        CamEnd.Stop(cam, 0);
    }
}
