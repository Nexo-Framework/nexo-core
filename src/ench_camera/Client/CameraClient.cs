using System.Globalization;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo;

/// <summary>
/// Visuali del giocatore: prima persona a piedi con corpo visibile e mira dietro il mirino (tasto I), visuale dall'alto di
/// GTA alle origini e telecamera dell'auto (CarCamera). La visuale e' agganciata al personaggio dal motore di gioco e la visuale
/// nascosta di GTA punta su cio' che sta al centro dello schermo: camminata e colpi seguono quella.
/// </summary>
public sealed partial class CameraClient : BaseScript
{
    private const string Resource = "ench_camera";
    private const string OnKvp = "ench_camera_on", DotKvp = "ench_camera_dot", SightKvp = "ench_camera_sight_";

    private const int HeadBone = 31086;
    private const int EaseMs = 350, TakeOverGraceMs = 700, ModeCheckMs = 200, LookMs = 250, LostAimMs = 500;
    private const float MouseSpeed = 8f, PadSpeed = 180f, MinPitch = -65f, MaxPitch = 50f;
    private const float EyeForward = 0.14f, EyeUp = 0.08f, HeadMotion = 0.35f, BodyTurnAngle = 55f;
    private const float WalkFov = 72f, AimRange = 150f, LostAimAngle = 6f, MaxEyeFromHead = 0.75f;

    // Controlli letti o spenti SOLO in prima persona. Il tasto di accensione e' il keybind "enchvista" (default I):
    // V (controllo 0, INPUT_NEXT_CAMERA) resta di GTA e non viene letto ne' disabilitato qui.
    // Mai spenti 1/2/24/25 (mira e fuoco).
    private const int CtrlLookX = 1, CtrlLookY = 2, CtrlAim = 25;
    // Solo durante la regolazione dei mirini: frecce, Pag su/giu', Canc; 27 = telefono GTA sulla freccia su.
    private const int CtrlPhone = 27, CtrlUp = 172, CtrlDown = 173, CtrlLeft = 174, CtrlRight = 175, CtrlPageUp = 10, CtrlPageDown = 11, CtrlDelete = 178;
    private static readonly int[] TuneControls = { CtrlPhone, CtrlUp, CtrlDown, CtrlLeft, CtrlRight, CtrlPageUp, CtrlPageDown, CtrlDelete };

    private readonly string _bagName;
    private readonly HashSet<string> _holds = new();
    private readonly Dictionary<uint, Sight> _weaponSights = new();
    private readonly Dictionary<string, Sight> _groupSights = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<uint, Sight?> _ownSights = new();
    /// <summary>Valori salvati da F10 > Visuali, uguali per tutti.</summary>
    private Visuals _visuals = new();
    private readonly Dictionary<uint, Sight> _weaponAdmin = new();
    private int _topCam = -1;
    /// <summary>Arma che l'admin sta regolando: si vede subito il mirino.</summary>
    private uint _tryWeapon;
    private bool _tryTop;

    private string _mode = string.Empty;
    private int _nextModeAt, _helloAt;
    private bool _known;
    private bool _on, _dot, _tuning;
    private bool _wasInVehicle;
    private bool _told;

    private int _cam = -1, _camSince;
    /// <summary>Ingrandimento chiesto da ench_nui (torcia, tasto destro e rotella).</summary>
    private float _zoom = 1f;
    /// <summary>Il mouse sta muovendo il telefono: lo sguardo resta fermo, qualunque risorsa giri prima nel fotogramma.</summary>
    private bool _hand;
    private float _yaw, _pitch, _fov, _ads, _kick;
    private int _lostSince, _nextLookAt;
    private bool _followGame, _reportedFollow;
    private bool _hasHead, _hasSightEye;
    private Vector3 _headLocal, _sightEye;

