using System.Globalization;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo;

/// <summary>
/// Battle Royale: ci si lancia col paracadute, si cercano le armi nelle casse e il cerchio si stringe. Vince l'ultimo in piedi.
/// Da soli parte comunque un lancio di prova, senza premi. Mappe in data/mappe.txt.
/// </summary>
public sealed class RoyaleMode : ModeBase
{
    private const int CountdownSeconds = 25, AloneSeconds = 40, PauseSeconds = 10, CratesPerMap = 60, LootEveryMs = 500;
    private const int WinXp = 800, KillXp = 60, PrizePerPlayer = 40;
    /// <summary>secondi di attesa, secondi di stretta, quanto resta del raggio, danno al secondo fuori dal cerchio</summary>
    private static readonly (int Wait, int Shrink, float Keep, int Hurt)[] Phases = { (70, 45, 0.55f, 2), (45, 35, 0.5f, 4), (30, 30, 0.45f, 7), (20, 25, 0.35f, 10), (15, 25, 0.02f, 15) };
    private static readonly string[] Weapons =
    {
        "WEAPON_PISTOL:60", "WEAPON_PISTOL:60", "WEAPON_COMBATPISTOL:60", "WEAPON_MICROSMG:120", "WEAPON_SMG:120", "WEAPON_PUMPSHOTGUN:24",
        "WEAPON_ASSAULTRIFLE:120", "WEAPON_CARBINERIFLE:120", "WEAPON_MARKSMANRIFLE:40", "WEAPON_SNIPERRIFLE:15",
    };

    private sealed class Map { public string Name = ""; public float X, Y, R; }

    private readonly List<Map> _maps = new();
    private readonly Spot _wait = new(110.6f, 6626.2f, 31.8f, 0f);
    private readonly HashSet<int> _in = new();
    private readonly List<(float X, float Y)> _crates = new();
    private readonly HashSet<int> _taken = new();
    private readonly Dictionary<int, long> _nextLoot = new();
    private Map _map = new();
    private Ring _ring;
    private int _phase, _started, _countdown = -1, _pause;
    private long _phaseAt;
    private bool _live;

    public RoyaleMode() : base(RoyaleNames.Mode, "Battle Royale", L.T("Lanciati, cerca le armi e resta nel cerchio: vince l'ultimo in piedi."), 510, 32, false)
    {
        foreach (string[] p in ReadData("data/mappe.txt"))
        {
            if (p[0] == "attesa" && p.Length > 1 && Spot.TryParse(p[1], out Spot w)) _wait = w;
            else if (p[0] == "mappa" && p.Length > 3 && Two(p[2], out float x, out float y) && float.TryParse(p[3], NumberStyles.Float, CultureInfo.InvariantCulture, out float r) && r >= 100f) _maps.Add(new Map { Name = p[1], X = x, Y = y, R = r });
            else Log(L.T("riga non valida in {0}: {1}", "mappe.txt", string.Join("|", p)));
        }
        if (_maps.Count == 0) _maps.Add(new Map { Name = "Sandy Shores", X = 1700f, Y = 3700f, R = 650f });
        NetHook.Event(EventHandlers, RoyaleNames.SLoot, new Action<Player, int>(OnLoot));
    }

