using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo;

/// <summary>
/// Danno delle armi nel PvP. Il server tiene i valori (F10 > Danno armi, guida F1) e li manda a tutti;
/// il danno di ogni colpo lo misura chi lo riceve e il server lo passa a chi ha sparato.
/// </summary>
public sealed class DamageServer : BaseScript
{
    private const string Key = "danno:", BaseKey = "base:";
    private readonly DamageBook _book;
    private readonly RpcHost _rpc;
    private readonly HashSet<string> _warned = new(StringComparer.Ordinal);
    private List<DamageWeapon> _shown = new();
    private string _published = "", _heads = "";

    public DamageServer()
    {
        _book = DamageBook.Parse(LoadResourceFile(GetCurrentResourceName(), "data/armi.txt"));
        foreach (string line in _book.Errors) Log(L.T("riga non valida in armi.txt: {0}", line));
        foreach (DamageWeapon w in _book.All)
        {
            if (w.Gta && DamageBook.Number(GetResourceKvpString(BaseKey + w.Name), out double real)) w.Base = w.Damage = real;
            DamageBook.Load(w, GetResourceKvpString(Key + w.Name));
        }

        _rpc = new RpcHost(EventHandlers, (name, args) => TriggerEvent(name, args), id => Players[id]);
        _rpc.Add("danno:list", 300, (id, s, n) => ListJson());
        _rpc.Add("danno:set", 200, (id, s, n) => { NeedAdmin(id); Set(id, s); return ListJson(); });
        _rpc.Add("danno:reset", 300, (id, s, n) => { NeedAdmin(id); Restore(id, s); return ListJson(); });

        OnServer.Net(EventHandlers, DamageNames.SHit, (p, id, a) => OnHit(id, a.Int(0), a.Int(1), a.Int(2), a.Int(3)));
        OnServer.Net(EventHandlers, DamageNames.SBase, (p, id, a) => OnBase(id, a.Str(0), a.Str(1)));
        Tick += Refresh;
    }

    private static void Log(string text) => Debug.WriteLine("[ench_danno] " + text);

    private static void NeedAdmin(int id)
    {
        if (!Perms.Has(id, AdminPerms.Server)) throw new RpcHost.UserError(L.T("Non hai i permessi"));
    }

    /// <summary>Modalità in cui valgono valori, numeri e colpo in testa: "set ench_danno_modi arena,duello" per aggiungerne.</summary>
    private static string[] Modes() => GetConvar("ench_danno_modi", "arena").Split(new[] { ',', ' ', '|' }, StringSplitOptions.RemoveEmptyEntries);

    /// <summary>Modalità in cui cambia solo il colpo in testa, mortale con ogni arma da fuoco: "set ench_danno_testa_modi pvp,pvpsquadre".</summary>
    private static string[] HeadModes() => GetConvar("ench_danno_testa_modi", "pvp,pvpsquadre").Split(new[] { ',', ' ', '|' }, StringSplitOptions.RemoveEmptyEntries);

    private async Task Refresh()
    {
        On.Try("danno", () => { _rpc.Announce(); Publish(false); });
        await Delay(5000);
    }

    // ------------------------------------------------------------------ valori
    /// <summary>Solo le armi che l'Arena da' davvero, nell'ordine di armi.txt.</summary>
    private void Publish(bool tell)
    {
        string arms = GetConvar("ench_arena_armi", "");
        var names = new HashSet<string>(arms.Split(',').Select(x => x.Split(':')[0].Trim()).Where(x => x.Length > 0), StringComparer.Ordinal);
        _shown = names.Count == 0 ? _book.All.ToList() : _book.All.Where(w => names.Contains(w.Name)).ToList();
        foreach (string n in names) if (_book.Get(n) == null && _warned.Add(n)) Log(L.T("{0} non è in data/armi.txt: il suo danno non si vede e non si cambia", n));

        string pack = DamageBook.Pack(Modes(), _shown);
        string heads = string.Join(",", HeadModes());
        if (heads != _heads) { _heads = heads; GlobalState.Set(DamageNames.HeadBag, heads, true); }
        if (pack != _published) { _published = pack; GlobalState.Set(DamageNames.Bag, pack, true); }
        if (!tell) return;
        string json = Json.Obj("action", "pvpDamage", "weapons", WeaponsJson());
        foreach (Player p in Players) Ui.Push(p, json);
    }