    public CameraClient()
    {
        _bagName = "player:" + GetPlayerServerId(PlayerId()).ToString(CultureInfo.InvariantCulture);
        _on = GetResourceKvpInt(OnKvp) == 1;
        _dot = GetResourceKvpInt(DotKvp) == 1;
        LoadSights();
        On.Event(EventHandlers, CameraNames.Hold, a => OnHold(a.Str(0) ?? "", a.Str(1) ?? ""));
        On.Event(EventHandlers, CameraNames.View, a => OnHold(a.Str(0) ?? "", a.Bool(1) ? "1" : "0"));
        On.Event(EventHandlers, CameraNames.Zoom, a => _zoom = float.TryParse(a.Str(0), NumberStyles.Float, CultureInfo.InvariantCulture, out float z) ? Math.Clamp(z, 1f, 6f) : 1f);
        On.Event(EventHandlers, CameraNames.Hand, a => _hand = a.Bool(0));
        On.Event(EventHandlers, CameraNames.CVisuals, a => { _known = true; Apply(Visuals.Read(a.Str(0))); PushEditor(); });
        On.Event(EventHandlers, CameraNames.CSaved, a => TriggerEvent(Ev.CPush, Json.Obj("action", "visualsSaved", "ok", a.Bool(0), "text", a.Str(1) ?? "")));
        On.Event(EventHandlers, "ench_nui:client:mod:camera", a => OnEditor(a.Str(0) ?? "", a.Str(1) ?? ""));
        On.Event(EventHandlers, "ench_nui:client:menu", a => { if (a.Str(0) != "admin") EndTry(); });
        CamEnd.Listen(EventHandlers);
        On.Event(EventHandlers, "onClientResourceStop", a => OnResourceStop(a.Str(0) ?? ""));
        RegisterCommand("enchvista", new Action<int, List<object>, string>((_, _, _) => Toggle(!_on)), false);
        // V resta il cambio visuale di GTA: la nostra ha un tasto suo, che si cambia nelle impostazioni di FiveM.
        RegisterKeyMapping("enchvista", L.T("NEXO: prima persona con mirino"), "keyboard", "I");
        RegisterCommand("enchpunto", new Action<int, List<object>, string>((_, _, _) => ToggleDot()), false);
        RegisterCommand("enchmira", new Action<int, List<object>, string>((_, _, _) => ToggleTuning()), false);
        Tick += OnTick;
    }

    private static void Log(string message) => Debug.WriteLine("[" + Resource + "] " + message);

    private static void Notify(string kind, string message) => TriggerEvent(Ev.CPush, Json.Obj("action", "notify", "kind", kind, "text", message));

    // =====================================================================
    //  Accordi con gli altri script
    // =====================================================================
    /// <summary>Un altro script (telefono, menu di pausa) chiede o restituisce la visuale. Tutto testo: i numeri si perdono fra risorse.</summary>
    private void OnHold(string reason, string state)
    {
        if (string.IsNullOrEmpty(reason)) return;
        if (state == "1") _holds.Add(reason);
        else _holds.Remove(reason);
    }

    private void OnResourceStop(string name)
    {
        if (name == GetCurrentResourceName()) { StopView(instant: true); StopTopDown(instant: true); StopCar(); }
        else if (name == "ench_nui") { _holds.Clear(); _zoom = 1f; _hand = false; EndTry(); } // chi teneva la visuale non c'e' piu'
    }

    private void Toggle(bool on)
    {
        if (on && CameraModes.TopDown(_mode))
        {
            Notify("info", L.T("In questa modalità la visuale è fissa dall'alto."));
            return;
        }
        if (on && !CameraModes.FirstPerson(_mode))
        {
            Notify("info", L.T("In questa modalità la prima persona è spenta."));
            return;
        }
        _on = on;
        SetResourceKvpInt(OnKvp, on ? 1 : 0);
    }

    private void ToggleDot()
    {
        _dot = !_dot;
        SetResourceKvpInt(DotKvp, _dot ? 1 : 0);
        Notify("info", _dot ? L.T("Mirino di GTA visibile in mira.") : L.T("Mirino di GTA nascosto in mira."));
    }

    private void ToggleTuning()
    {
        _tuning = !_tuning;
        Notify("info", _tuning
            ? L.T("Regolazione mirino: mira e usa le frecce, Pag su/giù avvicina e allontana, Canc azzera. Ripeti enchmira per finire.")
            : L.T("Regolazione mirino chiusa: le modifiche sono salvate."));
    }