    private static bool Two(string text, out float x, out float y)
    {
        y = x = 0f;
        string[] p = text.Split(',');
        return p.Length == 2 && float.TryParse(p[0].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out x) && float.TryParse(p[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out y);
    }

    internal override void OnEnter(Member m)
    {
        Spawn(m, _wait, 3000);
        Ui.Announce(P(m), "Battle Royale", _live ? L.T("Partita in corso: entri nella prossima") : L.T("Tra poco ci si lancia"), 3500, "enter");
        Push();
    }

    // Chi aspetta non ha armi: si prendono solo nella partita.
    internal override void OnSpawned(Member m) { Loadout(m, "", 0); Push(); }

    internal override void OnKilled(Member victim, Member killer, int weapon)
    {
        bool playing = _in.Remove(victim.Id);
        SpawnLater(victim, () => _wait, 4000, 3000);
        if (!playing) return;
        victim.Score = _in.Count + 1; // posizione d'arrivo
        Clear(victim);
        Ui.Announce(P(victim), L.T("{0}° posto", victim.Score), L.T("Aspetta qui la prossima partita"), 4000, "lose");
        if (killer != null && _in.Contains(killer.Id)) Xp(killer, KillXp, "Battle Royale");
        CheckEnd();
    }

    internal override void OnLeave(Member m)
    {
        _nextLoot.Remove(m.Id);
        if (Srv.Online(m.Id)) Clear(m);
        if (_in.Remove(m.Id)) CheckEnd();
        Push();
    }

    private void Clear(Member m)
    {
        P(m).TriggerEvent(RoyaleNames.CCrates, "");
        P(m).TriggerEvent(RoyaleNames.CZone, 0f, 0f, 0f, 0f, 0f, 0f, 0, 0, 0);
    }

    protected override void OnSecond()
    {
        if (_live) { Zone(); return; }
        if (Members.Count == 0) { _countdown = -1; _pause = 0; return; }
        if (_pause > 0) { _pause--; return; }
        int need = Members.Count >= 2 ? CountdownSeconds : AloneSeconds;
        if (_countdown < 0) { _countdown = need; Push(); }
        else if (_countdown > need) { _countdown = need; Push(); } // e' arrivato qualcuno: si parte prima
        else if (--_countdown <= 0) Start();
    }

    private void Start()
    {
        _map = Pick(_maps);
        _live = true;
        _countdown = -1;
        _in.Clear();
        _taken.Clear();
        _crates.Clear();
        for (int i = 0; i < CratesPerMap; i++) { Around(_map.R * 0.9f, out float x, out float y); _crates.Add((x, y)); }
        string crates = string.Join(";", _crates.Select(c => string.Format(CultureInfo.InvariantCulture, "{0:0.#},{1:0.#}", c.X, c.Y)));
        foreach (Member m in Members.Values)
        {
            m.Kills = m.Score = 0;
            if (!m.Alive) continue; // sta ricomparendo: gioca la prossima
            _in.Add(m.Id);
            Loadout(m, "WEAPON_KNIFE:1", 0);
            Around(_map.R * 0.6f, out float x, out float y);
            P(m).TriggerEvent(RoyaleNames.CCrates, crates);
            P(m).TriggerEvent(RoyaleNames.CDrop, x, y, RoyaleNames.DropHeight);
            Ui.Announce(P(m), _map.Name, L.T("F apre il paracadute. Cerca le casse gialle"), 5000);
        }
        _started = _in.Count;
        _phase = -1;
        _ring = new Ring { X = _map.X, Y = _map.Y, R = _map.R, ToX = _map.X, ToY = _map.Y, ToR = _map.R };
        NextPhase();
        if (_in.Count == 0) Stop();
    }

    private void Around(float radius, out float x, out float y)
    {
        double a = Rng.NextDouble() * Math.PI * 2, d = Math.Sqrt(Rng.NextDouble()) * radius;
        x = _map.X + (float)(Math.Cos(a) * d);
        y = _map.Y + (float)(Math.Sin(a) * d);
    }

    private void NextPhase()
    {
        if (_phase >= Phases.Length - 1) return;
        var p = Phases[++_phase];
        _ring = Ring.Next(_ring.ToX, _ring.ToY, _ring.ToR, p.Keep, Rng.NextDouble(), Rng.NextDouble(), p.Wait * 1000, p.Shrink * 1000);
        _phaseAt = GetGameTimer();
        foreach (Member m in Playing()) P(m).TriggerEvent(RoyaleNames.CZone, _ring.X, _ring.Y, _ring.R, _ring.ToX, _ring.ToY, _ring.ToR, _ring.WaitMs, _ring.ShrinkMs, _in.Count);
        Push();
    }

    private IEnumerable<Member> Playing() => Members.Values.Where(m => _in.Contains(m.Id)).ToArray();

    private void Zone()
    {
        int elapsed = (int)(GetGameTimer() - _phaseAt);
        _ring.At(elapsed, out float x, out float y, out float r);
        int hurt = Phases[Math.Max(0, _phase)].Hurt;
        foreach (Member m in Playing())
        {
            if (!m.Alive) continue;
            Vector3 at = Srv.Position(m.Id);
            float dx = at.X - x, dy = at.Y - y;
            if (dx * dx + dy * dy <= r * r) { m.OutOfZone = 0; continue; }
            if (m.OutOfZone++ == 0) Ui.Notify(P(m), "warn", L.T("Sei fuori dal cerchio: rientra"));
            if (m.OutOfZone > 2) P(m).TriggerEvent(Ev.CHurt, hurt, 0);
        }
        if (elapsed >= _ring.WaitMs + _ring.ShrinkMs) NextPhase();
        // Un client che non si fa male non blocca la partita per tutti: dopo l'ultima stretta esce dal gioco.
        if (_phase == Phases.Length - 1 && elapsed > _ring.WaitMs + _ring.ShrinkMs + 60000) Stop();
    }

    private void CheckEnd()
    {
        if (!_live) return;
        foreach (Member m in Playing()) P(m).TriggerEvent(RoyaleNames.CAlive, _in.Count);
        Push();
        if (_in.Count > (_started > 1 ? 1 : 0)) return;
        Member winner = _in.Count == 1 ? Members.TryGetValue(_in.First(), out Member w) ? w : null : null;
        if (winner != null && _started > 1)
        {
            winner.Score = 1;
            AnnounceAll(L.T("{0} vince", winner.Name), _map.Name, 6000, m => m == winner ? "win" : "info");
            Pay(winner, PrizePerPlayer * _started, L.T("Vittoria"));
            Xp(winner, WinXp, L.T("Vittoria"), true);
        }
        Stop();
    }

    private void Stop()
    {
        _live = false;
        _pause = PauseSeconds;
        foreach (Member m in Playing()) { Clear(m); BackLater(m); }
        _in.Clear();
        Push();
    }

    private async void BackLater(Member m)
    {
        await Delay(6000);
        On.Try("ritorno", () => { if (!_live && Members.TryGetValue(m.Id, out Member now) && now == m && m.Alive) Spawn(m, _wait, 3000); });
    }

    private void OnLoot(Player p, int crate)
    {
        int id = int.Parse(p.Handle);
        long now = GetGameTimer();
        if (!_live || !_in.Contains(id) || crate < 0 || crate >= _crates.Count || !Members.TryGetValue(id, out Member m) || !m.Alive) return;
        if (_nextLoot.TryGetValue(id, out long next) && now < next) return;
        _nextLoot[id] = now + LootEveryMs;
        Vector3 at = Srv.Position(id);
        float dx = at.X - _crates[crate].X, dy = at.Y - _crates[crate].Y;
        if (dx * dx + dy * dy > RoyaleNames.ServerDistance * RoyaleNames.ServerDistance || !_taken.Add(crate)) return;
        foreach (Member o in Playing()) P(o).TriggerEvent(RoyaleNames.CTaken, crate);
        string[] w = Pick(Weapons).Split(':');
        p.TriggerEvent(Ev.CWeapon, w[0], int.Parse(w[1]));
        if (Rng.Next(3) == 0) { p.TriggerEvent(Ev.CHeal, 50); Ui.Notify(p, "ok", L.T("Arma e cure")); }
        else Ui.Notify(p, "ok", L.T("Arma trovata"));
    }

    private void Push()
    {
        string sub = _live ? L.T("{0}: {1} in gioco su {2}", _map.Name, _in.Count, _started) : Members.Count < 2 ? L.T("Da solo parte un lancio di prova") : L.T("Si parte tra poco");
        PushAll(MatchJson("Battle Royale", sub, _live ? -1 : _countdown, Members.Values.Where(m => _live && _in.Contains(m.Id)).OrderByDescending(m => m.Kills).Take(6), m => m.Kills.ToString()));
    }
}
