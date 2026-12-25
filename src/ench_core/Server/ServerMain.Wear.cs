using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>Usura delle armi di casa. Quelle di altri script si consumano con le regole del loro script: qui si mostra solo la loro percentuale.</summary>
    public sealed partial class ServerMain
    {
        private Dictionary<int, string> _melee;

        private void AddWear()
        {
            _melee = Items.All.Where(d => d.WearHit > 0).ToDictionary(d => GetHashKey(d.Weapon), d => d.Weapon);
            // I colpi li conta il server dal danno che passa in rete, non li dichiara il client.
            OnServer.Game(EventHandlers, "weaponDamageEvent", a =>
            {
                if (ForeignBag || !(a.Raw(1) is IDictionary<string, object> hit) || !hit.TryGetValue("weaponType", out var type)) return;
                if (!_melee.TryGetValue(unchecked((int)Conv.Long(type)), out string weapon) || !_sessions.TryGetValue((int)Conv.Long(a.Raw(0)), out var s)) return;
                if (s.InCity && s.Alive && s.Held.Contains(weapon) && Worn(s, weapon, d => d.WearHit)) BagChanged(s);
            });
        }

        /// <summary>Consuma il pezzo in uso (il piu' vecchio ancora buono). true se si e' rotto adesso.</summary>
        private bool Worn(Session s, string weapon, Func<ItemDef, double> cost)
        {
            var it = s.Bag.Where(b => b != null && b.Def.Weapon == weapon && b.Def.Ammo == 0 && !Wear.Broken(b)).OrderBy(b => Wear.Read(b.Meta) ?? 100).FirstOrDefault();
            // "set ench_wear 0" la spegne, 2 = il doppio.
            double k = double.TryParse(GetConvar("ench_wear", "1"), NumberStyles.Float, CultureInfo.InvariantCulture, out double v) && v >= 0 ? v : 1;
            if (it == null || cost(it.Def) * k <= 0) return false;
            it.Meta = Wear.Write(it.Meta, (Wear.Read(it.Meta) ?? 100) - cost(it.Def) * k);
            s.Dirty = true;
            if (!Wear.Broken(it)) return false;
            Ui.Notify(Players[s.Id], "warn", L.T("{0}: si è rotta. Ti serve un kit di riparazione", it.Def.Label));
            return true;
        }

        private static string Repair(Session s)
        {
            var it = s.Bag.Where(b => b != null && (b.Def.WearHit > 0 || b.Def.WearLoad > 0) && Wear.Read(b.Meta) < 100).OrderBy(b => Wear.Read(b.Meta)).FirstOrDefault();
            if (it == null) throw new UserError(L.T("Non hai armi da riparare"));
            it.Meta = Wear.Write(it.Meta, 100);
            return it.Def.Label;
        }

        /// <summary>Un'arma rotta, buttata o messa via non resta in mano.</summary>
        private void Disarm(Session s)
        {
            foreach (string w in s.Held.Where(w => !s.Bag.Any(b => b != null && b.Def.Weapon == w && b.Def.Ammo == 0 && !Wear.Broken(b))).ToArray())
            {
                s.Held.Remove(w);
                Players[s.Id].TriggerEvent(Ev.CWeapon, w, -1);
            }
        }
    }
}
