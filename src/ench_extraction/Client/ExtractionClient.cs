using System.Globalization;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo;

/// <summary>Extraction, lato client: segna casse e zona, chiede di aprire, tiene la vita per arti e manda il pannello.</summary>
public sealed class ExtractionClient : BaseScript
{
    private const int UseControl = 38; // E: letto, mai disabilitato
    private readonly Limbs _limbs = new();
    private readonly List<Vector3> _crates = new();
    private readonly List<int> _blips = new();
    private Vector3 _exit;
    private float _radius = 8f;
    private bool _on, _placed, _dead, _limp;
    private int _items, _stash, _leftUntil = -1, _total = 12, _health, _nextSampleAt, _nextHelloAt, _nextPressAt;
    private string _sent = "";

    public ExtractionClient()
    {
        _on = GetStateBagValue("player:" + GetPlayerServerId(PlayerId()), Ev.BagMode) as object as string == RaidNames.Mode;
        On.Event(EventHandlers, Ev.CMode, a => { if (a.Str(0) == RaidNames.Mode) Enter(); else Leave(); });
        On.Event(EventHandlers, RaidNames.CPlaces, a => Places(a.Str(0) ?? "", a.Float(1), a.Str(2) ?? ""));
        On.Event(EventHandlers, RaidNames.CState, a =>
        {
            _items = a.Int(0);
            _stash = a.Int(1);
            _leftUntil = a.Int(2) < 0 ? -1 : GetGameTimer() + a.Int(2);
            _total = Math.Max(1, a.Int(3));
        });
        On.Event(EventHandlers, "ench_nui:client:ready", a => _sent = "");
        On.Event(EventHandlers, "onClientResourceStop", a => { if (a.Str(0) == GetCurrentResourceName()) Leave(); });
        Target.Init(EventHandlers, id => { if (_on && !_dead && int.TryParse(id, out int i) && i >= 0 && i < _crates.Count) TriggerServerEvent(RaidNames.SLoot, i); });
        Tick += OnTick;
    }

    private void Enter() { _on = true; _sent = ""; _health = 0; _limbs.Reset(); if (_placed) { Blips(); Targets(); } }

    private void Targets()
    {
        Target.Clear();
        for (int i = 0; i < _crates.Count; i++)
            Target.Set(i.ToString(CultureInfo.InvariantCulture), _crates[i], L.T("Apri la cassa"), "Extraction", "#d97706", (float)RaidNames.OpenDistance, 10f, 2f, 0.5f);
    }

    private void Leave()
    {
        ClearBlips();
        Target.Clear();
        if (_limp) { SetPedMoveRateOverride(PlayerPedId(), 1f); _limp = false; }
        if (_on) TriggerEvent(Ev.CPush, Json.Obj("action", "raid", "show", false));
        _on = false;
        _leftUntil = -1;
    }

    private void Places(string exit, float radius, string crates)
    {
        if (!Point(exit, out _exit)) return;
        _radius = radius;
        _crates.Clear();
        foreach (string c in crates.Split(';')) if (Point(c, out Vector3 at)) _crates.Add(at);
        _placed = true;
        if (_on) { Blips(); Targets(); }
    }

