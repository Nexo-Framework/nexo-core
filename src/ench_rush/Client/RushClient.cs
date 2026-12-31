using System.Globalization;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo;

/// <summary>
/// Rush District, lato client: disegna, chiede e mostra. Nessuna decisione su soldi, tempi o esiti: li manda il server.
/// Tutto (blip, cerchi, borse, pannello, stelle) vale solo in modalita' e si toglie all'uscita.
/// </summary>
public sealed class RushClient : BaseScript
{
    private const int InteractControl = 38;   // E, LB col pad: letto, mai disabilitato
    private const int SampleMs = 250;
    private const int HelloMs = 5000;
    private const double DrawDistance = 40, BagDistance = 60;
    private const string BagModel = "prop_money_bag_01";

    private readonly string _bag;
    private readonly Dictionary<string, int> _blips = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _props = new(StringComparer.Ordinal);
    private bool _active;
    private WorldView? _world;
    private RunnerView _me = new();
    private int _nextSampleAt, _nextHelloAt;
    private string _action = "", _target = "", _help = "", _hud = "";
    private float _x, _y, _z;

    public RushClient()
    {
        _bag = "player:" + GetPlayerServerId(PlayerId()).ToString(CultureInfo.InvariantCulture);
        On.Event(EventHandlers, RobRunNames.WorldEvent, a => OnWorld(a.Str(0) ?? ""));
        On.Event(EventHandlers, RobRunNames.RunnerEvent, a => OnRunner(a.Str(0) ?? ""));
        On.Event(EventHandlers, "ench_nui:client:ready", a => _hud = "");
        On.Event(EventHandlers, "onClientResourceStop", a => { if (a.Str(0) == GetCurrentResourceName()) Clear(); });
        Target.Init(EventHandlers, id =>
        {
            string[] p = id.Split(new[] { '|' }, 2); // azione|punto; il rifugio non ha un punto da indicare al server
            if (_active && _world != null && _me.Spot.Length == 0 && p.Length == 2) Act(p[0], p[0] == "vault" ? "" : p[1]);
        });
        Tick += OnTick;
    }

    private static void Log(string message) => Debug.WriteLine("[" + "ench_rush" + "] " + message);
    private static void Act(string action, string id) => TriggerServerEvent(RobRunNames.ActEvent, action, id);

    private void OnWorld(string json)
    {
        WorldView? world = RobRunJson.Read<WorldView>(json);
        if (world == null) { Log("mondo non valido"); return; }
        _world = world;
        if (_active) UpdateBlips();
    }

    private void OnRunner(string json)
    {
        RunnerView? me = RobRunJson.Read<RunnerView>(json);
        if (me == null) return;
        bool started = me.Spot.Length > 0 && _me.Spot.Length == 0;
        _me = me;
        if (!started || !_active || me.Stars <= 0) return;
        SetPlayerWantedLevel(PlayerId(), me.Stars, false);
        SetPlayerWantedLevelNow(PlayerId(), false);
    }

    private Task OnTick()
    {
        int now = GetGameTimer();
        try
        {
            if (now >= _nextSampleAt)
            {
                _nextSampleAt = now + SampleMs;
                Sample(now);
            }
            if (!_active || _world == null) return Delay(SampleMs);
            Draw();
            if (_action.Length > 0 && !Target.Ready && !IsNuiFocused() && !IsPauseMenuActive())
            {
                ShowHelp(_help);
                if (IsControlJustPressed(0, InteractControl)) Act(_action, _target);
            }
        }
        catch (Exception ex) { Log("tick: " + ex.Message); _nextSampleAt = now + 1000; }
        return Task.CompletedTask;
    }

    private void Sample(int now)
    {
        object? mode = GetStateBagValue(_bag, Ev.BagMode);
        bool active = mode as string == RobRunNames.Mode;
        if (active != _active)
        {
            _active = active;
            if (!active) { Clear(); return; }
            if (_world != null) UpdateBlips();
        }
        if (!active) return;
        if (_world == null)
        {
            if (now >= _nextHelloAt) { _nextHelloAt = now + HelloMs; Act("hello", ""); }
            return;
        }
        int ped = PlayerPedId();
        bool alive = ped != 0 && !IsEntityDead(ped);
        Vector3 at = GetEntityCoords(ped, false);
        _x = at.X; _y = at.Y; _z = at.Z;
        FindAction(alive && !IsPedInAnyVehicle(ped, true));
        Targets(alive);
        UpdateBags();
        UpdateHud();
    }

