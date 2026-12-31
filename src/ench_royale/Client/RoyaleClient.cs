using System.Globalization;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo;

/// <summary>Battle Royale, lato client: lancio, casse, cerchio visibile e mappa. Danni e bottino li decide il server.</summary>
public sealed class RoyaleClient : BaseScript
{
    private const int UseControl = 38; // E: letto, mai disabilitato
    private const string Crate = "prop_box_guncase_03a";

    private sealed class Box { public float X, Y, Z; public bool Taken; public int Prop; }

    private readonly List<Box> _boxes = new();
    private Ring _ring;
    private int _ringAt, _blipNow, _blipNext, _nextScanAt, _nextHudAt, _nextPressAt, _near = -1, _alive;
    private bool _on;

    public RoyaleClient()
    {
        On.Event(EventHandlers, RoyaleNames.CDrop, a => Drop(a.Float(0), a.Float(1), a.Float(2)));
        On.Event(EventHandlers, RoyaleNames.CCrates, a => Crates(a.Str(0) ?? ""));
        On.Event(EventHandlers, RoyaleNames.CTaken, a => { int i = a.Int(0); if (i >= 0 && i < _boxes.Count) { _boxes[i].Taken = true; Remove(_boxes[i]); Target.Remove(i.ToString(CultureInfo.InvariantCulture)); } });
        On.Event(EventHandlers, RoyaleNames.CAlive, a => _alive = a.Int(0));
        On.Event(EventHandlers, RoyaleNames.CZone, a => Zone(new Ring { X = a.Float(0), Y = a.Float(1), R = a.Float(2), ToX = a.Float(3), ToY = a.Float(4), ToR = a.Float(5), WaitMs = a.Int(6), ShrinkMs = a.Int(7) }, a.Int(8)));
        On.Event(EventHandlers, Ev.CMode, a => { if (a.Str(0) != RoyaleNames.Mode) Clear(); });
        On.Event(EventHandlers, "onClientResourceStop", a => { if (a.Str(0) == GetCurrentResourceName()) Clear(); });
        Target.Init(EventHandlers, id => { if (_on && int.TryParse(id, out int i) && i >= 0 && i < _boxes.Count && !_boxes[i].Taken) TriggerServerEvent(RoyaleNames.SLoot, i); });
        Tick += OnTick;
    }

    private async void Drop(float x, float y, float z)
    {
        DoScreenFadeOut(300);
        await Delay(350);
        try
        {
            int ped = PlayerPedId();
            GiveWeaponToPed(ped, (uint)GetHashKey("GADGET_PARACHUTE"), 1, false, false);
            FreezeEntityPosition(ped, true);
            SetEntityCoordsNoOffset(ped, x, y, z, false, false, false);
            await MapLoad.Area(x, y, z, () => PlayerPedId() == ped, 4000);
            SetEntityVelocity(ped, 0f, 0f, -5f);
        }
        finally { FreezeEntityPosition(PlayerPedId(), false); DoScreenFadeIn(500); }
    }