    // =====================================================================
    //  Ciclo
    // =====================================================================
    private Task OnTick()
    {
        try { Update(); }
        catch (Exception ex)
        {
            // Mai lasciare il giocatore con la visuale ferma: si torna a quella di GTA.
            Log("ERRORE visuale: " + ex.Message);
            _on = false;
            try { StopView(instant: true); StopTopDown(); StopCar(); } catch { /* gia' segnalato */ }
        }
        // A piedi con la visuale di GTA non c'e' niente da muovere: si guarda ogni tanto se serve.
        bool idle = _cam == -1 && _topCam == -1 && _carCam == -1 && !_told && !_wasInVehicle && !_tryTop && !CameraModes.TopDown(_mode);
        return idle ? Delay(50) : Task.CompletedTask;
    }

    private void Update()
    {
        int now = GetGameTimer();
        if (now >= _nextModeAt)
        {
            _nextModeAt = now + ModeCheckMs;
            _mode = ReadMode();
            if (!_known && now >= _helloAt) { _helloAt = now + 5000; TriggerServerEvent(CameraNames.SHello); }
        }

        int ped = PlayerPedId();
        bool allowed = CameraModes.FirstPerson(_mode);
        bool inVehicle = ped != 0 && IsPedInAnyVehicle(ped, true);

        // GTA alle origini: una sola visuale, fissa dall'alto. Anche l'anteprima di F10 passa di qui.
        if (CameraModes.TopDown(_mode) || _tryTop)
        {
            if (_cam != -1) StopView(instant: false);
            StopCar();
            _wasInVehicle = inVehicle;
            if (_holds.Count == 0 && CanSee(ped))
            {
                DisableControlAction(0, 0, true); // V: cambio visuale GTA
                DisableControlAction(0, 1, true); // mouse look X
                DisableControlAction(0, 2, true); // mouse look Y
                UpdateTopDown(ped);
            }
            else StopTopDown();
            return;
        }
        StopTopDown();

        bool first = _on && allowed && !inVehicle;
        // La terza persona di un altro script (nexo_visuali) si ferma finche' c'e' la nostra prima persona.
        if (first != _told) { _told = first; TriggerEvent(CameraNames.First, first); }

        CarFrame(ped, inVehicle && !first && _holds.Count == 0);
        // In auto la prima persona e' quella di GTA: si sceglie una volta, salendo se la visuale custom e' accesa.
        if (inVehicle && !_wasInVehicle && _on && allowed) SetFollowVehicleCamViewMode(4);
        _wasInVehicle = inVehicle;

        if (!first || _holds.Count > 0 || !CanSee(ped)) { StopView(instant: false); return; }

        uint weapon = unchecked((uint)GetSelectedPedWeapon(ped));
        string group = SightTable.Group(unchecked((uint)GetWeapontypeGroup(weapon)));
        bool aiming = group.Length > 0 && (IsPlayerFreeAiming(PlayerId()) || IsControlPressed(0, CtrlAim)) && !IsPedReloading(ped);
        // Anteprima live dall'Editor Visuali (Armi): forza la mira con il mirino in modifica per far vedere subito l'effetto.
        bool weaponPreview = group.Length > 0 && weapon == _tryWeapon;
        if (weaponPreview) aiming = true;

        // Cecchino: l'ottica la disegna la visuale di GTA, la nostra si fa da parte finche' si mira.
        if (group == "sniper" && aiming && !weaponPreview) { StopView(instant: true); return; }

        if (!KeepView(ped, now)) return;
        float dt = Math.Clamp(GetFrameTime(), 0.001f, 0.1f);
        Look(dt);
        Place(ped, weapon, group, aiming, dt);
        PointGame(ped, now, aiming);
        TurnBody(ped, now, aiming);
        if (!_dot) HideHudComponentThisFrame(14);
        if (_tuning) Tune(weapon, group, aiming, dt);
    }

    private string ReadMode() => GetStateBagValue(_bagName, Ev.BagMode) as object as string ?? string.Empty;

    private static bool CanSee(int ped)
        => ped != 0 && !IsEntityDead(ped) && !IsPedRagdoll(ped) && IsScreenFadedIn()
        && !IsPedInParachuteFreeFall(ped) && GetPedParachuteState(ped) <= 0;

