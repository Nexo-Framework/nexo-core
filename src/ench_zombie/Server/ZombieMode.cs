using System.Globalization;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo;

/// <summary>
/// Zombie: ondate in cooperativa. Gli zombie li crea il server; li muove il client che li ha vicini (ZombieClient).
/// Chi muore rientra all'ondata dopo; se cadono tutti si ricomincia da capo. Luoghi in data/luoghi.txt.
/// Categorie, boss, radar e recupero si cambiano da F1 (ZombieBook) e restano dopo il riavvio.
/// </summary>
public sealed class ZombieMode : ModeBase
{
    private const int BreakSeconds = 10, AskEveryMs = 1500, KillXp = 8, WaveXp = 60, WavePay = 20, BodyMs = 5000, LoadMs = 30000;
    private static readonly string[] Models = { "u_m_y_zombie_01", "a_m_m_tramp_01", "a_m_m_hillbilly_01", "a_m_o_tramp_01", "a_f_m_tramp_01", "a_m_m_hillbilly_02" };
    private const string SaveKey = "zombie:regole";

    private sealed class Walker { public int Ped; public long Born, DeadAt; public bool Seen; public string Kind; public readonly LostWatch Lost = new(); public bool Boss => Kind == ZombieBook.Boss; }

    private readonly List<(string Name, Spot At)> _places = new();
    private readonly List<Walker> _walkers = new();
    private readonly Dictionary<int, long> _asked = new();
    private (string Name, Spot At) _place;
    /// <summary>Chi deve ancora comparire, compresi quelli persi e rimessi in fila.</summary>
    private readonly List<ZombieOrder> _queue = new();
    /// <summary>Categorie che in questa ondata non si caricano: al loro posto zombie comuni.</summary>
    private readonly HashSet<string> _broken = new();
    private readonly ZombieBook _book;
    private readonly RpcHost _rpc;
    private int _wave, _rest = 5;
    private bool _bossSpawned;
    private long _nextAskAt;

    public ZombieMode() : base(ZombieNames.Mode, "Zombie", L.T("Sopravvivi alle ondate insieme agli altri."), 620, 12, false)
    {
        foreach (string[] p in ReadData("data/luoghi.txt"))
            if (p[0] == "luogo" && p.Length > 2 && Spot.TryParse(p[2], out Spot at)) _places.Add((p[1], at));
            else Log(L.T("riga non valida in {0}: {1}", "luoghi.txt", string.Join("|", p)));
        if (_places.Count == 0) _places.Add(("Sandy Shores", new Spot(1839.6f, 3672.9f, 34.3f, 210f)));
        _place = _places[0];
        NetHook.Event(EventHandlers, ZombieNames.SSpots, new Action<Player, string>(OnSpots));
        On.Event(EventHandlers, "onResourceStop", a => { if (a.Str(0) == GetCurrentResourceName() && GetResourceState(a.Str(0)) != "started") Wipe(); });
        _book = ZombieBook.Parse(GetResourceKvpString(SaveKey));
        _rpc = new RpcHost(EventHandlers, (name, args) => TriggerEvent(name, args), id => Players[id]);
        _rpc.Add("zombie:get", 300, (id, s, n) => RulesJson(id));
        _rpc.Add("zombie:set", 100, (id, s, n) => { Change(id, s); return RulesJson(id); });
        Tick += Watch;
        Tick += Share;
    }

    // ------------------------------------------------------------------ impostazioni (F1)
    private async Task Share()
    {
        On.Try("zombie", () => { _rpc.Announce(); GlobalState.Set(ZombieNames.Rules, _book.Pack(), true); });
        await Delay(5000);
    }

    private string RulesJson(int id) => Json.Obj("can", Perms.Has(id, AdminPerms.Server), "rules", RulesArray());

    private Json.Raw RulesArray() => Json.Arr(ZombieBook.Rules.Select(r => Json.Obj("key", r.Key, "value", _book[r.Key], "base", r.Base, "min", r.Min, "max", r.Max)));

