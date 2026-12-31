using System.Threading.Tasks;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>Interni che GTA Online non carica da solo (data/interni.txt): senza, l'edificio e' un guscio vuoto.</summary>
    public sealed partial class ClientMain
    {
        private async Task LoadInteriors()
        {
            var list = InteriorList.Parse(LoadResourceFile(GetCurrentResourceName(), "data/interni.txt"));
            foreach (string ipl in list.Ipls) if (!IsIplActive(ipl)) RequestIpl(ipl);
            foreach (var room in list.Rooms)
            {
                int id = 0;
                for (int i = 0; i < 100 && (id = GetInteriorAtCoords(room.At.X, room.At.Y, room.At.Z)) == 0; i++) await Delay(100);
                if (id == 0) { CitizenFX.Core.Debug.WriteLine(L.T("[ench_core] interno non trovato: {0}", room.At)); continue; }
                foreach (string name in room.Off) DisableInteriorProp(id, name);
                foreach (string name in room.On) EnableInteriorProp(id, name);
                RefreshInterior(id);
            }
        }
    }
}
