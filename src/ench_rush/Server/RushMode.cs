using System.Globalization;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo;

/// <summary>
/// Rush District: rapine, fuga e rifugio. Il server decide tutto: posizione, durata, attesa, bottino, morte e denaro.
/// Il client manda solo "voglio fare questa cosa qui". Regole in RobRunGame, auto e polizia in RushMode.World.cs.
/// Bottino sporco: in memoria, si perde al riavvio. Cassaforte: KVP di questa risorsa. Contanti veri: solo ench_core.
/// </summary>
public sealed partial class RushMode : ModeBase
{
    private const int ScanMs = 500, ActMs = 300, AliveHealth = 100, Bucket1300 = 1300;
    private const string Arms = "WEAPON_PISTOL:90";

    private sealed class Seat
    {
        public string License = "";
        public Runner Runner = new();
        public string LastRunner = "", LastWorld = "";
        public long NextAct;
    }

    private readonly RobRunGame _game;
    private readonly Spot _start = new(215.8f, -810.05f, 30.73f, 340f);
    private readonly Dictionary<int, Seat> _seats = new();
    private readonly Dictionary<string, Runner> _runners = new(StringComparer.Ordinal);

    public RushMode() : base(RobRunNames.Mode, "Rush District", L.T("Rapina, scappa e porta il bottino al rifugio prima che te lo rubino."), Bucket1300, 24, false)
    {
        RobRunConfig? config = RobRunJson.Read<RobRunConfig>(LoadResourceFile(GetCurrentResourceName(), "data/rush.json"));
        if (config == null) Log(L.T("manca {0}", "data/rush.json"));
        config ??= new RobRunConfig();
        foreach (string problem in config.Clean()) Log(problem);
        _game = new RobRunGame(config, (min, max) => Rng.Next(min, max + 1)) { HourMax = Math.Clamp(GetConvarInt("ench_rush_hour_max", 3000), 0, 1000000) };
        NetHook.Event(EventHandlers, RobRunNames.ActEvent, new Action<Player, string, string>(OnAct));
        On.Event(EventHandlers, "onResourceStop", a => { if (a.Str(0) == GetCurrentResourceName() && GetResourceState(a.Str(0)) != "started") RemoveCars(); });
        Tick += OnTick;
    }

    private static long Now() => DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    private static string VaultKey(string license) => "vault:" + license;

    internal override void OnEnter(Member m)
    {
        string license = GetPlayerIdentifierByType(m.Id.ToString(), "license") ?? "";
        if (!_runners.TryGetValue(license, out Runner? known)) _runners[license] = known = new Runner();
        if (known.Vault < 0) known.Vault = long.TryParse(GetResourceKvpString(VaultKey(license)) ?? "0", NumberStyles.None, CultureInfo.InvariantCulture, out long saved) ? saved : 0;
        _seats[m.Id] = new Seat { License = license, Runner = known };
        Spawn(m, _start, 3000);
        Ui.Announce(P(m), "Rush District", L.T("Rapina, scappa e raggiungi un rifugio"), 3500, "enter");
    }

    internal override void OnSpawned(Member m) => Loadout(m, Arms, 0);

    internal override void OnKilled(Member victim, Member killer, int weapon)
    {
        if (_seats.TryGetValue(victim.Id, out Seat? s))
        {
            Vector3 at = Srv.Position(victim.Id);
            Tell(victim, _game.Step(s.Runner, false, at.X, at.Y, at.Z, Now(), out int lost), lost);
        }
        SpawnLater(victim, () => _start, 5000, 3000);
    }

    internal override void OnLeave(Member m)
    {
        if (!_seats.Remove(m.Id, out Seat? s)) return;
        _game.Leave(s.Runner, Now());
    }

    private async Task OnTick()
    {
        await Delay(ScanMs);
        long ms = GetGameTimer();
        On.Try("rush", () => Scan(Now()));
        On.Try("rush auto", () => WorldTick(ms));
    }

    private void Scan(long now)
    {
        foreach (var kv in _seats)
        {
            if (!Members.TryGetValue(kv.Key, out var m) || !m.Alive) continue;
            int ped = GetPlayerPed(kv.Key.ToString());
            if (ped == 0 || !DoesEntityExist(ped)) continue;
            Vector3 at = GetEntityCoords(ped);
            Tell(m, _game.Step(kv.Value.Runner, GetEntityHealth(ped) > AliveHealth, at.X, at.Y, at.Z, now, out int amount), amount);
        }
        _game.ExpireBags(now);
        Push(now);
    }

