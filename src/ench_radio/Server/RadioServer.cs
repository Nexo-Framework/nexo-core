using System.Globalization;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo;

/// <summary>
/// ench_radio (server): decide la stazione di ogni veicolo. Il client chiede, qui si controlla che sia davvero a bordo
/// e che la stazione esista; il risultato va nello State Bag del veicolo, uguale per tutti quelli a bordo e vicini.
/// </summary>
public sealed class RadioServer : BaseScript
{
    private readonly HashSet<string> _stations = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _lastTune = new(StringComparer.Ordinal);

    public RadioServer()
    {
        foreach (Station s in StationFile.Parse(LoadResourceFile(RadioNames.Resource, RadioNames.StationsFile))) _stations.Add(s.Id);
        Log(_stations.Count == 0
            ? L.T("nessuna stazione valida in {0}", RadioNames.StationsFile)
            : L.T("{0} stazioni caricate", _stations.Count));
        NetHook.Event(EventHandlers, RadioNames.ServerTune, new Action<Player, string, string>(OnTune));
        OnServer.Net(EventHandlers, "playerDropped", (p, id, a) => _lastTune.Remove(p.Handle));
    }

    private static void Log(string message) => Debug.WriteLine("[" + RadioNames.Resource + "] " + message);

    private void OnTune([FromSource] Player player, string netIdText, string station)
    {
        if (player == null || station == null) return;
        if (!int.TryParse(player.Handle, NumberStyles.None, CultureInfo.InvariantCulture, out int src) || src <= 0) return;
        if (!int.TryParse(netIdText, NumberStyles.None, CultureInfo.InvariantCulture, out int netId) || netId <= 0) return;
        if (station.Length > 0 && !_stations.Contains(station)) return;

        int now = (int)GetGameTimer();
        if (_lastTune.TryGetValue(player.Handle, out int last) && now - last >= 0 && now - last < RadioNames.ServerTuneMs) return;
        _lastTune[player.Handle] = now;

        try
        {
            int vehicle = NetworkGetEntityFromNetworkId(netId);
            if (vehicle == 0 || !DoesEntityExist(vehicle)) return;
            int ped = GetPlayerPed(player.Handle);
            if (ped == 0 || GetVehiclePedIsIn(ped, false) != vehicle) return;
            Entity.FromHandle(vehicle)?.State.Set(RadioNames.StateStation, station, true);
        }
        catch (Exception ex) { Log("cambio stazione: " + ex.Message); }
    }
}