    // =====================================================================
    //  Accensione e spegnimento
    // =====================================================================
    private bool KeepView(int ped, int now)
    {
        int rendering = GetRenderingCam();
        if (_cam != -1)
        {
            if (rendering == _cam || now - _camSince < TakeOverGraceMs) return true;
            CamEnd.Stop(_cam, 0); // un altro script ha preso la visuale: gli si lascia
            _cam = -1;
        }
        if (rendering != -1) return false; // sl_camera sta uscendo oppure c'e' un'altra telecamera: si aspetta

        Vector3 rot = GetGameplayCamRot(2);
        _yaw = rot.Z;
        _pitch = Math.Clamp(rot.X, MinPitch, MaxPitch);
        _fov = WalkFov;
        _ads = 0f;
        _kick = 0f;
        _hasHead = _hasSightEye = _followGame = false;
        _lostSince = 0;
        _cam = CreateCam("DEFAULT_SCRIPTED_CAMERA", true);
        if (_cam == -1) return false;
        _camSince = now;
        SetCamNearClip(_cam, 0.04f);
        SetFollowPedCamViewMode(1); // sotto serve la terza persona di GTA: la sua prima persona cambierebbe le pose
        Place(ped, 0, string.Empty, false, 0.016f);
        CamEnd.Show(_cam, EaseMs);
        return true;
    }

    private void StopView(bool instant)
    {
        if (_cam == -1) return;
        int cam = _cam;
        _cam = -1;
        CamEnd.Stop(cam, instant ? 0 : EaseMs);
        TaskClearLookAt(PlayerPedId());
    }

    // =====================================================================
    //  Visuale dall'alto - GTA alle origini (modalita' 1400)
    // =====================================================================
    /// <summary>Telecamera fissa sopra il giocatore (o l'auto), nord in alto come in GTA 1. Parametri in data/visuali.json (topdown).</summary>
    private void UpdateTopDown(int ped)
    {
        if (_topCam == -1)
        {
            if (GetRenderingCam() != -1) return;
            _topCam = CreateCam("DEFAULT_SCRIPTED_CAMERA", true);
            if (_topCam == -1) return;
            SetCamNearClip(_topCam, 0.5f);
            SetCamFov(_topCam, (float)_visuals.Topdown.Fov);
            PlaceTopDown(ped);
            CamEnd.Show(_topCam, 250);
        }
        else
        {
            int rendering = GetRenderingCam();
            if (rendering != _topCam)
            {
                if (rendering != -1) return; // un'altra visuale e' ancora sulla scena: si aspetta
                SetCamActive(_topCam, true);
                CamEnd.Show(_topCam, 250);
            }
            SetCamFov(_topCam, (float)_visuals.Topdown.Fov);
            PlaceTopDown(ped);
        }
        // La visuale nascosta di GTA guarda a nord: W/A/S/D seguono lo schermo (alto = nord), come nel primo GTA.
        SetGameplayCamRelativeHeading(CameraMath.Wrap(0f - GetEntityHeading(ped)));
    }

    private void PlaceTopDown(int ped)
    {
        if (_topCam == -1) return;
        int veh = GetVehiclePedIsIn(ped, false);
        Vector3 pos = veh != 0 ? GetEntityCoords(veh, false) : GetEntityCoords(ped, false);
        SetCamCoord(_topCam, pos.X, pos.Y, pos.Z + (float)_visuals.Topdown.Height);
        SetCamRot(_topCam, (float)_visuals.Topdown.Tilt, 0f, 0f, 2);
    }

    private void StopTopDown(bool instant = false)
    {
        if (_topCam == -1) return;
        int cam = _topCam;
        _topCam = -1;
        try
        {
            CamEnd.Stop(cam, instant ? 0 : 200);
        }
        catch (Exception ex) { Log("chiusura visuale dall'alto: " + ex.Message); }
    }