    private void Tell(Member m, RunnerNews news, int amount)
    {
        if (news == RunnerNews.RobberyDone) { Ui.Notify(P(m), "ok", L.T("Colpo riuscito: {0}$ sporchi. Portali a un rifugio", amount)); Xp(m, 50, "Rush District"); }
        else if (news == RunnerNews.RobberyFailed) Ui.Notify(P(m), "error", L.T("Rapina fallita"));
        else if (news == RunnerNews.BagDropped) Ui.Notify(P(m), "error", L.T("Hai perso {0}$: la borsa è a terra dove sei caduto", amount));
    }

    private void Push(long now)
    {
        if (_seats.Count == 0) return;
        string world = RobRunJson.Write(_game.World(now));
        foreach (var kv in _seats)
        {
            if (!Srv.Online(kv.Key)) continue;
            Player p = Players[kv.Key];
            Seat seat = kv.Value;
            if (seat.LastWorld != world) { seat.LastWorld = world; p.TriggerEvent(RobRunNames.WorldEvent, world); }
            string mine = RobRunJson.Write(_game.View(seat.Runner, now));
            if (seat.LastRunner != mine) { seat.LastRunner = mine; p.TriggerEvent(RobRunNames.RunnerEvent, mine); }
        }
    }

    private void OnAct(Player player, string action, string id)
    {
        int src = int.Parse(player.Handle);
        if (!_seats.TryGetValue(src, out Seat? seat) || !Members.TryGetValue(src, out var m)) return;
        long ms = GetGameTimer(), now = Now();
        if (ms < seat.NextAct) return;
        seat.NextAct = ms + ActMs;
        if (action == "hello") { seat.LastRunner = seat.LastWorld = ""; return; }
        if (id == null || id.Length > 64 || !m.Alive) return;

        int ped = GetPlayerPed(player.Handle);
        if (ped == 0 || !DoesEntityExist(ped) || GetEntityHealth(ped) <= AliveHealth) return;
        Runner r = seat.Runner;
        Vector3 at = GetEntityCoords(ped);
        r.X = at.X; r.Y = at.Y; r.Z = at.Z;
        r.HasPosition = true;
        if (GetVehiclePedIsIn(ped, false) != 0) { Ui.Notify(player, "warn", L.T("Scendi dal veicolo")); return; }

        if (action == "rob")
        {
            string? refused = _game.Start(r, id, now);
            if (refused != null) Ui.Notify(player, "warn", refused);
            else Ui.Notify(player, "info", L.T("Rapina iniziata: resta vicino alla cassa"));
        }
        else if (action == "bag")
        {
            int found = _game.TakeBag(r, id, now);
            if (found > 0) Ui.Notify(player, "ok", L.T("Borsa raccolta: {0}$ sporchi", found));
        }
        else if (action == "vault" && _game.AtRefuge(r)) UseVault(player, src, seat, now);
        Push(now);
    }

    private void UseVault(Player player, int src, Seat seat, long now)
    {
        Runner r = seat.Runner;
        if (r.Dirty > 0)
        {
            int amount = r.Dirty;
            r.Dirty = 0;
            Move(seat, amount);
            Ui.Notify(player, "ok", L.T("{0}$ al sicuro nella cassaforte", amount));
            return;
        }
        long left = Math.Min(r.Vault, _game.HourLeft(r, now));
        if (r.Vault <= 0) { Ui.Notify(player, "info", L.T("La cassaforte è vuota")); return; }
        if (left <= 0) { Ui.Notify(player, "warn", L.T("Hai già prelevato il massimo di quest'ora ({0}$)", _game.HourMax)); return; }
        // Prima si toglie dalla cassaforte, poi si paga: un errore a meta' non crea mai denaro.
        Move(seat, -left);
        r.Paid.Add((now, left));
        TriggerEvent(Ev.LWage, Token.Get(), src, (int)left, "Rush District");
        Ui.Notify(player, "money", "+$" + left + "  Rush District");
    }

    private static void Move(Seat seat, long amount)
    {
        seat.Runner.Vault += amount;
        SetResourceKvp(VaultKey(seat.License), seat.Runner.Vault.ToString(CultureInfo.InvariantCulture));
    }
}
