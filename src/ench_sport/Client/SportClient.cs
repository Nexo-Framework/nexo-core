using System.Text.Json;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo;

/// <summary>
/// Calcio, lato client: palla al piede, passaggio, tiro caricato, tuffo del portiere, scivolata, linee del campo e divise.
/// Gol, uscite e falli li decide il server. Forze e tempi vengono dal calcio di ENCH 2; le animazioni sono quelle di GTA.
/// </summary>
public sealed class SportClient : BaseScript
{
    // Tasti di GTA (letti anche dal pad): E/L1, tasto destro/L2, Q/RB, F/Y, H, SHIFT/A.
    private const int Pass = 38, Shoot = 25, Dive = 44, Tackle = 23, Power = 74, Sprint = 21, Left = 34, Right = 35;
    private const double PassForce = 18, ShotMin = 20, ShotMax = 45, ZPass = 0.05, ZShot = 0.25, ZLob = 0.55, Spin = 0.22;
    private const double DribbleRange = 1.2, DribbleFactor = 1.05, AskRange = 2.6;
    private const int ChargeMs = 1100, PassBurst = 420, ShotBurst = 380, DribbleMs = 80, AskMs = 250, PowerCooldown = 25000;
    private const string KickDict = "melee@unarmed@streamed_core", KickClip = "kick_close_c", JoyDict = "rcmfanatic1celebrate", JoyClip = "celebrate";

    private sealed class Push { public double X, Y, Z; public int Burst; }

    private readonly KeeperBot _bot = new();
    private SportView? _view;
    private Pitch _pitch = Pitch.Training;
    private bool _on, _frozen;
    private int _ball, _net, _tuned, _blip, _kit = -1, _kitPed;
    private int _chargeAt, _dribbleAt, _askAt, _helloAt, _touchAt, _diveAt, _diveUntil, _tackleAt, _powerAt, _powerUntil, _pushAt;
    private int _diveSide;
    private bool _saved = true;
    private readonly List<string> _dots = new();
    private Push? _kick;
    private string _sent = "", _touchKind = "";

    public SportClient()
    {
        _on = GetStateBagValue("player:" + GetPlayerServerId(PlayerId()), Ev.BagMode) as object as string == SportNames.Mode;
        On.Event(EventHandlers, Ev.CMode, a => { if (a.Str(0) == SportNames.Mode) Enter(); else Leave(); });
        On.Event(EventHandlers, SportNames.CState, a => State(a.Str(0) ?? ""));
        On.Event(EventHandlers, SportNames.CBall, a => BallTo(a.Float(0), a.Float(1), a.Float(2), a.Bool(3)));
        On.Event(EventHandlers, SportNames.CPlace, a => Place(a.Float(0), a.Float(1), a.Float(2), a.Float(3)));
        On.Event(EventHandlers, SportNames.CTackled, a => { if (_on) SetPedToRagdoll(PlayerPedId(), a.Int(0), a.Int(0) + 200, 0, true, true, false); });
        On.Event(EventHandlers, SportNames.CScored, a => { if (_on && (a.Int(0) == 0 ? _view?.Phase == SportPhase.Training : a.Int(0) == GetPlayerServerId(PlayerId()))) Play(JoyDict, JoyClip, 2600, 0); });
        On.Event(EventHandlers, "ench_nui:client:ready", a => _sent = "");
        On.Event(EventHandlers, "onClientResourceStop", a => { if (a.Str(0) == GetCurrentResourceName()) Leave(); });
        Tick += OnTick;
    }

    private void Enter()
    {
        _on = true;
        _sent = "";
        if (_blip != 0) return;
        _blip = AddBlipForCoord((float)Pitch.CenterX, (float)Pitch.CenterY, (float)Pitch.GroundZ);
        SetBlipSprite(_blip, 459);
        SetBlipColour(_blip, 2);
        BeginTextCommandSetBlipName("STRING");
        AddTextComponentSubstringPlayerName(L.T("Calcio"));
        EndTextCommandSetBlipName(_blip);
    }

    private void Leave()
    {
        if (_blip != 0) { RemoveBlip(ref _blip); _blip = 0; }
        if (_frozen) { FreezeEntityPosition(PlayerPedId(), false); _frozen = false; }
        _bot.Remove();
        if (_on) TriggerEvent(Ev.CPush, Json.Obj("action", "sport", "show", false));
        _on = false;
        _view = null;
        _kick = null;
        _chargeAt = 0;
        _ball = _net = 0;
        _kit = -1;
    }