    /// <param name="text">"regola:valore", oppure "*" = tutto come di fabbrica</param>
    private void Change(int id, string text)
    {
        if (!Perms.Has(id, AdminPerms.Server)) throw new RpcHost.UserError(L.T("Non hai i permessi"));
        string[] p = (text ?? "").Split(':');
        if (text == "*") _book.Reset();
        else if (p.Length != 2 || !_book.Set(p[0], p[1])) throw new RpcHost.UserError(L.T("Valore non valido"));
        SetResourceKvp(SaveKey, _book.Pack());
        GlobalState.Set(ZombieNames.Rules, _book.Pack(), true);
        Audit.Log(id, "admin:zombie", text == "*" ? "originale" : text);
        string json = Json.Obj("action", "zombieRules", "rules", RulesArray());
        foreach (Player o in Players) Ui.Push(o, json);
    }

    /// <summary>Senza la risorsa del Taiko Hammer la mischia e' la mazza di GTA.</summary>
    private static string ArmsNow(int wave) => GetResourceState("gog_taiko_hammer") == "started" ? Waves.Arms(wave) : Waves.Arms(wave).Replace("WEAPON_TAIKO_HAMMER", "WEAPON_BAT");
    private static bool Ready(string kind) => GetResourceState(ZombieBook.Kind(kind).Resource) == "started";

    internal override void OnEnter(Member m)
    {
        if (Members.Count == 1) Reset();
        P(m).TriggerEvent(Ev.CTeam, 1); // fra compagni non ci si ferisce
        Spawn(m, _place.At, 4000);
        Ui.Announce(P(m), "Zombie", _wave > 0 ? L.T("Ondata {0} in corso", _wave) : _place.Name, 3500, "enter");
    }

    internal override void OnSpawned(Member m)
    {
        P(m).TriggerEvent(Ev.CTeam, 1);
        Loadout(m, ArmsNow(Math.Max(1, _wave)), 50);
        Push();
    }

    internal override void OnKilled(Member victim, Member killer, int weapon)
    {
        Push();
        if (Members.Values.Any(m => m.Alive)) { Ui.Notify(P(victim), "info", L.T("Rientri alla prossima ondata")); return; }
        AnnounceAll(L.T("Siete caduti"), L.T("Siete arrivati all'ondata {0}", Math.Max(1, _wave)), 6000, m => "lose");
        Reset();
        _rest = 12;
        foreach (Member m in Members.Values) { m.Score = 0; SpawnLater(m, () => _place.At, 6000, 4000); }
    }

    internal override void OnLeave(Member m)
    {
        _asked.Remove(m.Id);
        if (Srv.Online(m.Id)) P(m).TriggerEvent(Ev.CTeam, -1);
        if (Members.Count == 0) { Reset(); return; }
        Push();
    }

    private void Reset()
    {
        Wipe();
        _queue.Clear();
        _broken.Clear();
        _wave = 0;
        _bossSpawned = false;
        _rest = 6;
        _place = Pick(_places);
    }

    private void Wipe()
    {
        foreach (Walker w in _walkers) if (DoesEntityExist(w.Ped)) DeleteEntity(w.Ped);
        _walkers.Clear();
    }

    protected override void OnSecond()
    {
        if (Members.Count == 0) return;
        if (_queue.Count > 0 || _walkers.Any(w => w.DeadAt == 0)) return;
        if (_wave > 0 && !_bossSpawned)
        {
            // Finite le comparse dell'ondata, arriva il boss finale (se la sua risorsa e' accesa).
            _bossSpawned = true;
            if (_book["boss.acceso"] == 1 && Ready(ZombieBook.Boss))
            {
                _queue.Add(new ZombieOrder { Kind = ZombieBook.Boss });
                AnnounceAll(L.T("Boss finale"), L.T("Arriva {0}", "Tarantula"), 4000);
                Push();
                return;
            }
        }
        if (_rest > 0)
        {
            if (_rest-- == BreakSeconds && _wave > 0) WaveDone();
            if (_rest % 5 == 0) Push();
            return;
        }
        if (!Members.Values.Any(m => m.Alive)) return;
        _wave++;
        _bossSpawned = false;
        _broken.Clear();
        _queue.AddRange(_book.Fill(_wave, Members.Count, Ready, Rng));
        _rest = BreakSeconds;
        foreach (Member m in Members.Values.Where(m => m.Alive)) Loadout(m, ArmsNow(_wave), 50); // munizioni e armi nuove
        AnnounceAll(L.T("Ondata {0}", _wave), _queue.All(o => o.Kind == ZombieBook.Beast) ? L.T("Solo Armadillo: {0} in arrivo", _queue.Count) : L.T("{0} zombie in arrivo", _queue.Count), 3000);
        Push();
    }