    private double To(double x, double y, double z) => RobRunGame.Distance(_x, _y, _z, x, y, z);

    /// <summary>Un pallino su ogni borsa, colpo pronto e rifugio vicino.</summary>
    private void Targets(bool alive)
    {
        Target.Begin("");
        if (alive && _me.Spot.Length == 0)
        {
            foreach (BagView b in _world!.Bags)
                if (To(b.X, b.Y, b.Z) < 12) Dot("bag", b.Id, b.X, b.Y, b.Z, RobRunNames.BagDistance, L.T("raccogliere la borsa ({0}$)", b.Amount), "#facc15");
            foreach (SpotView s in _world.Spots)
                if (s.Ready && To(s.X, s.Y, s.Z) < s.Radius + 10) Dot("rob", s.Id, s.X, s.Y, s.Z, s.Radius, L.T("rapinare {0}", s.Name), "#ef4444");
            long cash = Math.Min(_me.Vault, _me.HourLeft);
            foreach (Refuge f in _world.Refuges)
            {
                if (To(f.X, f.Y, f.Z) > f.Radius + 10) continue;
                if (_me.Dirty > 0) Dot("vault", f.Id, f.X, f.Y, f.Z, f.Radius, L.T("mettere al sicuro {0}$", _me.Dirty), "#34d399");
                else if (cash > 0) Dot("vault", f.Id, f.X, f.Y, f.Z, f.Radius, L.T("prelevare {0}$ in contanti", cash), "#34d399");
            }
        }
        Target.End("");
    }

    private static void Dot(string action, string id, double x, double y, double z, double radius, string text, string color)
        => Target.Set(action + "|" + id, new Vector3((float)x, (float)y, (float)z), char.ToUpperInvariant(text[0]) + text.Substring(1), "Rush District", color,
            (float)radius, (float)radius + 6f, Math.Max(2.2f, Math.Min(4f, (float)radius)), 0.5f);

    private void FindAction(bool free)
    {
        _action = _target = _help = "";
        if (!free || _me.Spot.Length > 0) return;
        foreach (BagView b in _world!.Bags)
            if (To(b.X, b.Y, b.Z) <= RobRunNames.BagDistance) { Offer("bag", b.Id, L.T("raccogliere la borsa ({0}$)", b.Amount)); return; }
        foreach (SpotView s in _world.Spots)
            if (s.Ready && To(s.X, s.Y, s.Z) <= s.Radius) { Offer("rob", s.Id, L.T("rapinare {0}", s.Name)); return; }
        foreach (Refuge f in _world.Refuges)
        {
            if (To(f.X, f.Y, f.Z) > f.Radius) continue;
            long cash = Math.Min(_me.Vault, _me.HourLeft);
            if (_me.Dirty > 0) Offer("vault", "", L.T("mettere al sicuro {0}$", _me.Dirty));
            else if (cash > 0) Offer("vault", "", L.T("prelevare {0}$ in contanti", cash));
            return;
        }
    }

    private void Offer(string action, string target, string text)
    {
        _action = action;
        _target = target;
        _help = L.T("Premi ~INPUT_PICKUP~ per {0}", text);
    }

    private static void ShowHelp(string text)
    {
        BeginTextCommandDisplayHelp("STRING");
        AddTextComponentSubstringPlayerName(text);
        EndTextCommandDisplayHelp(0, false, true, -1);
    }

    // ------------------------------------------------------------------ mondo
    private void Draw()
    {
        foreach (SpotView s in _world!.Spots)
            if (To(s.X, s.Y, s.Z) < DrawDistance) Ring(s.X, s.Y, s.Z, s.Radius, s.Ready ? 220 : 110, s.Ready ? 40 : 110, s.Ready ? 40 : 110);
        foreach (Refuge f in _world.Refuges)
            if (To(f.X, f.Y, f.Z) < DrawDistance) Ring(f.X, f.Y, f.Z, f.Radius, 40, 200, 90);
    }

    private static void Ring(double x, double y, double z, double radius, int r, int g, int b)
        => DrawMarker(1, (float)x, (float)y, (float)z - 1.0f, 0f, 0f, 0f, 0f, 0f, 0f, (float)radius * 2f, (float)radius * 2f, 0.6f, r, g, b, 120,
            false, false, 2, false, null!, null!, false);

