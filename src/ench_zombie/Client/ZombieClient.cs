using System.Globalization;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo;

/// <summary>
/// Zombie, lato client: ogni giocatore muove gli zombie che il gioco ha affidato a lui e li manda sul vivo piu' vicino.
/// Morsi, balzi e contraccolpi stanno in ZombieBites.
/// </summary>
public sealed class ZombieClient : BaseScript
{
    private const string Walk = "move_m@drunk@verydrunk";
    private static readonly Dictionary<int, string> KindOf = ZombieBook.Kinds.SelectMany(k => k.Models.Select(m => (m, k.Id))).ToDictionary(x => GetHashKey(x.m), x => x.Id);
    private readonly HashSet<int> _ready = new();
    private readonly Dictionary<int, (int Prey, int Until)> _going = new();
    private readonly Random _rng = new();
    private readonly ZombieBites _bites = new();
    private List<Undead> _near = new();
    private ZombieBook _book = new();
    private string _pack = "", _radar = "";
    private bool _on;
    private uint _group;

    public ZombieClient()
    {
        _on = GetStateBagValue("player:" + GetPlayerServerId(PlayerId()), Ev.BagMode) as object as string == ZombieNames.Mode;
        On.Event(EventHandlers, Ev.CMode, a =>
        {
            bool was = _on;
            _on = a.Str(0) == ZombieNames.Mode;
            _ready.Clear();
            _going.Clear();
            _near = new List<Undead>();
            if (was && !_on) Radar("");
        });
        On.Event(EventHandlers, ZombieNames.CSpots, a => Spots(a.Int(0)));
        On.Event(EventHandlers, "gameEventTriggered", a => { if (_on && a.Str(0) == "CEventNetworkEntityDamage" && a.Raw(1) is IList<object> args) _bites.Punch(args, _near, _book); });
        Tick += OnTick;
        Tick += OnFrame;
    }

    /// <summary>Alla minimappa: gli zombie vivi, in arancione. Il radar di nexo_minimappa li mostra al passaggio della linea.</summary>
    private void Radar(string peds)
    {
        if (peds == _radar) return;
        _radar = peds;
        TriggerEvent("nexo_minimappa:client:npc", peds);
    }

    /// <summary>Velocita', che il gioco dimentica a ogni fotogramma, e attacchi.</summary>
    private async Task OnFrame()
    {
        if (!_on || _near.Count == 0) { await Delay(300); return; }
        On.Try("zombie", () => _bites.Frame(_near, _book, ped => _going.Remove(ped)));
    }

    /// <summary>Punti sul terreno, fuori dalla vista ravvicinata, tutto attorno al giocatore.</summary>
    private void Spots(int count)
    {
        Vector3 me = GetEntityCoords(PlayerPedId(), false);
        var found = new List<string>();
        for (int i = 0; i < count * 6 && found.Count < count; i++)
        {
            double angle = _rng.NextDouble() * Math.PI * 2, far = 38 + _rng.NextDouble() * 45;
            float x = me.X + (float)(Math.Cos(angle) * far), y = me.Y + (float)(Math.Sin(angle) * far);
            Vector3 safe = new(0f, 0f, 0f);
            if (!GetSafeCoordForPed(x, y, me.Z, false, ref safe, 16))
            {
                float z = 0f;
                if (!GetGroundZFor_3dCoord(x, y, me.Z + 25f, ref z, false)) continue;
                safe = new Vector3(x, y, z + 1f);
            }
            float d = (float)Math.Sqrt((safe.X - me.X) * (safe.X - me.X) + (safe.Y - me.Y) * (safe.Y - me.Y));
            if (d < ZombieNames.MinDistance + 3f || d > ZombieNames.MaxDistance - 3f || Math.Abs(safe.Z - me.Z) > 35f) continue;
            found.Add(string.Format(CultureInfo.InvariantCulture, "{0:0.0},{1:0.0},{2:0.0}", safe.X, safe.Y, safe.Z));
        }
        if (found.Count > 0) TriggerServerEvent(ZombieNames.SSpots, string.Join(";", found));
    }

    private async Task OnTick()
    {
        await Delay(_on ? 900 : 1500);
        if (_on) On.Try("zombie", Herd);
    }

