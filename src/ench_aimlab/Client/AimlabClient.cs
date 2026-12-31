using System.Globalization;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo;

/// <summary>
/// Aim Lab: allenamento di mira da soli. Gli esercizi partono dal menu F6.
/// Il giocatore e' fermo nella postazione con una pistola che non si scarica; i bersagli sono solo disegnati (nessuna entita')
/// e il colpo si confronta con il centro dello schermo. Regole e punteggio: AimSession.
/// </summary>
public sealed class AimlabClient : BaseScript
{
    private const int ModeCheckMs = 100;
    private const int CountdownMs = 3000;
    private const int WeaponDelayMs = 800;
    private const int FocusGraceMs = 700;
    private const int ResultMs = 15000;
    private const int TelemetryMs = 200;
    private const int RefillAt = 4;
    private const float CenterHeight = 2.3f;

    // Movimento, salto, copertura, corpo a corpo, ricarica, ingresso veicoli: solo durante un esercizio.
    // Mai 21/25/34/35/38 (regola del progetto) e mai 1/2/24 (mira e fuoco).
    private static readonly int[] BlockedControls = { 22, 23, 30, 31, 36, 44, 45, 140, 141, 142, 263, 264 };

    private enum Phase { Idle, Countdown, Running, End }

    private readonly string _bagName;
    private Phase _phase = Phase.Idle;
    private bool _inMode;
    private int _nextModeCheckAt;
    private int _phaseAt;
    private int _nextTelemetryAt;
    private string _exercise = AimExercises.Grid;
    private int _level = 1;
    private AimSession? _session;
    private int _record;
    private bool _newRecord;
    private uint _weapon;
    private bool _weaponGiven;
    private int _lastClip = -1;
    private AimRay _lastRay;
    private bool _hasLastRay;
    private float _baseZ;

    public AimlabClient()
    {
        _bagName = "player:" + GetPlayerServerId(PlayerId()).ToString(CultureInfo.InvariantCulture);
        On.Event(EventHandlers, AimlabNames.ActionEvent, a => OnAction(a.Str(0) ?? ""));
        On.Event(EventHandlers, "ench_nui:client:ready", a => Send());
        On.Event(EventHandlers, "onClientResourceStop", a => OnResourceStop(a.Str(0)));
        Tick += OnTick;
    }

    private static void Log(string message) => Debug.WriteLine("[" + "ench_aimlab" + "] " + message);

    private void OnAction(string action)
    {
        if (!_inMode) return;
        if (action == "sync") { Send(); return; }
        if (action == "stop") { Stop(); return; }
        if (!AimExercises.TryParseStart(action, out string exercise, out int level)) return;
        int ped = PlayerPedId();
        if (ped == 0 || IsEntityDead(ped) || !IsScreenFadedIn())
        {
            Notify("warn", L.T("Aspetta di essere in postazione e riprova"));
            return;
        }
        Stop();
        _exercise = exercise;
        _level = level;
        try { Begin(ped); }
        catch (Exception ex)
        {
            Log("avvio: " + ex.Message);
            Stop();
        }
    }

    // =====================================================================
    //  Ciclo di un esercizio
    // =====================================================================
    private void Begin(int ped)
    {
        float x = AimlabNames.RangeX, y = AimlabNames.RangeY;
        float ground = 0f;
        _baseZ = GetGroundZFor_3dCoord(x, y, AimlabNames.RangeZ + 3.0f, ref ground, false) && Math.Abs(ground - AimlabNames.RangeZ) < 5.0f
            ? ground
            : AimlabNames.RangeZ - 1.0f;
        ClearPedTasksImmediately(ped);
        SetEntityCoordsNoOffset(ped, x, y, _baseZ + 1.0f, false, false, false);
        SetEntityHeading(ped, AimlabNames.RangeHeading);
        FreezeEntityPosition(ped, true);
        SetGameplayCamRelativeHeading(0f);
        SetGameplayCamRelativePitch(0f, 1f);
        _weaponGiven = false;
        _lastClip = -1;
        _hasLastRay = false;
        _session = null;
        _record = ReadBest(_exercise, _level);
        _newRecord = false;
        TriggerEvent("ench_nui:client:closeMenu", "aimlab");
        SetPhase(Phase.Countdown);
    }

    /// <summary>Interrompe senza salvare nulla e lascia libero il giocatore. Si puo' chiamare sempre.</summary>
    private void Stop()
    {
        if (_phase is Phase.Countdown or Phase.Running) Release();
        _session = null;
        SetPhase(Phase.Idle);
    }

    private static void Release()
    {
        try { SetPlayerForcedAim(PlayerId(), false); } catch { /* ignora */ }
        try { FreezeEntityPosition(PlayerPedId(), false); } catch { /* ignora */ }
    }