    private static bool Point(string text, out Vector3 at)
    {
        at = new Vector3(0f, 0f, 0f);
        string[] p = text.Split(',');
        if (p.Length != 3 || !float.TryParse(p[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float x)
            || !float.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float y)
            || !float.TryParse(p[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float z)) return false;
        at = new Vector3(x, y, z);
        return true;
    }

    private void Blips()
    {
        ClearBlips();
        Blip(_exit, 309, 2, L.T("Estrazione"));
        foreach (Vector3 c in _crates) Blip(c, 478, 5, L.T("Cassa"));
    }

    private void Blip(Vector3 at, int sprite, int color, string name)
    {
        int b = AddBlipForCoord(at.X, at.Y, at.Z);
        SetBlipSprite(b, sprite);
        SetBlipColour(b, color);
        SetBlipScale(b, 0.8f);
        SetBlipAsShortRange(b, true);
        BeginTextCommandSetBlipName("STRING");
        AddTextComponentSubstringPlayerName(name);
        EndTextCommandSetBlipName(b);
        _blips.Add(b);
    }

    private void ClearBlips()
    {
        foreach (int b in _blips) { int gone = b; RemoveBlip(ref gone); }
        _blips.Clear();
    }

    private Task OnTick()
    {
        if (!_on) return Delay(500);
        On.Try("extraction", Frame);
        return Task.CompletedTask;
    }

    private void Frame()
    {
        int now = GetGameTimer(), ped = PlayerPedId();
        if (!_placed)
        {
            if (now >= _nextHelloAt) { _nextHelloAt = now + 5000; TriggerServerEvent(RaidNames.SHello); }
            return;
        }
        Vector3 me = GetEntityCoords(ped, false);
        if (Vector3.Distance(me, _exit) < 90f) DrawMarker(1, _exit.X, _exit.Y, _exit.Z - 1f, 0f, 0f, 0f, 0f, 0f, 0f, _radius * 2f, _radius * 2f, 1.2f, 40, 220, 110, 90, false, false, 2, false, null, null, false);
        int near = -1;
        for (int i = 0; i < _crates.Count; i++)
        {
            float d = Vector3.Distance(me, _crates[i]);
            if (d < 50f) DrawMarker(2, _crates[i].X, _crates[i].Y, _crates[i].Z + 0.4f, 0f, 0f, 0f, 180f, 0f, 0f, 0.35f, 0.35f, 0.35f, 245, 180, 40, 190, true, false, 2, true, null, null, false);
            if (d <= RaidNames.OpenDistance) near = i;
        }
        if (_limp) SetPedMoveRateOverride(ped, 0.75f); // vale un solo fotogramma
        if (near >= 0 && !Target.Ready && !_dead && !IsNuiFocused() && !IsPauseMenuActive())
        {
            BeginTextCommandDisplayHelp("STRING");
            AddTextComponentSubstringPlayerName(L.T("Premi ~INPUT_PICKUP~ per aprire la cassa"));
            EndTextCommandDisplayHelp(0, false, true, -1);
            if (IsControlJustPressed(0, UseControl) && now >= _nextPressAt) { _nextPressAt = now + 600; TriggerServerEvent(RaidNames.SLoot, near); }
        }
        if (now < _nextSampleAt) return;
        _nextSampleAt = now + 100;
        Sample(ped, now);
    }

    private void Sample(int ped, int now)
    {
        int health = GetEntityHealth(ped);
        bool dead = IsEntityDead(ped) || health <= 100;
        if (_dead && !dead) { _limbs.Reset(); _health = health; }
        else if (!dead && _health > 0 && health < _health)
        {
            int bone = 0;
            if (!GetPedLastDamageBone(ped, ref bone)) bone = 0;
            ClearPedLastDamageBone(ped);
            _limbs.Hit(bone, _health - health);
        }
        _dead = dead;
        _health = health;
        _limp = !dead && _limbs.Limping;

        double left = _leftUntil < 0 ? -1 : Math.Ceiling(Math.Max(0, _leftUntil - now) / 100.0) / 10;
        string json = Json.Obj("action", "raid", "show", !dead, "items", _items, "max", RaidNames.MaxItems, "kg", _items * RaidNames.ItemKg, "maxKg", RaidNames.MaxItems * RaidNames.ItemKg,
            "stash", _stash, "left", left, "total", _total, "limbs", new Json.Raw(Json.Obj("head", (int)_limbs.Head, "torso", (int)_limbs.Torso, "arms", (int)_limbs.Arms, "legs", (int)_limbs.Legs)));
        if (json == _sent) return;
        _sent = json;
        TriggerEvent(Ev.CPush, json);
    }
}