    // ------------------------------------------------------------------ dal server
    private void State(string json)
    {
        SportView? v = null;
        try { v = JsonSerializer.Deserialize<SportView>(json); } catch (JsonException) { }
        if (v == null) return;
        if (_view == null || v.Net != _net) { _net = v.Net; _ball = 0; }
        _pitch = v.Phase == SportPhase.Training ? Pitch.Training : Pitch.For(v.Size);
        _view = v;
        if (v.Phase != SportPhase.Training) _bot.Remove();
    }

    private void Place(float x, float y, float z, float h)
    {
        if (!_on) return;
        int ped = PlayerPedId();
        ClearPedTasksImmediately(ped);
        SetEntityCoords(ped, x, y, z, false, false, false, false);
        SetEntityHeading(ped, h);
        SetGameplayCamRelativeHeading(0f);
    }

    private void BallTo(float x, float y, float z, bool still)
    {
        _kick = null;
        _chargeAt = 0;
        int ball = Ball();
        if (ball == 0 || !NetworkHasControlOfEntity(ball)) return;
        SetEntityVelocity(ball, 0f, 0f, 0f);
        SetEntityAngularVelocity(ball, 0f, 0f, 0f);
        SetEntityCoordsNoOffset(ball, x, y, z, false, false, false);
        FreezeEntityPosition(ball, still);
        if (!still) ActivatePhysics(ball);
    }

    private int Ball()
    {
        if (_ball != 0 && DoesEntityExist(_ball)) return _ball;
        _ball = _net != 0 && NetworkDoesNetworkIdExist(_net) ? NetworkGetEntityFromNetworkId(_net) : 0;
        if (_ball != 0 && !DoesEntityExist(_ball)) _ball = 0;
        return _ball;
    }

    // ------------------------------------------------------------------ fotogramma
    private Task OnTick()
    {
        if (!_on) return Delay(500);
        On.Try("calcio", Frame);
        return Task.CompletedTask;
    }

    private void Frame()
    {
        int now = GetGameTimer(), ped = PlayerPedId();
        if (_view == null)
        {
            if (now >= _helloAt) { _helloAt = now + 4000; TriggerServerEvent(SportNames.SHello); }
            return;
        }
        if (_blip == 0) Enter();
        bool alive = !IsEntityDead(ped);
        Dress(ped);
        Lines();
        Names();
        DisableControlAction(0, 24, true);  // pugni
        DisableControlAction(0, 140, true);
        DisableControlAction(0, 141, true);
        DisableControlAction(0, 142, true);
        DisableControlAction(0, 257, true);
        DisableControlAction(0, Tackle, true); // F non fa salire in auto
        DisableControlAction(0, Shoot, true);  // il tasto destro carica il tiro, non mira
        DisableControlAction(0, Dive, true);   // Q non cerca un riparo

        bool wait = _view.Phase == SportPhase.Kickoff;
        if (wait != _frozen) { _frozen = wait; FreezeEntityPosition(ped, wait); }

        int ball = Ball();
        if (ball != 0) Tune(ball);
        bool mine = _view.Turn < 0 || _view.Turn == _view.Team;
        bool live = _view.Phase == SportPhase.Play || _view.Phase == SportPhase.Training || _view.Phase == SportPhase.SetPiece;
        if (ball != 0 && alive && live) Feet(now, ped, ball, mine);
        else { _chargeAt = 0; _kick = null; }
        if (_view.Phase == SportPhase.Training) _bot.Update(now, ball, _pitch);
        PowerRun(now, ped);
        if (now >= _pushAt) { _pushAt = now + 80; Hud(now); }
    }

