using System;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>Le auto le crea solo il server: i client non possono creare entita' di rete.</summary>
    internal static class Garage
    {
        /// <summary>Auto temporanea (modalità, lavoro, noleggio): il baule non si salva. 0 = non riuscito.</summary>
        /// <param name="still">true finche' quell'auto e' ancora la sua</param>
        public static int Give(Player p, string model, Spot s, Func<int, bool> still)
        {
            int veh = Spawn(model, "automobile", s);
            if (veh == 0) { Debug.WriteLine(L.T("[{0}] auto non creata: {1}", GetCurrentResourceName(), model)); return 0; }
            BaseScript.TriggerEvent(Ev.LTempCar, Token.Get(), veh);
            SetEntityRoutingBucket(veh, GetPlayerRoutingBucket(p.Handle));
            EnterLater(p, veh, still, false);
            return veh;
        }

        /// <summary>Veicolo di proprietà: targa e colori suoi, nessun potenziamento forzato, il baule si salva con la targa. 0 = non riuscito.</summary>
        public static int GiveOwned(Player p, string model, string type, Spot s, string plate, int color1, int color2, Func<int, bool> still)
        {
            int veh = Spawn(model, string.IsNullOrEmpty(type) ? "automobile" : type, s);
            if (veh == 0) { Debug.WriteLine(L.T("[{0}] veicolo non creato: {1}", GetCurrentResourceName(), model)); return 0; }
            if (!string.IsNullOrEmpty(plate)) SetVehicleNumberPlateText(veh, plate);
            SetVehicleColours(veh, Math.Max(0, Math.Min(159, color1)), Math.Max(0, Math.Min(159, color2)));
            SetEntityRoutingBucket(veh, GetPlayerRoutingBucket(p.Handle));
            EnterLater(p, veh, still, true);
            return veh;
        }

        /// <summary>Auto temporanea lasciata sul posto, per chi la vuole prendere. 0 = non riuscito.</summary>
        public static int Leave(string model, Spot s, int bucket, int color)
        {
            int veh = Spawn(model, "automobile", s);
            if (veh == 0) { Debug.WriteLine(L.T("[{0}] auto non creata: {1}", GetCurrentResourceName(), model)); return 0; }
            BaseScript.TriggerEvent(Ev.LTempCar, Token.Get(), veh);
            SetEntityRoutingBucket(veh, bucket);
            SetVehicleColours(veh, color, color);
            return veh;
        }

        private static int Spawn(string model, string type, Spot s)
            => CreateVehicleServerSetter((uint)GetHashKey(model), type, s.X, s.Y, s.Z + 0.5f, s.H);

        private static async void EnterLater(Player p, int veh, Func<int, bool> still, bool stock)
        {
            await BaseScript.Delay(50);
            for (int i = 0; i < 40 && !DoesEntityExist(veh); i++) await BaseScript.Delay(50);
            if (!still(veh) || !DoesEntityExist(veh)) return;
            p.TriggerEvent(Ev.CVehicle, NetworkGetNetworkIdFromEntity(veh), stock);
        }

        public static void Delete(int veh) { if (veh != 0 && DoesEntityExist(veh)) DeleteEntity(veh); }
    }
}