    private void WaveDone()
    {
        AnnounceAll(L.T("Ondata {0} superata", _wave), L.T("La prossima tra {0} secondi", BreakSeconds), 3000);
        foreach (Member m in Members.Values.ToArray())
        {
            if (!m.Alive) { Spawn(m, _place.At, 4000); continue; }
            Xp(m, WaveXp, "Zombie");
            Pay(m, WavePay, "Zombie");
            P(m).TriggerEvent(Ev.CHeal, 0);
        }
    }

    /// <summary>Chiede i punti a un giocatore vivo: solo il suo gioco conosce il terreno. Il server controlla la distanza.</summary>
    private void Ask(long now)
    {
        if (_queue.Count == 0 || now < _nextAskAt) return;
        _nextAskAt = now + AskEveryMs;
        int room = Math.Min(_queue.Count, Waves.MaxAlive - _walkers.Count(w => w.DeadAt == 0));
        Member[] alive = Members.Values.Where(m => m.Alive).ToArray();
        if (room <= 0 || alive.Length == 0) return;
        Member m = Pick(alive);
        _asked[m.Id] = now + 4000;
        P(m).TriggerEvent(ZombieNames.CSpots, Math.Min(room, 5));
    }

    private void OnSpots(Player p, string text)
    {
        int id = int.Parse(p.Handle);
        if (!_asked.TryGetValue(id, out long until) || !Members.ContainsKey(id)) return;
        _asked.Remove(id);
        if (GetGameTimer() > until || text == null || text.Length > 400) return;
        Vector3 at = Srv.Position(id);
        foreach (string one in text.Split(';').Take(5))
        {
            if (_queue.Count == 0 || _walkers.Count(w => w.DeadAt == 0) >= Waves.MaxAlive) return;
            if (!Spot.TryParse(one + ",0", out Spot s)) continue;
            float d = s.Distance2D(at);
            if (d < ZombieNames.MinDistance || d > ZombieNames.MaxDistance || Math.Abs(s.Z - at.Z) > 40f) continue;
            Create(s);
        }
        Push();
    }

    private void Create(Spot s)
    {
        ZombieOrder next = _queue[0];
        _queue.RemoveAt(0);
        if (next.Kind != ZombieBook.Boss && _broken.Contains(next.Kind)) next = new ZombieOrder { Kind = ZombieBook.Common };
        // Prima ondata, o risorsa Rhizome spenta: gli zombie di GTA.
        bool gta = next.Kind == ZombieBook.Common && (_wave < 2 || _broken.Contains(ZombieBook.Common) || !Ready(ZombieBook.Common));
        int ped = CreatePed(4, (uint)GetHashKey(Pick(gta ? Models : ZombieBook.Kind(next.Kind).Models)), s.X, s.Y, s.Z, Rng.Next(360), true, true);
        if (ped == 0) { Broken(next, gta); return; }
        SetEntityRoutingBucket(ped, Bucket);
        StateBag bag = Entity.FromHandle(ped)?.State;
        bag?.Set(ZombieNames.Life, next.Health > 0 ? next.Health : _book.Health(next.Kind, _wave), true);
        bag?.Set(ZombieNames.Bag, _wave, true);
        _walkers.Add(new Walker { Ped = ped, Born = GetGameTimer(), Kind = next.Kind });
    }

