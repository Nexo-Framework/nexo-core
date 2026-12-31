using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>
    /// Divisa Nexo 6 della squadra: si mette quando il server dice che sei in partita e all'uscita tornano i vestiti di prima.
    /// La scelta dei pezzi resta sul computer del giocatore. Gli altri la vedono da soli, perche' il gioco sincronizza i vestiti.
    /// </summary>
    internal sealed class PvpKit
    {
        private const string Pack = "nexo_pvp", Key = "divisa_pvp", Prefix = "kit|";
        // Busto, gambe, scarpe, collo, sotto maglia, decalcomanie, maglia.
        private static readonly int[] Comps = { 3, 4, 6, 7, 8, 10, 11 };
        private readonly int[] _old = new int[Comps.Length * 2 + 2];
        private int[] _kit = KitRules.Parse(GetResourceKvpString(Key) as object as string) ?? KitRules.Parse(KitRules.Default);
        private int _team = -1;
        private bool _saved;

        /// <summary>Messaggi del menu che riguardano la divisa: "kit|sync" o "kit|0,1,2,-1". Vero se era uno di questi.</summary>
        public bool Handle(string action)
        {
            if (!action.StartsWith(Prefix, System.StringComparison.Ordinal)) return false;
            int[] next = KitRules.Parse(action.Substring(Prefix.Length));
            if (next != null)
            {
                _kit = next;
                SetResourceKvp(Key, KitRules.Pack(next));
                if (_team >= 0) Wear();
            }
            else Push();
            return true;
        }

        public void Push()
        {
            int ped = PlayerPedId();
            bool female = (uint)GetEntityModel(ped) == (uint)GetHashKey("mp_f_freemode_01");
            BaseScript.TriggerEvent(Ev.CPush, Json.Obj("action", "pvpKit", "data", new Json.Raw(Json.Obj(
                "kit", new Json.Raw("[" + KitRules.Pack(_kit) + "]"), "female", female, "ready", IsFreemode(ped) && Shirt(ped) >= 0))));
        }

        /// <summary>0 o 1 = in partita con quella squadra, -1 = fuori dalla partita.</summary>
        public void Set(int team)
        {
            _team = team;
            if (team >= 0) Wear();
            else TakeOff();
        }

        /// <summary>Circa una volta al secondo: se qualcosa ha rivestito il personaggio, la divisa torna su.</summary>
        public void Keep()
        {
            if (_team < 0) return;
            int ped = PlayerPedId();
            if (IsFreemode(ped) && !On(ped)) Wear();
        }

        private static bool IsFreemode(int ped)
        {
            uint m = (uint)GetEntityModel(ped);
            return m == (uint)GetHashKey("mp_m_freemode_01") || m == (uint)GetHashKey("mp_f_freemode_01");
        }

        private static int Shirt(int ped) => GetPedDrawableGlobalIndexFromCollection(ped, 11, Pack, 0);
        private static bool On(int ped) { int s = Shirt(ped); return s < 0 || GetPedDrawableVariation(ped, 11) == s; }

        private void Wear()
        {
            int ped = PlayerPedId();
            if (!IsFreemode(ped) || Shirt(ped) < 0) return; // personaggio speciale o cartella spenta: restano i suoi vestiti
            if (!On(ped)) Save(ped); // con la divisa gia' addosso i vestiti salvati sono quelli giusti
            bool female = (uint)GetEntityModel(ped) == (uint)GetHashKey("mp_f_freemode_01");
            SetPedComponentVariation(ped, 3, 0, 0, 0);
            SetPedComponentVariation(ped, 7, 0, 0, 0);
            SetPedComponentVariation(ped, 8, female ? 14 : 15, 0, 0);
            SetPedComponentVariation(ped, 10, 0, 0, 0);
            Put(ped, 11, _kit[0]);
            Put(ped, 4, _kit[1]);
            if (_kit[KitRules.Shoes] >= 0) Put(ped, 6, _kit[KitRules.Shoes]);
            else if (_saved) Back(ped, 2);
            int cap = GetPedPropGlobalIndexFromCollection(ped, 0, Pack, 0);
            if (_kit[KitRules.Cap] >= 0 && cap >= 0) SetPedPropIndex(ped, 0, cap, KitRules.Texture(_team, _kit[KitRules.Cap]), true);
            else if (_saved) BackProp(ped);
        }

        private void Put(int ped, int comp, int style)
        {
            int d = GetPedDrawableGlobalIndexFromCollection(ped, comp, Pack, 0);
            if (d >= 0) SetPedComponentVariation(ped, comp, d, KitRules.Texture(_team, style), 0);
        }

        private void Save(int ped)
        {
            for (int i = 0; i < Comps.Length; i++)
            {
                _old[i * 2] = GetPedDrawableVariation(ped, Comps[i]);
                _old[i * 2 + 1] = GetPedTextureVariation(ped, Comps[i]);
            }
            _old[Comps.Length * 2] = GetPedPropIndex(ped, 0);
            _old[Comps.Length * 2 + 1] = GetPedPropTextureIndex(ped, 0);
            _saved = true;
        }

        private void Back(int ped, int i) => SetPedComponentVariation(ped, Comps[i], _old[i * 2], _old[i * 2 + 1], 0);

        private void BackProp(int ped)
        {
            int hat = _old[Comps.Length * 2];
            if (hat < 0) ClearPedProp(ped, 0);
            else SetPedPropIndex(ped, 0, hat, _old[Comps.Length * 2 + 1], true);
        }

        private void TakeOff()
        {
            if (!_saved) return;
            _saved = false;
            int ped = PlayerPedId();
            // Con un altro personaggio, o se qualcuno l'ha gia' rivestito, non si tocca niente.
            if (!IsFreemode(ped) || !On(ped)) return;
            for (int i = 0; i < Comps.Length; i++) Back(ped, i);
            BackProp(ped);
        }
    }
}
