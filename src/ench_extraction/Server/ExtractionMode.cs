using System.Globalization;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo;

/// <summary>
/// Extraction: si saccheggiano le casse e si porta il bottino alla zona di estrazione. Chi muore perde lo zaino.
/// Il server decide tutto (distanze, attese, tempo in zona). Il bottino estratto resta nel deposito del giocatore: KVP di questa risorsa.
/// Luoghi in data/raid.txt.
/// </summary>
public sealed class ExtractionMode : ModeBase
{
    private const int CrateBackMs = 60000, LootEveryMs = 600, NextRaidMs = 4000, XpPerItem = 40;
    private const string Arms = "WEAPON_PISTOL:120,WEAPON_KNIFE:1";
    private static readonly string[] Loot =
    {
        L.T("Scheda madre militare"), L.T("Lingotto d'oro"), L.T("Kit medico avanzato"), L.T("Chiave del bunker"), L.T("Munizioni perforanti"), L.T("Orologio di lusso"),
    };

    private sealed class Raid
    {
        public string License = "";
        public readonly List<string> Items = new();
        public int Stash;
        public long InZoneSince, NextLoot;
        public bool Done;
        public string Sent = "";
    }

    private readonly Spot _start = new(1440f, 1090f, 114.3f, 162f), _exit = new(1450f, 1120f, 114.3f, 0f);
    private readonly float _radius = 8f;
    private readonly List<Spot> _crates = new();
    private readonly Dictionary<int, long> _crateBack = new();
    private readonly Dictionary<int, Raid> _raids = new();
    private readonly int _seconds;

