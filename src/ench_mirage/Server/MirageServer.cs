using System;
using System.Collections.Generic;
using System.Linq;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>
    /// Fa sapere agli altri la marcia di chi guida col cambio manuale, cosi' sentono il motore ai giri giusti.
    /// Lo stato delle entita' lo scrive solo il server (sv_stateBagStrictMode): qui si controlla che a chiederlo sia chi guida.
    /// </summary>
    public sealed class MirageServer : BaseScript
    {
        private readonly Dictionary<int, GearSetup> _sets = GearSetup.All(LoadResourceFile(GetCurrentResourceName(), "data/mirage.txt"))
            .GroupBy(s => GetHashKey(s.Model)).ToDictionary(g => g.Key, g => g.First());

        public MirageServer()
        {
            OnServer.Net(EventHandlers, GearSetup.SGear, (p, id, a) =>
            {
                int net = a.Int(0), gear = a.Int(1);
                if ((GetStateBagValue("player:" + p.Handle, Ev.BagMode) as object as string) != "moto") return; // solo Moto Sprint
                if (net <= 0 || gear < 0) return;
                int car = NetworkGetEntityFromNetworkId(net);
                if (car == 0 || !DoesEntityExist(car) || !_sets.TryGetValue(GetEntityModel(car), out var set) || gear > set.Gears) return;
                if (GetPedInVehicleSeat(car, -1) != GetPlayerPed(p.Handle)) return;
                Entity.FromHandle(car)?.State.Set(GearSetup.Bag, gear, true);
            });
        }
    }
}
