using System.Globalization;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo;

/// <summary>
/// iPower, lato server. Valida e distribuisce l'Impulso EMP:
/// - il client invia "ench_ipower:server:emp" (l'energia e' calcolata lato client);
/// - il server controlla: modalita' iPower del mittente, cooldown per giocatore, distanza <= 25 m;
/// - invia "ench_ipower:client:hitByEmp" (3000 ms) a tutti i giocatori in modalita' iPower entro il raggio.
/// Nessuno stato persistente. I duelli stanno in IpowerMode.Duels.cs.
/// </summary>
public sealed partial class IpowerMode : ModeBase
{
    private readonly Dictionary<int, long> _nextEmpAt = new();

    /// <summary>Chi ha gia' ricevuto auto e menu in questa visita: alle ricomparse non si riaprono.</summary>
    private readonly HashSet<int> _welcomed = new();

    private readonly Spot _start = new(-1037.5f, -2737.6f, 20.17f, 327f);

    public IpowerMode() : base(IpowerNames.Mode, "iPower", L.T("Duelli in auto: energia, Overcharge ed EMP. Quattro sfide, anche contro i bot e a RB Ring."), IpowerNames.Bucket, 24, false)
    {
        _course = DuelCourse.FromLines(ReadData("data/percorsi.txt"));
        _ring = DuelRing.FromLines(ReadData("data/rbring.txt"));
        if (_ring == null) Log("RB Ring: data/rbring.txt manca o non e' valido, la gara non parte.");
        NetHook.Event(EventHandlers, IpowerNames.ServerEmp, new Action<Player>(OnEmpRequest));
        RegisterDuels();
    }

    internal override void OnEnter(Member m)
    {
        Spawn(m, _start, 3000);
        Ui.Announce(P(m), "iPower", L.T("Scegli una sfida dal menu, F6 lo riapre"), 3500, "enter");
    }

    internal override void OnSpawned(Member m)
    {
        SendView(m.Id, GetGameTimer());
        if (_welcomed.Add(m.Id)) Welcome(m);
    }

    /// <summary>All'ingresso: subito un'auto e il menu delle sfide. Il menu aspetta un attimo, perche' quello delle modalita' si chiude in questo momento.</summary>
    private async void Welcome(Member m)
    {
        await Delay(900);
        On.Try("ingresso", () =>
        {
            if (!Members.TryGetValue(m.Id, out var now) || now != m || _playing.ContainsKey(m.Id)) return;
            GiveFreeCar(m.Id, GetGameTimer());
            P(m).TriggerEvent("ench_nui:client:open", IpowerNames.Mode);
        });
    }

    internal override void OnKilled(Member victim, Member killer, int weapon) => SpawnLater(victim, () => _start, 3000, 3000);

    internal override void OnLeave(Member m)
    {
        _nextEmpAt.Remove(m.Id);
        _welcomed.Remove(m.Id);
        DropDuelPlayer(m.Id);
    }

    private void OnEmpRequest(Player sender)
    {
        try
        {
            if (sender == null) return;
            if (!int.TryParse(sender.Handle, NumberStyles.Integer, CultureInfo.InvariantCulture, out int src) || src <= 0) return;
            if (!InMode(src)) return;

            long now = GetGameTimer();
            if (_nextEmpAt.TryGetValue(src, out long next) && now < next) return;
            if (!EmpAllowed(src, out int cooldownMs)) return;

            int ped = GetPlayerPed(sender.Handle);
            if (ped == 0) return;
            _nextEmpAt[src] = now + cooldownMs;

            Vector3 origin = GetEntityCoords(ped);
            double radius2 = IpowerTuning.EmpRadius * IpowerTuning.EmpRadius;
            int hit = StunBots(src, origin, now);
            foreach (Player p in Players)
            {
                if (p == null) continue;
                if (!int.TryParse(p.Handle, NumberStyles.Integer, CultureInfo.InvariantCulture, out int other) || other <= 0 || other == src) continue;
                if (!SameRoom(src, other)) continue;
                if (!InMode(other)) continue;
                int otherPed = GetPlayerPed(p.Handle);
                if (otherPed == 0) continue;
                Vector3 pos = GetEntityCoords(otherPed);
                double dx = pos.X - (double)origin.X, dy = pos.Y - (double)origin.Y, dz = pos.Z - (double)origin.Z;
                if (dx * dx + dy * dy + dz * dz > radius2) continue;
                try
                {
                    p.TriggerEvent(IpowerNames.ClientHitByEmp, IpowerTuning.EmpDurationMs);
                    hit++;
                }
                catch { /* ignora */ }
            }
            if (hit > 0) Log($"EMP di #{src}: {hit} bersagli entro {IpowerTuning.EmpRadius:0} m.");
        }
        catch (Exception ex) { Log("emp: " + ex.Message); }
    }

    private bool InMode(int src) => Members.ContainsKey(src);
}