    /// <summary>Il personaggio non compare: il boss si salta, gli altri diventano zombie comuni (quelli di GTA, se mancano anche i comuni).</summary>
    private void Broken(ZombieOrder order, bool gta)
    {
        if (order.Kind == ZombieBook.Boss) { Log(L.T("{0} non si carica: ondata {1} senza boss", "tarantula", _wave)); return; }
        if (!gta && _broken.Add(order.Kind)) Log(L.T("{0} non si carica: ondata {1} con gli zombie normali", order.Kind, _wave));
        _queue.Add(new ZombieOrder { Kind = ZombieBook.Common });
    }

    /// <summary>Rimette in gioco uno zombie perso: stessa categoria e stessa vita, vicino ai giocatori. Il boss resta boss.</summary>
    private void Again(Walker w, int health)
    {
        _walkers.Remove(w);
        _queue.Insert(0, new ZombieOrder { Kind = w.Kind, Health = health > 100 ? Math.Max(120, health) : 0 });
    }

    private async Task Watch()
    {
        await Delay(250);
        if (Members.Count > 0) On.Try("zombie", () => { long now = GetGameTimer(); Count(now); Ask(now); });
    }

    private void Count(long now)
    {
        bool changed = false;
        Vector3[] alive = Members.Values.Where(m => m.Alive).Select(m => Srv.Position(m.Id)).ToArray();
        foreach (Walker w in _walkers.ToArray())
        {
            if (!DoesEntityExist(w.Ped))
            {
                if (w.DeadAt == 0 && now - w.Born <= 3000) continue;
                // Sparito senza morire (nessuno vicino): torna in fila.
                if (w.DeadAt == 0) Again(w, 0); else _walkers.Remove(w);
                changed = true;
                continue;
            }
            if (w.DeadAt > 0) { if (now - w.DeadAt > BodyMs) { DeleteEntity(w.Ped); _walkers.Remove(w); } continue; }
            // Un animale puo' essere morto e avere ancora piu' di 100 di vita: allora parla chi l'ha ucciso.
            int health = GetEntityHealth(w.Ped), killer = GetPedSourceOfDeath(w.Ped);
            if (!w.Seen && killer == 0)
            {
                // Vita ancora a zero = nessun gioco l'ha caricato. Se non arriva, l'ondata continua con gli altri zombie (o senza boss).
                if (health >= 100) w.Seen = true;
                else if (now - w.Born > LoadMs)
                {
                    DeleteEntity(w.Ped);
                    _walkers.Remove(w);
                    Broken(new ZombieOrder { Kind = w.Kind }, false);
                    changed = true;
                }
                continue;
            }
            if (now - w.Born > 1500 && (health < 100 || killer != 0))
            {
                w.DeadAt = now;
                changed = true;
                Member m = Members.Values.FirstOrDefault(o => GetPlayerPed(o.Id.ToString()) == killer);
                if (m != null) { m.Score++; Xp(m, KillXp, "Zombie"); }
                continue;
            }
            Vector3 at = GetEntityCoords(w.Ped);
            float best = -1f, drop = 0f;
            foreach (Vector3 p in alive)
            {
                float d = Vector3.Distance(p, at);
                if (best < 0f || d < best) { best = d; drop = p.Z - at.Z; }
            }
            if (!w.Lost.Check(at.X, at.Y, at.Z, best, drop, _book["recupero"] * 1000, now)) continue;
            DeleteEntity(w.Ped);
            Again(w, health);
            changed = true;
        }
        if (changed) Push();
    }

    private void Push()
    {
        int left = _queue.Count + _walkers.Count(w => w.DeadAt == 0);
        bool boss = _queue.Any(o => o.Kind == ZombieBook.Boss) || _walkers.Any(w => w.Boss && w.DeadAt == 0);
        string sub = boss ? L.T("Boss finale: {0}", "Tarantula")
            : left > 0 ? L.T("{0} zombie rimasti", left) : L.T("La prossima ondata sta per arrivare");
        PushAll(MatchJson(_wave > 0 ? L.T("Ondata {0}", _wave) : "Zombie", sub, -1, Members.Values.OrderByDescending(m => m.Score).Take(8), m => m.Alive ? m.Score.ToString() : L.T("{0} (a terra)", m.Score)));
    }
}