    // =====================================================================
    //  Sguardo e posizione
    // =====================================================================
    private void Look(float dt)
    {
        if (_followGame)
        {
            Vector3 rot = GetGameplayCamRot(2);
            _yaw = rot.Z;
            _pitch = rot.X;
        }
        else if (!_hand && !IsNuiFocused() && !IsPauseMenuActive())
        {
            float x = GetControlNormal(0, CtrlLookX), y = GetControlNormal(0, CtrlLookY);
            float speed = IsUsingKeyboard(2) ? MouseSpeed : PadSpeed * dt;
            speed *= _fov / WalkFov; // piu' zoom, piu' precisione
            _yaw = CameraMath.Wrap(_yaw - x * speed);
            _pitch = Math.Clamp(_pitch - y * speed, MinPitch, MaxPitch);
        }
        if (IsPedShooting(PlayerPedId())) _kick = Math.Min(_kick + 0.7f, 2f); // solo l'immagine: il colpo resta al centro
        _kick -= _kick * CameraMath.Follow(12f, dt);
    }

    private void Place(int ped, uint weapon, string group, bool aiming, float dt)
    {
        (float fx, float fy, _) = CameraMath.Direction(_yaw, 0f);
        Vector3 head = GetPedBoneCoords(ped, HeadBone, 0f, 0f, 0f);
        Vector3 local = GetOffsetFromEntityGivenWorldCoords(ped, head.X, head.Y, head.Z);
        if (!_hasHead) { _headLocal = local; _hasHead = true; }
        // La base segue piano la testa, sopra resta una parte del suo movimento: si sente il passo senza far venire la nausea.
        _headLocal += (local - _headLocal) * CameraMath.Follow(9f, dt);
        float motion = HeadMotion * (1f - 0.7f * _ads);
        Vector3 calm = _headLocal + (local - _headLocal) * motion;
        Vector3 eye = GetOffsetFromEntityInWorldCoords(ped, calm.X, calm.Y, calm.Z) + new Vector3(fx * EyeForward, fy * EyeForward, EyeUp);

        Sight sight = SightFor(weapon, group);
        bool hasSight = false;
        Vector3 sightWorld = default;
        if (group.Length > 0 && (aiming || _ads > 0.01f)) hasSight = TrySightEye(ped, sight, head, out sightWorld);
        if (hasSight)
        {
            Vector3 l = GetOffsetFromEntityGivenWorldCoords(ped, sightWorld.X, sightWorld.Y, sightWorld.Z);
            _sightEye = _hasSightEye ? _sightEye + (l - _sightEye) * CameraMath.Follow(30f, dt) : l;
        }
        _hasSightEye = hasSight;

        float target = aiming && hasSight ? 1f : 0f;
        _ads += (target - _ads) * CameraMath.Follow(10f, dt);
        if (_ads < 0.005f && target == 0f) _ads = 0f;
        float blend = hasSight ? CameraMath.SmoothStep(_ads) : 0f;
        if (blend > 0f) eye += (GetOffsetFromEntityInWorldCoords(ped, _sightEye.X, _sightEye.Y, _sightEye.Z) - eye) * blend;

        eye = KeepOutOfWalls(ped, head, eye);
        Vector3 at = GetOffsetFromEntityGivenWorldCoords(ped, eye.X, eye.Y, eye.Z);
        float walk = _zoom <= 1f ? WalkFov : 2f * MathF.Atan(MathF.Tan(WalkFov * MathF.PI / 360f) / _zoom) * 180f / MathF.PI;
        _fov += ((aiming && hasSight ? sight.Fov : walk) - _fov) * CameraMath.Follow(10f, dt);
        AttachCamToEntity(_cam, ped, at.X, at.Y, at.Z, true);
        SetCamRot(_cam, _pitch + _kick, 0f, _yaw, 2);
        SetCamFov(_cam, _fov);
    }