    private void Herd()
    {
        if (!HasAnimSetLoaded(Walk)) RequestAnimSet(Walk);
        if (_group == 0)
        {
            AddRelationshipGroup("NEXO_ZOMBIE", ref _group);
            uint player = (uint)GetHashKey("PLAYER");
            SetRelationshipBetweenGroups(5, _group, player);
            SetRelationshipBetweenGroups(5, player, _group);
        }
        string pack = GetStateBagValue("global", ZombieNames.Rules) as object as string ?? "";
        if (pack != _pack) { _pack = pack; _book = ZombieBook.Parse(pack); }
        int now = GetGameTimer();
        var near = new List<Undead>();
        foreach (int ped in Peds())
        {
            string entity = "entity:" + NetworkGetNetworkIdFromEntity(ped);
            object? wave = GetStateBagValue(entity, ZombieNames.Bag);
            if (wave == null) continue;
            string kind = KindOf.TryGetValue(GetEntityModel(ped), out string? k) ? k : ZombieBook.Common;
            bool boss = kind == ZombieBook.Boss, beast = boss || kind == ZombieBook.Beast, dead = IsEntityDead(ped), mine = NetworkHasControlOfEntity(ped);
            if (!dead) near.Add(new Undead { Ped = ped, Kind = kind, Beast = beast, Mine = mine, Prey = Nearest(ped) });
            if (!mine) { _going.Remove(ped); continue; }
            // Il server lo conta morto sotto 100 di vita: un animale puo' morire con un valore piu' alto.
            if (dead) { if (beast && GetEntityHealth(ped) >= 100) SetEntityHealth(ped, 0); continue; }
            if (_ready.Add(ped))
            {
                object? life = GetStateBagValue(entity, ZombieNames.Life);
                Prepare(ped, life == null ? _book.Health(kind, (int)Conv.Long(wave)) : (int)Conv.Long(life), beast);
            }
            int prey = near[near.Count - 1].Prey;
            if (prey == 0) continue;
            if (beast) Chase(ped, prey, boss, now);
            else if (!IsPedInCombat(ped, prey)) TaskCombatPed(ped, prey, 0, 16);
        }
        _near = near;
        Radar(_book["radar"] == 1 ? string.Join(",", near.Select(u => u.Ped)) : "");
    }

    /// <summary>
    /// Corsa degli animali. L'ordine si da' una volta e si rinnova solo se cambia la preda o si ferma lontano: ridarlo a ogni giro
    /// li faceva ripartire da fermi, e la Tarantula non arrivava mai.
    /// </summary>
    private void Chase(int ped, int prey, bool boss, int now)
    {
        if (_bites.Leaping(ped, now)) return;
        float stop = boss ? 1.5f : 1.0f, far = Vector3.Distance(GetEntityCoords(ped, false), GetEntityCoords(prey, false));
        bool same = _going.TryGetValue(ped, out var last) && last.Prey == prey;
        if (same && (now < last.Until || far <= stop + 1f)) return;
        if (same && GetEntitySpeed(ped) > 1.5f) { _going[ped] = (prey, now + 850); return; }
        TaskGoToEntity(ped, prey, -1, stop, 3f, 1073741824f, 0);
        _going[ped] = (prey, now + 850);
    }

    private static List<int> Peds()
    {
        var list = new List<int>();
        int ped = 0;
        int handle = FindFirstPed(ref ped);
        bool more = handle != -1;
        while (more)
        {
            if (ped != 0 && !IsPedAPlayer(ped) && NetworkGetEntityIsNetworked(ped)) list.Add(ped);
            more = FindNextPed(handle, ref ped);
        }
        if (handle != -1) EndFindPed(handle);
        return list;
    }

    private void Prepare(int ped, int health, bool beast)
    {
        // Solo la prima volta: quando lo zombie passa a un altro giocatore i danni restano.
        if (GetEntityMaxHealth(ped) != health) { SetPedMaxHealth(ped, health); SetEntityHealth(ped, health); }
        SetPedRelationshipGroupHash(ped, _group);
        SetBlockingOfNonTemporaryEvents(ped, true);
        SetPedFleeAttributes(ped, 0, false);
        SetPedCombatAttributes(ped, 46, true); // combatte anche contro chi e' armato
        SetPedCombatAttributes(ped, 5, true);
        SetPedCombatRange(ped, 0);
        SetPedCombatMovement(ped, 2);
        SetPedSeeingRange(ped, 150f);
        SetPedHearingRange(ped, 150f);
        SetPedConfigFlag(ped, 281, true); // non si contorce a terra
        SetPedCanRagdollFromPlayerImpact(ped, false);
        if (beast) return; // voce, armi, sangue e andatura sotto sono da persona
        DisablePedPainAudio(ped, true);
        StopPedSpeaking(ped, true);
        RemoveAllPedWeapons(ped, true);
        ApplyPedDamagePack(ped, "BigHitByVehicle", 0f, 9f);
        ApplyPedDamagePack(ped, "SCR_Torture", 0f, 9f);
        if (HasAnimSetLoaded(Walk)) SetPedMovementClipset(ped, Walk, 1f);
    }

    private static int Nearest(int ped)
    {
        Vector3 at = GetEntityCoords(ped, false);
        int best = 0;
        float bestD = float.MaxValue;
        for (int i = 0; i < 256; i++)
        {
            if (!NetworkIsPlayerActive(i)) continue;
            int p = GetPlayerPed(i);
            if (p == 0 || IsEntityDead(p)) continue;
            float d = Vector3.Distance(at, GetEntityCoords(p, false));
            if (d < bestD) { bestD = d; best = p; }
        }
        return best;
    }
}