    private void UpdateBlips()
    {
        foreach (SpotView s in _world!.Spots) Blip("s:" + s.Id, s.X, s.Y, s.Z, 52, s.Ready ? 1 : 40, L.T("Rapina: {0}", s.Name));
        foreach (Refuge f in _world.Refuges) Blip("r:" + f.Id, f.X, f.Y, f.Z, 40, 2, f.Name);
    }

    private void Blip(string key, double x, double y, double z, int sprite, int colour, string name)
    {
        if (!_blips.TryGetValue(key, out int blip))
        {
            _blips[key] = blip = AddBlipForCoord((float)x, (float)y, (float)z);
            SetBlipSprite(blip, sprite);
            SetBlipScale(blip, 0.85f);
            BeginTextCommandSetBlipName("STRING");
            AddTextComponentSubstringPlayerName(name);
            EndTextCommandSetBlipName(blip);
        }
        SetBlipColour(blip, colour);
    }

    /// <summary>Prop solo locali: la borsa vera (cifra e posto) sta sul server.</summary>
    private void UpdateBags()
    {
        foreach (string id in new List<string>(_props.Keys))
        {
            BagView? bag = _world!.Bags.Find(b => b.Id == id);
            if (bag == null || To(bag.X, bag.Y, bag.Z) > BagDistance) RemoveProp(id);
        }
        uint hash = unchecked((uint)GetHashKey(BagModel));
        foreach (BagView b in _world!.Bags)
        {
            if (_props.ContainsKey(b.Id) || To(b.X, b.Y, b.Z) > BagDistance) continue;
            if (!HasModelLoaded(hash)) { RequestModel(hash); return; }
            int prop = CreateObjectNoOffset(hash, (float)b.X, (float)b.Y, (float)b.Z, false, false, false);
            if (prop == 0) return;
            PlaceObjectOnGroundProperly(prop);
            FreezeEntityPosition(prop, true);
            SetEntityCollision(prop, false, false);
            _props[b.Id] = prop;
        }
    }

    private void RemoveProp(string id)
    {
        if (_props.Remove(id, out int prop) && DoesEntityExist(prop)) DeleteEntity(ref prop);
    }

    // ------------------------------------------------------------------ pannello
    private sealed class Hud
    {
        public bool Show { get; set; }
        public int Dirty { get; set; }
        public long Vault { get; set; }
        public string Spot { get; set; } = "";
        public int Seconds { get; set; }
        public string Goal { get; set; } = "";
        public int Meters { get; set; }
    }

    private void UpdateHud()
    {
        var hud = new Hud { Show = !IsNuiFocused() && !IsPauseMenuActive() && !IsScreenFadedOut(), Dirty = _me.Dirty, Vault = _me.Vault, Spot = _me.Spot, Seconds = _me.Seconds };
        double best = double.MaxValue;
        if (_me.Dirty > 0)
        {
            foreach (Refuge f in _world!.Refuges) Nearer(f.Name, To(f.X, f.Y, f.Z));
        }
        else foreach (SpotView s in _world!.Spots) if (s.Ready) Nearer(s.Name, To(s.X, s.Y, s.Z));
        SendHud(RobRunJson.Write(hud));

        void Nearer(string name, double distance)
        {
            if (distance >= best) return;
            best = distance;
            hud.Goal = name;
            hud.Meters = (int)Math.Round(distance / 10) * 10;
        }
    }

    private void SendHud(string json)
    {
        if (json == _hud) return;
        _hud = json;
        TriggerEvent(Ev.CPush, Json.Obj("action", "rush", "hud", new Json.Raw(json)));
    }

    private void Clear()
    {
        foreach (string id in new List<string>(_props.Keys)) RemoveProp(id);
        foreach (int handle in _blips.Values) { int blip = handle; RemoveBlip(ref blip); }
        _blips.Clear();
        if (_world != null) ClearPlayerWantedLevel(PlayerId());
        SetModelAsNoLongerNeeded(unchecked((uint)GetHashKey(BagModel)));
        _world = null;
        _me = new RunnerView();
        _action = "";
        Target.Clear();
        SendHud("{\"show\":false}");
    }
}
