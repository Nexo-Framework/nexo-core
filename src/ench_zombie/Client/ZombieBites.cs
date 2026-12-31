using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo;

/// <summary>Uno zombie vivo visto da questo gioco.</summary>
internal sealed class Undead { public int Ped, Prey; public string Kind = ""; public bool Beast, Mine; }

/// <summary>
/// Attacchi: il balzo dell'Armadillo e della Tarantula lo comanda chi muove l'animale; danno, contraccolpo e caduta li applica
/// il gioco di chi viene colpito. Gli animali di GTA non hanno un attacco da ordinare, quindi il balzo e' una spinta vera
/// e la clip d'attacco si usa solo se in questa versione del gioco esiste.
/// </summary>
internal sealed class ZombieBites
{
    private const int BiteEveryMs = 900, LeapEveryMs = 2600, LeapMs = 900, FallEveryMs = 9000, ShoveEveryMs = 2500, PunchGapMs = 350;
    private const float BeastReach = 1.9f, BossReach = 3.2f, LeapFrom = 2.6f, LeapTo = 7f, BossLeapTo = 11f;
    private static readonly string[][] BeastClips = { new[] { "creatures@cat@melee@streamed_core@", "attack" }, new[] { "creatures@cougar@melee@streamed_core@", "attack" } };
    private static readonly string[][] BossClips = { new[] { "creatures@boar@melee@streamed_core@", "attack" } };
    private static readonly string[][] HurtClips = { new[] { "reaction@shove", "shoved_back" } };

    private readonly Dictionary<int, int> _bite = new(), _leap = new(), _flying = new(), _punch = new();
    private readonly Dictionary<string, bool> _clips = new();
    private int _nextAt, _fallAt, _shoveAt;

    public bool Leaping(int ped, int now) => _flying.TryGetValue(ped, out int until) && now < until;

    /// <param name="moved">dopo un balzo l'animale ha perso l'ordine di correre</param>
    public void Frame(List<Undead> all, ZombieBook book, Action<int> moved)
    {
        int now = GetGameTimer(), me = PlayerPedId();
        foreach (Undead u in all)
        {
            if (!u.Mine) continue;
            float rate = book[u.Kind + ".vel"] / 100f;
            bool run = u.Beast && !Leaping(u.Ped, now);
            if (run && u.Kind == ZombieBook.Boss && Gap(u.Ped, u.Prey) > 30f) rate *= 1.4f; // da lontano recupera
            if (Math.Abs(rate - 1f) > 0.01f) SetPedMoveRateOverride(u.Ped, rate);
            if (run && Gap(u.Ped, u.Prey) > 4f) SetPedMinMoveBlendRatio(u.Ped, 3f); // corre, non trotta
        }
        if (now < _nextAt) return;
        _nextAt = now + 80;
        if (_bite.Count + _leap.Count + _flying.Count + _punch.Count > 400) { _bite.Clear(); _leap.Clear(); _flying.Clear(); _punch.Clear(); }

        Load(BeastClips); Load(BossClips); Load(HurtClips);
        foreach (Undead u in all)
        {
            if (!u.Beast || !DoesEntityExist(u.Ped) || IsEntityDead(u.Ped)) continue;
            bool boss = u.Kind == ZombieBook.Boss;
            if (u.Mine) Leap(u, boss, now, moved);
            if (IsEntityDead(me) || Gap(u.Ped, me) > (boss ? BossReach : BeastReach) || _bite.TryGetValue(u.Ped, out int next) && now < next) continue;
            _bite[u.Ped] = now + BiteEveryMs;
            int damage = book[u.Kind + ".danno"];
            if (damage > 0) ApplyDamageToPed(me, damage, true);
            Hurt(me, u.Ped, boss, book["atterra"] == 1, now);
        }
    }

    private static float Gap(int a, int b) => b == 0 || !DoesEntityExist(b) || !DoesEntityExist(a) ? 0f : Vector3.Distance(GetEntityCoords(a, false), GetEntityCoords(b, false));

