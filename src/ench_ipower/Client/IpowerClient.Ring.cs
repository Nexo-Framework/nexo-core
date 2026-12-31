using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo;

/// <summary>Gara a RB Ring, lato client: cancelli al neon come in Moto Sprint e ritorno in pista. Giri, tempi e posizioni li decide il server.</summary>
public sealed partial class IpowerClient
{
    private const int BackEveryMs = 3000;
    private readonly List<RaceGate.Quad> _quads = new();
    private readonly PadButton _padBack = new(PadButton.View, 500); // tenuto: un tocco resta il cambio di visuale
    private RaceGate? _gate, _gateAfter;
    private string _gateKey = string.Empty;
    private int _nextBackAt, _blipAfter;

    private void RegisterRing() => Bind("ench_ipower_rimetti", L.T("NEXO iPower: rimetti l'auto in pista (RB Ring)"), "BACK", BackOnTrack);

    private static bool IsRing(DuelMatchView? duel) => duel is { Format: DuelNames.FormatRing, Race: not null };

    private void BackOnTrack()
    {
        int now = GetGameTimer();
        if (!IsRing(_duel) || !DuelRunning || now < _nextBackAt || !FreeInput) return;
        int car = _duelCar != 0 ? FromNet(_duelCar) : 0;
        if (car == 0 || GetVehiclePedIsIn(PlayerPedId(), false) != car || _duel!.Race!.Back is not { Length: 4 } b) return;
        _nextBackAt = now + BackEveryMs;
        RequestCollisionAtCoord((float)b[0], (float)b[1], (float)b[2]);
        SetEntityCoords(car, (float)b[0], (float)b[1], (float)b[2], false, false, false, false);
        SetEntityHeading(car, (float)b[3]);
        SetEntityVelocity(car, 0f, 0f, 0f);
        SetVehicleOnGroundProperly(car);
        SetVehicleFixed(car);
        SetVehicleEngineOn(car, true, true, false);
        ResetGears();
    }

    private void DrawRing(DuelMatchView duel)
    {
        DuelRaceView race = duel.Race!;
        if (duel.Target is not { Length: 4 } t || race.From is not { Length: 2 } from || race.After is not { Length: 3 } after)
        {
            ClearRing();
            ClearDuelBlip();
            return;
        }
        string key = race.Lap + ":" + duel.Step;
        if (key != _gateKey)
        {
            if (_gateKey.Length > 0) PlaySoundFrontend(-1, "CHECKPOINT_NORMAL", "HUD_MINI_GAME_SOUNDSET", true);
            ClearRing();
            _gateKey = key;
            float x = (float)t[0], y = (float)t[1], z = (float)t[2], radius = (float)t[3], ax = (float)after[0], ay = (float)after[1];
            _gate = new RaceGate(x, y, z, (float)from[0], (float)from[1], race.Finish ? x : ax, race.Finish ? y : ay, radius, race.Finish ? RaceGate.Look.Finish : RaceGate.Look.Next);
            if (!race.Finish)
            {
                _gateAfter = new RaceGate(ax, ay, (float)after[2], x, y, ax, ay, radius, race.FinishAfter ? RaceGate.Look.AfterFinish : RaceGate.Look.After);
                _blipAfter = AddBlipForCoord(ax, ay, (float)after[2]);
                SetBlipColour(_blipAfter, race.FinishAfter ? 1 : 3);
                SetBlipScale(_blipAfter, 0.6f);
            }
        }
        Blip("g" + key, () => AddBlipForCoord((float)t[0], (float)t[1], (float)t[2]), race.Finish ? 1 : 3);
        Vector3 cam = GetGameplayCamCoord();
        _quads.Clear();
        _gateAfter?.Build(_quads, cam.X, cam.Y, 0f);
        _gate?.Build(_quads, cam.X, cam.Y, GetGameTimer() % 60000 / 1000f);
        GateDraw.All(_quads);
    }

    private void ClearRing()
    {
        _gate = _gateAfter = null;
        _gateKey = string.Empty;
        if (_blipAfter != 0 && DoesBlipExist(_blipAfter)) RemoveBlip(ref _blipAfter);
        _blipAfter = 0;
    }
}