    private void Feet(int now, int ped, int ball, bool mine)
    {
        Vector3 me = GetEntityCoords(ped, true), at = GetEntityCoords(ball, true);
        double dist = Vector3.Distance(me, at);
        bool free = !IsNuiFocused() && !IsPauseMenuActive() && !IsPedRagdoll(ped) && !IsPedInAnyVehicle(ped, false);
        if (mine && dist <= AskRange && now - _askAt >= AskMs)
        {
            _askAt = now;
            if (!NetworkHasControlOfEntity(ball)) NetworkRequestControlOfEntity(ball);
        }
        if (_kick != null)
        {
            if (now > _kick.Burst + 350) _kick = null;
            else if (now <= _kick.Burst && NetworkHasControlOfEntity(ball)) Force(ball, _kick.X, _kick.Y, _kick.Z);
        }
        Save(now, ped, ball, me, at);
        if (!free) { _chargeAt = 0; return; }

        bool near = mine && dist <= SportNames.ControlRange;
        if (near && IsControlJustPressed(0, Pass)) Kick(now, ped, ball, at, "pass", 0, false, 0);
        if (near && _chargeAt == 0 && _kick == null && IsDisabledControlJustPressed(0, Shoot)) _chargeAt = now;
        if (_chargeAt != 0)
        {
            if (!near) _chargeAt = 0;
            else if (IsDisabledControlJustReleased(0, Shoot))
            {
                double power = Math.Min(1, (now - _chargeAt) / (double)ChargeMs);
                _chargeAt = 0;
                Kick(now, ped, ball, at, "shot", power, IsControlPressed(0, Sprint), Side());
            }
        }
        if (IsDisabledControlJustPressed(0, Dive)) TryDive(now, ped, me, at);
        if (IsDisabledControlJustPressed(0, Tackle) && _view!.Phase == SportPhase.Play) Slide(now, ped, ball, dist);

        // Palla al piede: piccoli tocchi nella direzione della corsa.
        if (!mine || _view!.Phase == SportPhase.SetPiece || _chargeAt != 0 || _kick != null || now - _dribbleAt < DribbleMs) return;
        float speed = GetEntitySpeed(ped);
        if (speed < 0.7f || dist > DribbleRange || at.Z - Pitch.GroundZ > 1.1 || !NetworkHasControlOfEntity(ball)) return;
        _dribbleAt = now;
        Vector3 f = Forward(ped);
        Force(ball, f.X * speed * DribbleFactor, f.Y * speed * DribbleFactor, 0);
        Touch(now, "dribble");
    }

    private static Vector3 Forward(int ped)
    {
        double r = GetEntityHeading(ped) * Math.PI / 180;
        return new Vector3((float)-Math.Sin(r), (float)Math.Cos(r), 0f);
    }

    private static int Side()
    {
        if (IsUsingKeyboard(0)) return (IsControlPressed(0, Right) ? 1 : 0) - (IsControlPressed(0, Left) ? 1 : 0);
        float x = GetControlNormal(0, 30);
        return x > 0.5f ? 1 : x < -0.5f ? -1 : 0;
    }

    private static void Force(int ball, double x, double y, double z) => ApplyForceToEntity(ball, 0, (float)x, (float)y, (float)z, 0f, 0f, 0f, 0, false, true, true, false, true);

    private void Tune(int ball)
    {
        if (_tuned == ball) return;
        _tuned = ball;
        SetObjectPhysicsParams(ball, 1f, 1f, 0.99f, 0.16f, 0f, 0.96f, 0.22f, 0f, 0.03f, 6f, 1f);
        SetEntityDynamic(ball, true);
        SetEntityHasGravity(ball, true);
        ActivatePhysics(ball);
    }

    private void Touch(int now, string kind)
    {
        if (kind == _touchKind && now - _touchAt < 150) return;
        _touchAt = now;
        _touchKind = kind;
        if (_view!.Phase != SportPhase.Training) TriggerServerEvent(SportNames.STouch, kind);
    }

    private void Kick(int now, int ped, int ball, Vector3 at, string kind, double power, bool lob, int curve)
    {
        if (!NetworkHasControlOfEntity(ball)) NetworkRequestControlOfEntity(ball);
        Tune(ball);
        FreezeEntityPosition(ball, false);
        Vector3 f = Forward(ped);
        bool pass = kind == "pass";
        double force = pass ? PassForce : ShotMin + (ShotMax - ShotMin) * power;
        if (!pass && now < _powerUntil) { force *= 1.35; _powerUntil = 0; }
        // A destra (D) la palla gira a destra: l'effetto e' una spinta di lato.
        double x = f.X * force + f.Y * curve * force * Spin, y = f.Y * force - f.X * curve * force * Spin;
        int burst = pass ? PassBurst : ShotBurst;
        _kick = new Push { X = x, Y = y, Z = force * (pass ? ZPass : lob ? ZLob : ZShot), Burst = now + burst };
        double roll = force * burst / 1000.0 * 2.2;
        SetEntityAngularVelocity(ball, (float)(-f.Y * roll), (float)(f.X * roll), curve * -9f);
        Play(KickDict, KickClip, 450, 48);
        Touch(now, kind);
    }

    private async void Play(string dict, string clip, int ms, int flag)
    {
        RequestAnimDict(dict);
        for (int i = 0; i < 40 && !HasAnimDictLoaded(dict); i++) await Delay(25);
        if (HasAnimDictLoaded(dict) && _on) TaskPlayAnim(PlayerPedId(), dict, clip, 8f, -8f, ms, flag, 0f, false, false, false);
    }