    private void Leap(Undead u, bool boss, int now, Action<int> moved)
    {
        if (u.Prey == 0 || !DoesEntityExist(u.Prey) || _leap.TryGetValue(u.Ped, out int next) && now < next) return;
        Vector3 from = GetEntityCoords(u.Ped, false), to = GetEntityCoords(u.Prey, false);
        float dx = to.X - from.X, dy = to.Y - from.Y, flat = (float)Math.Sqrt(dx * dx + dy * dy);
        if (flat > (boss ? BossLeapTo : LeapTo) || flat < 0.3f || Math.Abs(to.Z - from.Z) > 2.5f) return;
        _leap[u.Ped] = now + LeapEveryMs + u.Ped % 700; // non saltano tutti insieme
        SetEntityHeading(u.Ped, GetHeadingFromVector_2d(dx, dy));
        Play(u.Ped, boss ? BossClips : BeastClips, 700, 0);
        moved(u.Ped);
        _flying[u.Ped] = now + LeapMs;
        // Da vicino colpisce sul posto; da lontano si lancia.
        if (flat < LeapFrom || !HasEntityClearLosToEntity(u.Ped, u.Prey, 17)) return;
        float push = Math.Min(boss ? 14f : 10f, flat * 1.7f);
        SetEntityVelocity(u.Ped, dx / flat * push, dy / flat * push, boss ? 4f : 3.2f);
    }

    /// <summary>Chi e' colpito: la visuale trema, barcolla all'indietro e ogni tanto un balzo lo butta a terra.</summary>
    private void Hurt(int me, int by, bool boss, bool fall, int now)
    {
        ShakeGameplayCam("SMALL_EXPLOSION_SHAKE", boss ? 0.16f : 0.07f);
        SetPadShake(0, 180, boss ? 220 : 130);
        if (IsPedInAnyVehicle(me, false) || IsPedRagdoll(me) || IsPedClimbing(me)) return;
        if (fall && now >= _fallAt && GetEntitySpeed(by) > 4f)
        {
            _fallAt = now + FallEveryMs;
            _shoveAt = now + ShoveEveryMs + 1500;
            Vector3 way = GetEntityForwardVector(by);
            SetPedToRagdoll(me, 900, 1300, 0, false, false, false);
            SetEntityVelocity(me, way.X * (boss ? 6f : 3.5f), way.Y * (boss ? 6f : 3.5f), boss ? 2.5f : 1.5f);
            return;
        }
        if (now < _shoveAt || IsPedReloading(me)) return;
        _shoveAt = now + ShoveEveryMs;
        Play(me, HurtClips, 650, 48); // solo busto, si puo' continuare a camminare
    }

    /// <summary>Pugno di chi ha braccia: il gioco toglie il suo danno, qui si aggiunge quello della categoria.</summary>
    /// <param name="args">CEventNetworkEntityDamage: colpito, chi ha colpito, ...</param>
    public void Punch(IList<object> args, List<Undead> all, ZombieBook book)
    {
        int me = PlayerPedId(), now = GetGameTimer();
        if (args.Count < 2 || (int)Conv.Long(args[0]) != me || IsEntityDead(me)) return;
        int by = (int)Conv.Long(args[1]);
        Undead? u = all.FirstOrDefault(x => x.Ped == by);
        if (u == null || u.Beast || _punch.TryGetValue(by, out int next) && now < next) return;
        _punch[by] = now + PunchGapMs;
        int extra = book[u.Kind + ".danno"];
        if (extra <= 0) return;
        ApplyDamageToPed(me, extra, true);
        if (u.Kind == ZombieBook.Giant) ShakeGameplayCam("SMALL_EXPLOSION_SHAKE", 0.12f);
    }

    // ------------------------------------------------------------------ clip
    private void Load(string[][] clips)
    {
        foreach (string[] c in clips)
            if (!_clips.TryGetValue(c[0], out bool there)) _clips[c[0]] = DoesAnimDictExist(c[0]);
            else if (there && !HasAnimDictLoaded(c[0])) RequestAnimDict(c[0]);
    }

    private void Play(int ped, string[][] clips, int ms, int flag)
    {
        foreach (string[] c in clips)
        {
            if (!_clips.TryGetValue(c[0], out bool there) || !there || !HasAnimDictLoaded(c[0]) || GetAnimDuration(c[0], c[1]) <= 0f) continue;
            TaskPlayAnim(ped, c[0], c[1], 8f, -4f, ms, flag, 0f, false, false, false);
            return;
        }
    }
}