    private void Finish(AimSession session)
    {
        Release();
        _newRecord = session.Score > _record;
        if (_newRecord)
        {
            _record = session.Score;
            try { SetResourceKvpInt(BestKey(_exercise, _level), _record); }
            catch (Exception ex) { Log("record: " + ex.Message); }
        }
        SetPhase(Phase.End);
    }

    private void SetPhase(Phase phase)
    {
        _phase = phase;
        _phaseAt = GetGameTimer();
        Send();
    }

    private Task OnTick()
    {
        int now = GetGameTimer();
        if (now >= _nextModeCheckAt)
        {
            _nextModeCheckAt = now + ModeCheckMs;
            CheckMode();
        }
        if (_phase == Phase.Idle) return Delay(ModeCheckMs);
        try { Step(now); }
        catch (Exception ex)
        {
            Log("esercizio: " + ex.Message);
            Stop();
        }
        return Task.CompletedTask;
    }

    private void CheckMode()
    {
        bool inMode;
        try
        {
            object? raw = GetStateBagValue(_bagName, Ev.BagMode);
            inMode = raw as string == AimlabNames.Mode;
        }
        catch { inMode = false; }
        if (inMode == _inMode) return;
        _inMode = inMode;
        Stop(); // azzera e avvisa la pagina sia all'ingresso sia all'uscita
    }

    private void Step(int now)
    {
        int elapsed = now - _phaseAt;
        if (_phase == Phase.End)
        {
            if (elapsed >= ResultMs) SetPhase(Phase.Idle);
            return;
        }

        int ped = PlayerPedId();
        if (ped == 0 || IsEntityDead(ped)) { Stop(); return; }
        // Un menu aperto (o la pausa) toglie il mouse: l'esercizio si annulla invece di contare a vuoto.
        bool grace = _phase == Phase.Countdown && elapsed < FocusGraceMs;
        if (!grace && (IsPauseMenuActive() || IsNuiFocused()))
        {
            Stop();
            Notify("info", L.T("Esercizio annullato"));
            return;
        }
        foreach (int control in BlockedControls) DisableControlAction(0, control, true);
        DrawFrame();

        if (_phase == Phase.Countdown)
        {
            DisablePlayerFiring(PlayerId(), true);
            if (!_weaponGiven && elapsed >= WeaponDelayMs) GiveWeapon(ped);
            if (_weaponGiven) SetPlayerForcedAim(PlayerId(), true);
            if (elapsed >= CountdownMs)
            {
                if (!HasPedGotWeapon(ped, _weapon, false))
                {
                    Stop();
                    Notify("error", L.T("La pistola non è arrivata: riprova"));
                    return;
                }
                _session = new AimSession(_exercise, _level, now, now);
                SetPhase(Phase.Running);
            }
            else SendTimed(now);
            return;
        }

        AimSession session = _session!;
        SetPlayerForcedAim(PlayerId(), true);
        if (!session.UsesShots) DisablePlayerFiring(PlayerId(), true);
        AimRay ray = ReadRay();
        if (session.Finished(now)) { Finish(session); return; }
        session.Update(now, ray);
        if (session.UsesShots && ShotFired(ped))
        {
            session.Shoot(now, _hasLastRay ? _lastRay : ray, ray);
            Send();
        }
        _lastRay = ray;
        _hasLastRay = true;
        DrawTargets(session);
        SendTimed(now);
    }

    // =====================================================================
    //  Arma e colpi
    // =====================================================================
    private void GiveWeapon(int ped)
    {
        _weaponGiven = true;
        _weapon = unchecked((uint)GetHashKey(AimlabNames.Weapon));
        RemoveAllPedWeapons(ped, true);
        GiveWeaponToPed(ped, _weapon, 250, false, true);
        SetCurrentPedWeapon(ped, _weapon, true);
    }

    /// <summary>Un colpo = il caricatore cala. Si rabbocca prima che finisca, cosi' non si ricarica mai.</summary>
    private bool ShotFired(int ped)
    {
        int clip = 0;
        if (!GetAmmoInClip(ped, _weapon, ref clip)) { _lastClip = -1; return false; }
        bool fired = _lastClip >= 0 && clip < _lastClip;
        _lastClip = clip;
        if (clip <= RefillAt)
        {
            SetPedAmmo(ped, _weapon, 250);
            SetAmmoInClip(ped, _weapon, GetMaxAmmoInClip(ped, _weapon, true));
        }
        return fired;
    }

    // =====================================================================
    //  Postazione: coordinate locali (X destra, Y alto, Z avanti) <-> mondo
    // =====================================================================
    private static void Axes(out float fx, out float fy)
    {
        float h = AimlabNames.RangeHeading * MathF.PI / 180f;
        fx = -MathF.Sin(h);
        fy = MathF.Cos(h);
    }