    /// <summary>Occhio sulla linea della canna: la canna si legge dall'arma stessa, quindi vale anche per le armi aggiunte.</summary>
    private static bool TrySightEye(int ped, Sight sight, Vector3 head, out Vector3 eye)
    {
        eye = default;
        int weapon = GetCurrentPedWeaponEntityIndex(ped);
        if (weapon == 0 || !DoesEntityExist(weapon)) return false;
        float side = 0f, up = 0.05f;
        int bone = GetEntityBoneIndexByName(weapon, "gun_muzzle");
        if (bone != -1)
        {
            Vector3 m = GetWorldPositionOfEntityBone(weapon, bone);
            Vector3 l = GetOffsetFromEntityGivenWorldCoords(weapon, m.X, m.Y, m.Z);
            side = l.Y;
            up = l.Z;
        }
        eye = GetOffsetFromEntityInWorldCoords(weapon, sight.Back, side + sight.Side, up + sight.Up);
        return Vector3.DistanceSquared(eye, head) < MaxEyeFromHead * MaxEyeFromHead; // arma fuori posto: si resta agli occhi
    }

    private static Vector3 KeepOutOfWalls(int ped, Vector3 head, Vector3 eye)
    {
        Vector3 path = eye - head;
        float length = path.Length();
        if (length < 0.02f) return eye;
        Vector3 dir = path * (1f / length);
        if (!Probe(ped, head, head + dir * (length + 0.10f), 1 | 16, out Vector3 hit)) return eye;
        float free = Math.Max(0f, (hit - head).Length() - 0.10f);
        return head + dir * Math.Min(free, length);
    }

    private static bool Probe(int ped, Vector3 from, Vector3 to, int flags, out Vector3 end)
    {
        bool hit = false;
        Vector3 normal = default;
        end = default;
        int entity = 0;
        int probe = StartExpensiveSynchronousShapeTestLosProbe(from.X, from.Y, from.Z, to.X, to.Y, to.Z, flags, ped, 4);
        GetShapeTestResult(probe, ref hit, ref end, ref normal, ref entity);
        return hit;
    }

    // =====================================================================
    //  Colpi, corpo e testa
    // =====================================================================
    /// <summary>Punta la visuale nascosta di GTA su cio' che sta al centro dello schermo: da li' partono camminata e colpi.</summary>
    private void PointGame(int ped, int now, bool aiming)
    {
        if (_followGame) return;
        Vector3 cam = GetGameplayCamCoord();
        float yaw = _yaw, pitch = _pitch;
        if (aiming)
        {
            (float dx, float dy, float dz) = CameraMath.Direction(_yaw, _pitch);
            Vector3 dir = new(dx, dy, dz);
            Vector3 eye = GetCamCoord(_cam);
            Vector3 target = Probe(ped, eye, eye + dir * AimRange, 1 | 2 | 8 | 16 | 256, out Vector3 hit) ? hit : eye + dir * AimRange;
            Vector3 to = target - cam;
            if (Vector3.Dot(to, dir) > 0.5f) (yaw, pitch) = CameraMath.Angles(to.X, to.Y, to.Z);
        }
        // Se in mira GTA non accetta la direzione, meglio seguire la sua: i colpi devono andare dove si guarda.
        Vector3 rot = GetGameplayCamRot(2);
        bool lost = aiming && MathF.Abs(CameraMath.Wrap(rot.Z - yaw)) > LostAimAngle && now - _camSince > 1000
            && MathF.Abs(GetControlNormal(0, CtrlLookX)) < 0.02f;
        if (!lost) _lostSince = 0;
        else if (_lostSince == 0) _lostSince = now;
        else if (now - _lostSince > LostAimMs)
        {
            _followGame = true;
            if (!_reportedFollow) Log("mira: GTA non segue la direzione data, ora la visuale segue GTA.");
            _reportedFollow = true;
            return;
        }
        SetGameplayCamRelativeHeading(CameraMath.Wrap(yaw - GetEntityHeading(ped)));
        SetGameplayCamRelativePitch(pitch, 1f);
    }

    private void TurnBody(int ped, int now, bool aiming)
    {
        if (now >= _nextLookAt)
        {
            _nextLookAt = now + LookMs;
            (float x, float y, float z) = CameraMath.Direction(_yaw, _pitch);
            Vector3 at = GetCamCoord(_cam) + new Vector3(x, y, z) * 10f;
            TaskLookAtCoord(ped, at.X, at.Y, at.Z, LookMs * 3, 0, 2);
        }
        // Da fermi il corpo segue lo sguardo oltre un certo angolo; camminando e mirando ci pensa GTA.
        if (aiming || GetEntitySpeed(ped) > 0.3f || IsEntityAttached(ped) || IsEntityPositionFrozen(ped)) return;
        if (MathF.Abs(CameraMath.Wrap(_yaw - GetEntityHeading(ped))) > BodyTurnAngle) SetPedDesiredHeading(ped, _yaw);
    }