    private void Crates(string text)
    {
        foreach (Box b in _boxes) Remove(b);
        _boxes.Clear();
        Target.Clear();
        _near = -1;
        if (text.Length == 0) return;
        foreach (string c in text.Split(';'))
        {
            string[] p = c.Split(',');
            float.TryParse(p[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float x);
            float.TryParse(p[p.Length - 1], NumberStyles.Float, CultureInfo.InvariantCulture, out float y);
            _boxes.Add(new Box { X = x, Y = y }); // anche se storta: gli indici devono restare quelli del server
        }
    }

    private void Zone(Ring ring, int alive)
    {
        _ring = ring;
        _ringAt = GetGameTimer();
        _alive = alive;
        _on = ring.R > 0f;
        ClearBlips();
        if (!_on) { TriggerEvent(Ev.CPush, Json.Obj("action", "royale", "show", false)); return; }
        _blipNow = Circle(ring.X, ring.Y, ring.R, 1);
        _blipNext = Circle(ring.ToX, ring.ToY, ring.ToR, 0);
    }

    private static int Circle(float x, float y, float r, int color)
    {
        int b = AddBlipForRadius(x, y, 0f, r);
        SetBlipColour(b, color);
        SetBlipAlpha(b, 90);
        return b;
    }

    private void ClearBlips()
    {
        if (_blipNow != 0) RemoveBlip(ref _blipNow);
        if (_blipNext != 0) RemoveBlip(ref _blipNext);
        _blipNow = _blipNext = 0;
    }

    private void Clear()
    {
        Crates("");
        if (_on) Zone(new Ring(), 0);
    }

    private static void Remove(Box b)
    {
        if (b.Prop == 0) return;
        int prop = b.Prop;
        DeleteObject(ref prop);
        b.Prop = 0;
    }

    private Task OnTick()
    {
        if (!_on) return Delay(400);
        On.Try("royale", Frame);
        return Task.CompletedTask;
    }

    private void Frame()
    {
        int now = GetGameTimer(), ped = PlayerPedId();
        Vector3 me = GetEntityCoords(ped, false);
        _ring.At(now - _ringAt, out float x, out float y, out float r);
        // Parete del cerchio: si disegna solo quando si vede davvero.
        float toCenter = (float)Math.Sqrt((me.X - x) * (me.X - x) + (me.Y - y) * (me.Y - y));
        if (Math.Abs(toCenter - r) < 350f) DrawMarker(1, x, y, -60f, 0f, 0f, 0f, 0f, 0f, 0f, r * 2f, r * 2f, 900f, 190, 60, 255, 70, false, false, 2, false, null, null, false);

        if (now >= _nextScanAt) { _nextScanAt = now + 300; Scan(me); }
        foreach (Box b in _boxes)
            if (b.Prop != 0) DrawMarker(2, b.X, b.Y, b.Z + 1.1f, 0f, 0f, 0f, 180f, 0f, 0f, 0.4f, 0.4f, 0.4f, 250, 190, 30, 200, true, false, 2, true, null, null, false);
        if (_near >= 0 && !Target.Ready && !IsEntityDead(ped) && !IsNuiFocused())
        {
            BeginTextCommandDisplayHelp("STRING");
            AddTextComponentSubstringPlayerName(L.T("Premi ~INPUT_PICKUP~ per aprire la cassa"));
            EndTextCommandDisplayHelp(0, false, true, -1);
            if (IsControlJustPressed(0, UseControl) && now >= _nextPressAt) { _nextPressAt = now + 500; TriggerServerEvent(RoyaleNames.SLoot, _near); }
        }
        if (now < _nextHudAt) return;
        _nextHudAt = now + 500;
        SetBlipCoords(_blipNow, x, y, 0f);
        SetBlipScale(_blipNow, r);
        int elapsed = now - _ringAt;
        bool closing = elapsed >= _ring.WaitMs;
        int left = Math.Max(0, (closing ? _ring.WaitMs + _ring.ShrinkMs : _ring.WaitMs) - elapsed) / 1000;
        TriggerEvent(Ev.CPush, Json.Obj("action", "royale", "show", true, "alive", _alive, "seconds", left, "closing", closing, "outside", (int)Math.Max(0f, toCenter - r)));
    }

    /// <summary>Le casse nascono solo quando sei vicino: prima il terreno non e' caricato e l'altezza non si sa.</summary>
    private void Scan(Vector3 me)
    {
        _near = -1;
        uint model = (uint)GetHashKey(Crate);
        Target.Begin("");
        for (int i = 0; i < _boxes.Count; i++)
        {
            Box b = _boxes[i];
            float dx = b.X - me.X, dy = b.Y - me.Y, d = dx * dx + dy * dy;
            if (b.Taken || d > 160f * 160f) { Remove(b); continue; }
            if (b.Prop == 0)
            {
                float z = 0f;
                if (!GetGroundZFor_3dCoord(b.X, b.Y, 900f, ref z, false) || z == 0f) continue;
                if (!HasModelLoaded(model)) { RequestModel(model); continue; }
                b.Z = z;
                b.Prop = CreateObjectNoOffset(model, b.X, b.Y, z, false, false, false);
                PlaceObjectOnGroundProperly(b.Prop);
                FreezeEntityPosition(b.Prop, true);
            }
            if (d <= RoyaleNames.LootDistance * RoyaleNames.LootDistance && Math.Abs(me.Z - b.Z) < 3f) _near = i;
            if (d < 20f * 20f)
                Target.Set(i.ToString(CultureInfo.InvariantCulture), new Vector3(b.X, b.Y, b.Z + 0.45f), L.T("Apri la cassa"), "Battle Royale", "#f59e0b", RoyaleNames.LootDistance, 10f, 3f, 0.5f);
        }
        Target.End("");
    }
}
