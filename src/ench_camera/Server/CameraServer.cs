using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo;

/// <summary>Tiene i valori dell'editor Visuali (KVP) e li manda a tutti. Li cambia solo chi ha il permesso "server".</summary>
public sealed class CameraServer : BaseScript
{
    private const string Key = "visuals";
    private const int SaveEveryMs = 500;
    private readonly Dictionary<int, long> _next = new();
    private Visuals _visuals;

    public CameraServer()
    {
        _visuals = Visuals.Read(GetResourceKvpString(Key));
        NetHook.Event(EventHandlers, CameraNames.SHello, new Action<Player>(p => p.TriggerEvent(CameraNames.CVisuals, _visuals.Write())));
        NetHook.Event(EventHandlers, CameraNames.SSave, new Action<Player, string>(OnSave));
        On.Event(EventHandlers, "playerDropped", a => { foreach (int id in _next.Keys.Where(id => !Srv.Online(id)).ToArray()) _next.Remove(id); });
    }

    private void OnSave(Player player, string change)
    {
        int id = int.Parse(player.Handle);
        if (!Perms.Has(id, AdminPerms.Server)) { player.TriggerEvent(CameraNames.CSaved, false, L.T("Permesso negato")); return; }
        long now = GetGameTimer();
        if (_next.TryGetValue(id, out long next) && now < next) { player.TriggerEvent(CameraNames.CSaved, false, L.T("Aspetta un istante e riprova")); return; }
        _next[id] = now + SaveEveryMs;
        Visuals? changed = change is { Length: > 0 and <= 4096 } ? _visuals.With(change) : null;
        if (changed == null) { player.TriggerEvent(CameraNames.CSaved, false, L.T("Valori non validi")); return; }
        _visuals = changed;
        string clean = _visuals.Write();
        SetResourceKvp(Key, clean);
        foreach (Player p in Players) p.TriggerEvent(CameraNames.CVisuals, clean);
        player.TriggerEvent(CameraNames.CSaved, true, L.T("Visuali salvate per tutti"));
        Debug.WriteLine("[ench_camera] " + L.T("visuali cambiate da {0}", player.Name));
    }
}