    // =====================================================================
    //  Mirini
    // =====================================================================
    private string _sightsText = string.Empty;

    private void LoadSights()
    {
        try
        {
            foreach (KeyValuePair<string, Sight> entry in SightTable.Parse(_sightsText = LoadResourceFile(GetCurrentResourceName(), "data/mirini.txt") ?? string.Empty))
            {
                if (entry.Key.StartsWith("WEAPON_", StringComparison.OrdinalIgnoreCase))
                    _weaponSights[unchecked((uint)GetHashKey(entry.Key))] = entry.Value;
                else _groupSights[entry.Key] = entry.Value;
            }
            Log("mirini: " + _groupSights.Count.ToString(CultureInfo.InvariantCulture) + " gruppi, "
                + _weaponSights.Count.ToString(CultureInfo.InvariantCulture) + " armi.");
        }
        catch (Exception ex) { Log("mirini.txt: " + ex.Message); }
    }

    /// <summary>Regolazione del giocatore, poi arma precisa, poi gruppo.</summary>
    private Sight SightFor(uint weapon, string group)
    {
        if (!_ownSights.TryGetValue(weapon, out Sight? own))
        {
            string? saved = GetResourceKvpString(SightKvp + weapon.ToString(CultureInfo.InvariantCulture));
            own = saved != null && Sight.TryParse(saved, out Sight read) ? read : null;
            _ownSights[weapon] = own;
        }
        // Priorita': valore dell'admin (F10 > Visuali) > regolazione personale (/enchmira) > singola arma
        // in data/mirini.txt > gruppo in data/mirini.txt > default.
        if (_weaponAdmin.TryGetValue(weapon, out Sight admin)) return admin;
        if (own.HasValue) return own.Value;
        if (_weaponSights.TryGetValue(weapon, out Sight exact)) return exact;
        return _groupSights.TryGetValue(group, out Sight common) ? common : SightTable.Default;
    }

    private bool _tuneDirty;

    private void Tune(uint weapon, string group, bool aiming, float dt)
    {
        foreach (int control in TuneControls) DisableControlAction(0, control, true);
        if (!aiming)
        {
            if (_tuneDirty) SaveSight(weapon, group);
            return;
        }
        string key = SightKvp + weapon.ToString(CultureInfo.InvariantCulture);
        if (IsDisabledControlJustPressed(0, CtrlDelete))
        {
            DeleteResourceKvp(key);
            _ownSights[weapon] = null;
            _tuneDirty = false;
            Log("mirino azzerato per l'arma in mano.");
            return;
        }
        float step = 0.05f * dt; // 5 centimetri al secondo
        float side = Axis(CtrlRight, CtrlLeft) * step, up = Axis(CtrlUp, CtrlDown) * step, back = Axis(CtrlPageUp, CtrlPageDown) * step * 3f;
        if (side == 0f && up == 0f && back == 0f)
        {
            if (_tuneDirty) SaveSight(weapon, group);
            return;
        }
        Sight s = SightFor(weapon, group);
        // Nell'arma l'asse Y positivo e' a sinistra di chi spara.
        _ownSights[weapon] = new Sight(s.Back + back, s.Side - side, s.Up + up, s.Fov).Limited();
        _tuneDirty = true;
    }

    private static float Axis(int plus, int minus)
        => (IsDisabledControlPressed(0, plus) ? 1f : 0f) - (IsDisabledControlPressed(0, minus) ? 1f : 0f);

    private void SaveSight(uint weapon, string group)
    {
        _tuneDirty = false;
        if (!_ownSights.TryGetValue(weapon, out Sight? own) || !own.HasValue) return;
        string id = weapon.ToString(CultureInfo.InvariantCulture), line = own.Value.ToLine();
        SetResourceKvp(SightKvp + id, line);
        Log("mirino " + group + " arma " + id + ": " + line);
    }
}