    public ExtractionMode() : base(RaidNames.Mode, "Extraction", L.T("Saccheggia le casse e raggiungi l'estrazione: se muori perdi tutto."), 1000, 24, false)
    {
        foreach (string[] p in ReadData("data/raid.txt"))
        {
            if (p.Length < 2 || !Spot.TryParse(p[1], out Spot at)) { Log(L.T("riga non valida in {0}: {1}", "raid.txt", string.Join("|", p))); continue; }
            if (p[0] == "spawn") _start = at;
            else if (p[0] == "cassa") _crates.Add(at);
            else if (p[0] == "estrazione")
            {
                _exit = at;
                if (p.Length > 2 && float.TryParse(p[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float r)) _radius = Math.Clamp(r, 2f, 30f);
            }
        }
        _seconds = Math.Clamp(GetConvarInt("ench_extraction_seconds", 12), 3, 60);
        NetHook.Event(EventHandlers, RaidNames.SLoot, new Action<Player, int>(OnLoot));
        NetHook.Event(EventHandlers, RaidNames.SHello, new Action<Player>(p => { if (_raids.TryGetValue(int.Parse(p.Handle), out Raid? r)) { r.Sent = ""; SendPlaces(p); } }));
        Tick += OnTick;
    }

    internal override void OnEnter(Member m)
    {
        string license = GetPlayerIdentifierByType(m.Id.ToString(), "license") ?? "";
        int.TryParse(GetResourceKvpString("stash:" + license) ?? "0", NumberStyles.None, CultureInfo.InvariantCulture, out int stash);
        _raids[m.Id] = new Raid { License = license, Stash = stash };
        SendPlaces(P(m));
        Spawn(m, _start, 3000);
        Ui.Announce(P(m), "Extraction", L.T("Apri le casse con E, poi resta {0} secondi nella zona verde", _seconds), 4500, "enter");
    }

    private void SendPlaces(Player p) => p.TriggerEvent(RaidNames.CPlaces, Text(_exit), _radius, string.Join(";", _crates.Select(Text)));

    private static string Text(Spot s) => string.Format(CultureInfo.InvariantCulture, "{0},{1},{2}", s.X, s.Y, s.Z);

    internal override void OnSpawned(Member m)
    {
        if (_raids.TryGetValue(m.Id, out Raid? r)) { r.Done = false; r.InZoneSince = 0; r.Sent = ""; }
        Loadout(m, Arms, 50);
    }

    internal override void OnKilled(Member victim, Member killer, int weapon)
    {
        if (_raids.TryGetValue(victim.Id, out Raid? r))
        {
            int lost = r.Items.Count;
            r.Items.Clear();
            r.InZoneSince = 0;
            if (lost > 0)
            {
                Ui.Notify(P(victim), "error", L.T("Sei morto: hai perso {0} oggetti", lost));
                if (killer != null && _raids.TryGetValue(killer.Id, out Raid? k)) Steal(killer, k, lost);
            }
            Send(victim, r, 0);
        }
        SpawnLater(victim, () => _start, 5000, 3000);
    }

    /// <summary>Chi elimina un avversario gli prende lo zaino, fino a riempire il suo.</summary>
    private void Steal(Member killer, Raid r, int items)
    {
        int taken = Math.Min(items, RaidNames.MaxItems - r.Items.Count);
        for (int i = 0; i < taken; i++) r.Items.Add(Pick(Loot));
        if (taken > 0) Ui.Notify(P(killer), "ok", L.T("Hai preso {0} oggetti dallo zaino dell'avversario", taken));
    }

    internal override void OnLeave(Member m) => _raids.Remove(m.Id);

    private void OnLoot(Player p, int crate)
    {
        int id = int.Parse(p.Handle);
        long now = GetGameTimer();
        if (crate < 0 || crate >= _crates.Count || !_raids.TryGetValue(id, out Raid? r) || !Members.TryGetValue(id, out Member m) || !m.Alive || r.Done || now < r.NextLoot) return;
        r.NextLoot = now + LootEveryMs;
        Vector3 at = Srv.Position(id);
        Spot c = _crates[crate];
        if (c.Distance2D(at) > RaidNames.ServerDistance || Math.Abs(at.Z - c.Z) > 4f) return;
        if (_crateBack.TryGetValue(crate, out long back) && now < back) { Ui.Notify(p, "warn", L.T("Cassa già vuota: si riempie tra {0} secondi", (back - now) / 1000 + 1)); return; }
        if (r.Items.Count >= RaidNames.MaxItems) { Ui.Notify(p, "warn", L.T("Zaino pieno: porta il bottino all'estrazione")); return; }
        string item = Pick(Loot);
        r.Items.Add(item);
        _crateBack[crate] = now + CrateBackMs;
        Ui.Notify(p, "ok", L.T("Raccolto: {0}", item));
        Send(m, r, now);
    }

    private async Task OnTick()
    {
        await Delay(200);
        long now = GetGameTimer();
        On.Try("extraction", () => Scan(now));
    }

    private void Scan(long now)
    {
        foreach (var kv in _raids)
        {
            if (!Members.TryGetValue(kv.Key, out Member m)) continue;
            Raid r = kv.Value;
            if (!m.Alive || r.Done) { r.InZoneSince = 0; Send(m, r, now); continue; }
            Vector3 at = Srv.Position(m.Id);
            bool inside = _exit.Distance2D(at) <= _radius && Math.Abs(at.Z - _exit.Z) <= 8f;
            if (!inside) r.InZoneSince = 0;
            else if (r.InZoneSince == 0) r.InZoneSince = now;
            else if (now - r.InZoneSince >= _seconds * 1000L) Extract(m, r);
            Send(m, r, now);
        }
    }

    private void Extract(Member m, Raid r)
    {
        int saved = r.Items.Count;
        r.Items.Clear();
        r.InZoneSince = 0;
        r.Done = true;
        m.Score += saved;
        if (saved > 0)
        {
            r.Stash += saved;
            if (r.License.Length > 0) SetResourceKvp("stash:" + r.License, r.Stash.ToString(CultureInfo.InvariantCulture));
            Xp(m, saved * XpPerItem, "Extraction", true);
        }
        Ui.Announce(P(m), L.T("Estrazione riuscita"), saved > 0 ? L.T("{0} oggetti al sicuro, {1} in deposito", saved, r.Stash) : L.T("Zaino vuoto: la prossima volta apri le casse"), 3500, saved > 0 ? "win" : "info");
        Again(m);
    }

    /// <summary>Dopo l'estrazione comincia subito un altro raid.</summary>
    private async void Again(Member m)
    {
        await Delay(NextRaidMs);
        On.Try("nuovo raid", () => { if (Members.TryGetValue(m.Id, out Member now) && now == m && m.Alive) Spawn(m, _start, 3000); });
    }

    private void Send(Member m, Raid r, long now)
    {
        int left = r.InZoneSince == 0 ? -1 : (int)Math.Max(0, _seconds * 1000L - (now - r.InZoneSince));
        // Il conto scorre nel client: si rimanda solo quando qualcosa cambia davvero.
        string state = r.Items.Count + "|" + r.Stash + "|" + (left >= 0);
        if (state == r.Sent) return;
        r.Sent = state;
        P(m)?.TriggerEvent(RaidNames.CState, r.Items.Count, r.Stash, left, _seconds);
    }
}