    // ------------------------------------------------------------------ portiere e contrasti
    private void TryDive(int now, int ped, Vector3 me, Vector3 ball)
    {
        if (now < _diveAt || Vector3.Distance(me, ball) > 14f || !_pitch.InBox(Pitch.Local(me.X, me.Y, me.Z), _view!.Team)) return;
        _diveAt = now + 1500;
        _diveSide = Side();
        _diveUntil = now + (_diveSide != 0 ? 680 : 420);
        _saved = false;
        Vector3 f = Forward(ped);
        float x = f.X * 0.3f + f.Y * _diveSide, y = f.Y * 0.3f - f.X * _diveSide;
        if (_diveSide != 0) { SetPedToRagdoll(ped, 680, 830, 0, true, true, false); SetEntityVelocity(ped, x * 6f, y * 6f, 1.4f); }
        else SetEntityVelocity(ped, x * 1.2f, y * 1.2f, 0f);
    }

    private void Save(int now, int ped, int ball, Vector3 me, Vector3 at)
    {
        if (_saved) return;
        if (now > _diveUntil) { _saved = true; return; }
        double reach = _diveSide != 0 ? 1.5 : 1.15, x = at.X - me.X, y = at.Y - me.Y;
        if (Math.Abs(at.Z - (me.Z + 0.4)) > 2.2 || x * x + y * y > reach * reach) return;
        _saved = true;
        if (!NetworkHasControlOfEntity(ball)) NetworkRequestControlOfEntity(ball);
        int sign = _view!.Team == SportNames.Red ? 1 : -1; // verso il centro del campo
        bool held = _diveSide == 0 && GetEntitySpeed(ball) <= 7f;
        double force = held ? 9 : 26;
        SetEntityVelocity(ball, 0f, 0f, 0f);
        _kick = new Push { X = Pitch.DX * sign * force, Y = Pitch.DY * sign * force, Z = force * (held ? 0.12 : 0.3), Burst = now + 300 };
        Touch(now, "save");
    }

    private void Slide(int now, int ped, int ball, double dist)
    {
        if (now < _tackleAt) return;
        _tackleAt = now + 1500;
        _chargeAt = 0;
        Vector3 f = Forward(ped);
        SetPedToRagdoll(ped, 450, 600, 0, true, true, false);
        SetEntityVelocity(ped, f.X * 6.5f, f.Y * 6.5f, 0f);
        if (dist <= 2.0)
        {
            if (!NetworkHasControlOfEntity(ball)) NetworkRequestControlOfEntity(ball);
            _kick = new Push { X = f.X * 9, Y = f.Y * 9, Z = 0.4, Burst = now + 200 };
            Touch(now, "tackle");
        }
        TriggerServerEvent(SportNames.STackle);
    }

    /// <summary>H prepara un tiro piu' forte e uno scatto breve; poi si ricarica.</summary>
    private void PowerRun(int now, int ped)
    {
        if (IsControlJustPressed(0, Power) && now >= _powerAt && !IsNuiFocused()) { _powerAt = now + PowerCooldown; _powerUntil = now + 5000; }
        if (now < _powerUntil) { SetPedMoveRateOverride(ped, 1.15f); RestorePlayerStamina(PlayerId(), 1f); }
    }

    // ------------------------------------------------------------------ campo, divise, nomi
    private void Lines()
    {
        double l = _pitch.HalfL, w = _pitch.HalfW;
        Line(-l, -w, 0.07, l, -w, 0.07, 255, 255, 255, 190);
        Line(-l, w, 0.07, l, w, 0.07, 255, 255, 255, 190);
        Line(-l, -w, 0.07, -l, w, 0.07, 255, 255, 255, 190);
        Line(l, -w, 0.07, l, w, 0.07, 255, 255, 255, 190);
        Line(0, -w, 0.07, 0, w, 0.07, 255, 255, 255, 190);
        Goal(-1, 230, 57, 70);
        Goal(1, 29, 127, 224);
    }

    private void Goal(int side, int r, int g, int b)
    {
        double s = side * _pitch.HalfL, back = side * (_pitch.HalfL + Pitch.GoalDepth), h = _pitch.GoalHalf, z = _pitch.GoalHeight;
        Line(s, -h, 0.09, s, -h, z, r, g, b, 245);
        Line(s, h, 0.09, s, h, z, r, g, b, 245);
        Line(s, -h, z, s, h, z, r, g, b, 245);
        foreach (double t in new[] { -h, h }) { Line(s, t, z, back, t, 0.05, r, g, b, 120); Line(s, t, 0.05, back, t, 0.05, r, g, b, 120); }
        Line(back, -h, 0.05, back, h, 0.05, r, g, b, 120);
    }

