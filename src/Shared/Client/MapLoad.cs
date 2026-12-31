using System;
using System.Threading.Tasks;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>
    /// Attese prima di mostrare una scena: zona della mappa e vestiti del personaggio.
    /// Hanno sempre un limite di tempo: meglio una scena imperfetta che uno schermo nero.
    /// Si chiamano a schermo nero, con il giocatore gia' sul posto e fermo.
    /// </summary>
    internal static class MapLoad
    {
        /// <summary>Oltre questi metri la zona nuova non e' tra quelle gia' caricate.</summary>
        public const float Far = 250f;
        public const int AreaMs = 8000, PedMs = 4000;
        private const float Radius = 90f;
        private static int _turn;

        public static bool IsFar(float x, float y, float z) => Vector3.Distance(GetEntityCoords(PlayerPedId(), true), new Vector3(x, y, z)) > Far;

        /// <summary>Aspetta terreno, interno e modelli attorno al punto.</summary>
        /// <param name="still">false = nel frattempo il giocatore e' stato portato altrove: si smette</param>
        public static async Task Area(float x, float y, float z, Func<bool> still, int limitMs = AreaMs)
        {
            int turn = ++_turn, limit = GetGameTimer() + limitMs;
            bool scene = false;
            try
            {
                Spinner(true);
                if (IsNewLoadSceneActive()) NewLoadSceneStop();
                int interior = GetInteriorAtCoords(x, y, z);
                if (interior != 0) PinInteriorInMemory(interior);
                int good = 0;
                while (GetGameTimer() < limit && still() && turn == _turn)
                {
                    RequestCollisionAtCoord(x, y, z);
                    if (!scene) scene = NewLoadSceneStartSphere(x, y, z, Radius, 0);
                    bool ready = scene && IsNewLoadSceneLoaded() && HasCollisionLoadedAroundEntity(PlayerPedId()) && (interior == 0 || IsInteriorReady(interior));
                    // Pronta per piu' controlli di fila: appena partita la richiesta il gioco puo' rispondere subito di si'.
                    good = ready ? good + 1 : 0;
                    if (good >= 5) break;
                    await BaseScript.Delay(50);
                }
            }
            finally
            {
                // Una richiesta piu' recente usa gia' la scena e la scritta: non si toccano.
                if (turn == _turn)
                {
                    if (scene) NewLoadSceneStop();
                    Spinner(false);
                }
            }
        }

        /// <summary>Aspetta che vestiti, capelli e viso del personaggio siano davvero caricati.</summary>
        public static async Task Dressed(Func<bool> still, int limitMs = PedMs)
        {
            int limit = GetGameTimer() + limitMs, good = 0;
            while (GetGameTimer() < limit && still())
            {
                await BaseScript.Delay(50);
                int ped = PlayerPedId();
                good = HaveAllStreamingRequestsCompleted(ped) && HasPedHeadBlendFinished(ped) ? good + 1 : 0;
                if (good >= 3) return;
            }
        }

        private static void Spinner(bool on)
        {
            if (!on) { BusyspinnerOff(); return; }
            BeginTextCommandBusyspinnerOn("STRING");
            AddTextComponentSubstringPlayerName(L.T("Carico la zona"));
            EndTextCommandBusyspinnerOn(4);
        }
    }
}