    private Json.Raw WeaponsJson()
    {
        var own = WeaponList.Parse(GetConvar(WeaponList.Convar, "")).ToDictionary(w => w[0], w => w[2], StringComparer.Ordinal);
        return Json.Arr(_shown.Select(w => Json.Obj("id", w.Name, "label", own.TryGetValue(w.Name, out string label) ? label : w.Label, "kind", w.Kind,
            "damage", w.Damage, "base", w.Base, "head", w.Head, "baseHead", w.BaseHead)));
    }

    private string ListJson() => Json.Obj("weapons", WeaponsJson());

    /// <param name="text">ARMA|danno|1 (1 = colpo in testa mortale)</param>
    private void Set(int admin, string text)
    {
        string[] p = (text ?? "").Split('|');
        DamageWeapon w = p.Length == 3 ? _book.Get(p[0]) : null;
        if (w == null) throw new RpcHost.UserError(L.T("Arma non valida"));
        if (!DamageBook.Number(p[1], out double damage)) throw new RpcHost.UserError(L.T("Il danno va da {0} a {1}", DamageBook.Min, DamageBook.Max));
        if (p[2] != "0" && p[2] != "1") throw new RpcHost.UserError(L.T("Richiesta non valida"));
        w.Damage = damage;
        w.Head = p[2] == "1";
        if (w.Changed) SetResourceKvp(Key + w.Name, DamageBook.Save(w)); else DeleteResourceKvp(Key + w.Name);
        Audit.Log(admin, "admin:danno", w.Name + " " + DamageBook.Save(w));
        Publish(true);
    }

    /// <param name="name">arma, oppure "*" = tutte</param>
    private void Restore(int admin, string name)
    {
        var list = name == "*" ? _book.All.ToList() : _book.All.Where(w => w.Name == name).ToList();
        if (list.Count == 0) throw new RpcHost.UserError(L.T("Arma non valida"));
        foreach (DamageWeapon w in list)
        {
            w.Damage = w.Base;
            w.Head = w.BaseHead;
            DeleteResourceKvp(Key + w.Name);
        }
        Audit.Log(admin, "admin:danno", name + " originale");
        Publish(true);
    }

    /// <summary>Danno vero di un'arma del gioco base, letto dal gioco del proprietario: solo il suo client e' creduto.</summary>
    private void OnBase(int id, string name, string text)
    {
        DamageWeapon w = Perms.IsOwner(id) ? _book.Get(name) : null;
        if (w == null || !w.Gta || !DamageBook.Number(text, out double real) || Math.Abs(real - w.Base) < 0.05) return;
        bool untouched = Math.Abs(w.Damage - w.Base) <= 0.001;
        w.Base = real;
        if (untouched) w.Damage = real;
        SetResourceKvp(BaseKey + w.Name, DamageBook.Text(real));
        Log(L.T("danno originale di {0}: {1}", w.Label, DamageBook.Text(real)));
        Publish(true);
    }

    // ------------------------------------------------------------------ numeri
    private static string ModeOf(int id) => GetStateBagValue("player:" + id, Ev.BagMode) as object as string ?? "";

    /// <summary>Lo dice chi e' stato colpito; serve solo a mostrare il numero, non toglie vita e non da' punti.</summary>
    private void OnHit(int victim, int shooter, int amount, int bone, int flags)
    {
        if (shooter == victim || shooter <= 0 || amount < 1 || amount > 1000 || !Srv.Online(shooter)) return;
        string mode = ModeOf(victim);
        if (mode != ModeOf(shooter) || !(Modes().Contains(mode) || HeadModes().Contains(mode)) || GetPlayerRoutingBucket(victim.ToString()) != GetPlayerRoutingBucket(shooter.ToString())) return;
        Players[shooter].TriggerEvent(DamageNames.CNumber, victim, amount, bone, flags & (DamageNames.Head | DamageNames.Kill));
    }
}