    private AimRay ReadRay()
    {
        Vector3 cam = GetGameplayCamCoord();
        Vector3 rot = GetGameplayCamRot(2);
        double yaw = rot.Z * Math.PI / 180.0, pitch = rot.X * Math.PI / 180.0;
        double dx = -Math.Sin(yaw) * Math.Cos(pitch), dy = Math.Cos(yaw) * Math.Cos(pitch), dz = Math.Sin(pitch);
        double ox = cam.X - AimlabNames.RangeX, oy = cam.Y - AimlabNames.RangeY;
        Axes(out float fx, out float fy);
        // destra = (fy, -fx)
        return new AimRay(ox * fy - oy * fx, cam.Z - _baseZ - CenterHeight, ox * fx + oy * fy, dx * fy - dy * fx, dz, dx * fx + dy * fy);
    }

    private void ToWorld(double right, double up, out float x, out float y, out float z)
    {
        Axes(out float fx, out float fy);
        const float d = (float)AimSession.Distance;
        x = AimlabNames.RangeX + fx * d + fy * (float)right;
        y = AimlabNames.RangeY + fy * d - fx * (float)right;
        z = _baseZ + CenterHeight + (float)up;
    }

    private void DrawTargets(AimSession session)
    {
        bool lit = session.OnTarget;
        foreach (AimTarget t in session.Targets)
        {
            ToWorld(t.X, t.Y, out float x, out float y, out float z);
            float r = (float)t.Radius;
            DrawMarker(28, x, y, z, 0f, 0f, 0f, 0f, 0f, 0f, r, r, r, lit ? 34 : 0, lit ? 240 : 225, lit ? 94 : 255, 235,
                false, false, 2, false, null!, null!, false);
        }
    }

    /// <summary>Cornice dell'area in cui compaiono i bersagli.</summary>
    private void DrawFrame()
    {
        const double w = AimSession.HalfWidth, h = AimSession.HalfHeight;
        Edge(-w, -h, w, -h);
        Edge(w, -h, w, h);
        Edge(w, h, -w, h);
        Edge(-w, h, -w, -h);
    }

    private void Edge(double x1, double y1, double x2, double y2)
    {
        ToWorld(x1, y1, out float ax, out float ay, out float az);
        ToWorld(x2, y2, out float bx, out float by, out float bz);
        DrawLine(ax, ay, az, bx, by, bz, 255, 42, 95, 230);
    }

    // =====================================================================
    //  Pagina e record (sul PC del giocatore)
    // =====================================================================
    private static string BestKey(string exercise, int level) => "aimlab_best_" + exercise + "_" + level.ToString(CultureInfo.InvariantCulture);

    private static int ReadBest(string exercise, int level)
    {
        try { return Math.Max(0, GetResourceKvpInt(BestKey(exercise, level))); }
        catch { return 0; }
    }

    private void SendTimed(int now)
    {
        if (now >= _nextTelemetryAt) Send();
    }

    private void Send()
    {
        int now = GetGameTimer();
        _nextTelemetryAt = now + TelemetryMs;
        AimSession? s = _session;
        string phase = _phase switch { Phase.Countdown => "countdown", Phase.Running => "running", Phase.End => "end", _ => "idle" };
        int timeMs = _phase switch
        {
            Phase.Countdown => Math.Max(0, CountdownMs - (now - _phaseAt)),
            Phase.Running => s?.RemainingMs(now) ?? 0,
            _ => 0,
        };
        var bests = new List<object>();
        foreach (string exercise in AimExercises.All)
            for (int level = 1; level <= AimExercises.Levels; level++)
            {
                bests.Add(exercise + ":" + level.ToString(CultureInfo.InvariantCulture));
                bests.Add(ReadBest(exercise, level));
            }
        TriggerEvent(Ev.CPush, Json.Obj("action", "aimlab", "active", _inMode, "phase", phase, "exercise", _exercise, "level", _level, "timeMs", timeMs,
            "score", s?.Score ?? 0, "hits", s?.Hits ?? 0, "shots", s?.Shots ?? 0, "lost", s?.Lost ?? 0, "accuracy", s?.Accuracy ?? 0, "avgMs", s?.AverageMs ?? 0,
            "record", _record, "newRecord", _newRecord, "bests", new Json.Raw(Json.Obj(bests.ToArray()))));
    }

    private static void Notify(string kind, string text) => TriggerEvent(Ev.CPush, Json.Obj("action", "notify", "kind", kind, "text", text));

    private void OnResourceStop(string resourceName)
    {
        if (resourceName == GetCurrentResourceName()) Stop();
    }
}