    private static void Line(double s1, double t1, double z1, double s2, double t2, double z2, int r, int g, int b, int a)
    {
        Pitch.World(s1, t1, out float x1, out float y1);
        Pitch.World(s2, t2, out float x2, out float y2);
        DrawLine(x1, y1, (float)(Pitch.GroundZ + z1), x2, y2, (float)(Pitch.GroundZ + z2), r, g, b, a);
    }

    /// <summary>Maglia e pantaloncini della squadra, solo su questo vestito: alla comparsa in un'altra modalita' torna il tuo.</summary>
    private void Dress(int ped)
    {
        if (_kit == _view!.Team && _kitPed == ped) return;
        _kit = _view.Team;
        _kitPed = ped;
        int model = GetEntityModel(ped);
        bool male = model == GetHashKey("mp_m_freemode_01");
        if (!male && model != GetHashKey("mp_f_freemode_01")) return;
        int away = _kit == SportNames.Blue ? 1 : 0;
        SetPedComponentVariation(ped, 3, 15, 0, 0);
        SetPedComponentVariation(ped, 8, 15, 0, 0);
        SetPedComponentVariation(ped, 11, male ? 146 : 141, away * 2, 0);
        SetPedComponentVariation(ped, 4, male ? 61 : 64, away, 0);
        SetPedComponentVariation(ped, 6, male ? 34 : 35, away, 0);
        SetPedComponentVariation(ped, 9, 0, 0, 0);
    }

    /// <summary>Triangolino del colore della squadra sopra gli altri, e uno giallo sul pallone lontano.</summary>
    private void Names()
    {
        int me = PlayerPedId();
        _dots.Clear();
        foreach (Player p in Players)
        {
            int ped = GetPlayerPed(p.Handle);
            if (ped == 0 || ped == me || !DoesEntityExist(ped)) continue;
            int id = p.ServerId;
            bool blue = _view!.Blues.Contains(id);
            if (!blue && !_view.Reds.Contains(id)) continue;
            Vector3 c = GetEntityCoords(ped, true);
            Dot(blue ? "blue" : "red", c);
            DrawMarker(2, c.X, c.Y, c.Z + 1.25f, 0f, 0f, 0f, 180f, 0f, 0f, 0.22f, 0.22f, 0.18f, blue ? 29 : 230, blue ? 127 : 57, blue ? 224 : 70, 190, false, true, 2, false, null!, null!, false);
        }
        Dot("me", GetEntityCoords(me, true));
        int ball = Ball();
        if (ball == 0) return;
        Vector3 b = GetEntityCoords(ball, true);
        Dot("ball", b);
        if (Vector3.Distance(b, GetEntityCoords(me, true)) > 6f) DrawMarker(2, b.X, b.Y, b.Z + 0.6f, 0f, 0f, 0f, 180f, 0f, 0f, 0.25f, 0.25f, 0.25f, 250, 204, 21, 200, true, true, 2, false, null!, null!, false);
    }

    /// <summary>Punto della mappa del campo: 0..100 dalla porta rossa alla blu e da un lato all'altro.</summary>
    private void Dot(string kind, Vector3 at)
    {
        Mark m = Pitch.Local(at.X, at.Y, at.Z);
        double x = Math.Round(50 + m.S / _pitch.HalfL * 50), y = Math.Round(50 - m.T / _pitch.HalfW * 50);
        _dots.Add(Json.Obj("k", kind, "x", (int)Math.Clamp(x, 0, 100), "y", (int)Math.Clamp(y, 0, 100)));
    }

    private void Hud(int now)
    {
        double power = _chargeAt == 0 ? -1 : Math.Round(Math.Min(1, (now - _chargeAt) / (double)ChargeMs), 2);
        string json = Json.Obj("action", "sport", "show", true, "phase", _view!.Phase, "team", _view.Team, "size", _view.Size, "red", _view.Red, "blue", _view.Blue,
            "seconds", _view.Seconds, "wait", _view.Wait, "note", _view.Note, "mine", _view.Turn == _view.Team, "shots", _view.Shots, "points", _view.Points, "record", _view.Record,
            "radar", Json.Arr(_dots), "power", power, "boost", now < _powerUntil ? -1 : Math.Max(0, (int)Math.Ceiling((_powerAt - now) / 1000.0)));
        if (json == _sent) return;
        _sent = json;
        TriggerEvent(Ev.CPush, json);
    }
}
