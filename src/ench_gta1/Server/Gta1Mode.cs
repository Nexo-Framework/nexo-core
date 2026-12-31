namespace Nexo;

/// <summary>
/// GTA alle origini: si gira liberi per Los Santos visti dall'alto. Un punto a eliminazione, chi muore riparte da un altro posto.
/// La telecamera e' di ench_camera, che riconosce la modalita' da sola.
/// </summary>
public sealed class Gta1Mode : ModeBase
{
    private const string Kit = "WEAPON_PISTOL:120,WEAPON_MICROSMG:180,WEAPON_BAT:1";
    private static readonly string[] Cars = { "taxi", "stanier", "banshee", "stalion", "ruiner", "bison" };
    private readonly List<Spot> _spots = new();

    public Gta1Mode() : base("gta1", L.T("GTA alle origini"), L.T("Los Santos vista dall'alto, come nel primo GTA: gira libero e fai punti."), 1400, 32, true)
    {
        foreach (string[] p in ReadData("data/partenze.txt"))
            if (p.Length >= 2 && Spot.TryParse(p[1], out Spot s)) _spots.Add(s);
            else Log(L.T("riga non valida in {0}: {1}", "partenze.txt", string.Join("|", p)));
        if (_spots.Count == 0) _spots.Add(new Spot(195.17f, -933.77f, 30.69f, 144f));
    }

    internal override void OnEnter(Member m)
    {
        Spawn(m, _spots[0], 4000);
        Ui.Announce(P(m), L.T("GTA alle origini"), L.T("Il nord è sempre in alto: W A S D seguono lo schermo"), 4500, "enter");
    }

    internal override void OnSpawned(Member m)
    {
        Loadout(m, Kit, 50);
        Spot s = m.LastSpot;
        GiveVehicle(m, Pick(Cars), new Spot(s.X + 4f, s.Y + 2f * (m.Id % 3), s.Z, s.H));
        Push();
    }

    internal override void OnKilled(Member victim, Member killer, int weapon)
    {
        if (killer != null) { killer.Score++; Xp(killer, 60, L.T("GTA alle origini")); }
        SpawnLater(victim, () => FarSpot(_spots, victim), 4000, 3000);
        Push();
    }

    internal override void OnLeave(Member m) => Push();

    private void Push()
        => PushAll(MatchJson(L.T("GTA alle origini"), L.T("Punti"), -1, Members.Values.OrderByDescending(m => m.Score), m => m.Score.ToString()));
}
