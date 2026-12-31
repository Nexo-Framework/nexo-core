using System.Collections.Generic;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>Gli uomini di questo giocatore: lo seguono, salgono nella sua auto, scendono con lui e attaccano chi vedono.</summary>
    internal sealed partial class GangNpcs
    {
        private const float FoeAt = 60f, LeashAt = 70f, LostAt = 130f;
        private const int EnterMs = 6000, WarpMs = 9000;

        /// <summary>Un ordine "segue" il cui capo e' questo giocatore.</summary>
        private void Follow(GangOrder o, Local l, int ped, int me, int seat, int now)
        {
            int group = GetPlayerGroup(PlayerId());
            if (!l.Ready)
            {
                Setup(o, GangBook.Post(o.Gang, o.Index), ped);
                GiveWeaponToPed(ped, unchecked((uint)GetHashKey(GangBook.CarWeapon)), 500, false, false);
                SetPedInfiniteAmmo(ped, true, unchecked((uint)GetHashKey(GangBook.CarWeapon)));
                SetNetworkIdCanMigrate(o.Net, false); // resta di chi comanda
                SetGroupSeparationRange(group, 9999f);
                l.Ready = true;
                l.Task = "";
            }
            if (!IsPedGroupMember(ped, group))
            {
                SetPedAsGroupMember(ped, group);
                SetPedNeverLeavesGroup(ped, true);
            }

            int mine = GetVehiclePedIsIn(me, false), his = GetVehiclePedIsIn(ped, false);
            if (mine != 0 && his != mine) { Board(l, ped, mine, his, seat, now); return; }
            l.Boarding = 0;
            if (mine == 0 && his != 0)
            {
                if (now > l.NextAt) { l.NextAt = now + 2000; TaskLeaveVehicle(ped, his, 256); }
                l.Task = "scende";
                return;
            }

            bool riding = mine != 0;
            string hands = riding ? GangBook.CarWeapon : GangBook.Post(o.Gang, o.Index).Weapon;
            uint weapon = unchecked((uint)GetHashKey(hands));
            if (GetSelectedPedWeapon(ped) != unchecked((int)weapon)) SetCurrentPedWeapon(ped, weapon, true);
            SetPedCombatAttributes(ped, 3, !riding); // in auto con te spara dal finestrino, non scende

            float far = Vector3.Distance(GetEntityCoords(ped, false), GetEntityCoords(me, false));
            int foe = far > LeashAt ? 0 : NearestFoe(ped, me);
            if (foe != 0)
            {
                string task = "attacca|" + foe + "|" + riding;
                if (task == l.Task && (IsPedInCombat(ped, foe) || now < l.NextAt)) return;
                l.Task = task;
                l.NextAt = now + AgainMs;
                TaskCombatPed(ped, foe, 0, 16);
                return;
            }
            if (riding)
            {
                if (l.Task != "a bordo") { l.Task = "a bordo"; ClearPedTasks(ped); }
                return;
            }
            if (far > LostAt && !IsEntityOnScreen(ped) || GetEntityCoords(me, false).Z - GetEntityCoords(ped, false).Z > 40f) { Fetch(ped, me); l.Task = ""; }
            string walk = far > 7f ? "corre" : "vicino";
            if (walk == l.Task && now < l.NextAt) return;
            bool fought = l.Task.StartsWith("attacca") || l.Task.Length == 0;
            l.NextAt = now + AgainMs;
            if (walk == l.Task && walk == "vicino") return;
            l.Task = walk;
            if (fought) ClearPedTasks(ped);
            // Ognuno al suo posto dietro al capo: uno a destra, uno a sinistra, uno in mezzo.
            TaskFollowToOffsetOfEntity(ped, me, seat == 0 ? 1.8f : seat == 1 ? -1.8f : 0f, seat == 2 ? -3f : -1.8f, 0f, far > 20f ? 3f : 2f, -1, 2.5f, true);
        }

        /// <summary>Sale nell'auto del capo; se non ce la fa in tempo ci si ritrova dentro.</summary>
        private static void Board(Local l, int ped, int car, int his, int seat, int now)
        {
            if (l.Boarding == 0) { l.Boarding = now; l.NextAt = 0; }
            if (his != 0) { if (now > l.NextAt) { l.NextAt = now + 2000; TaskLeaveVehicle(ped, his, 256); } return; }
            int free = -2, seats = GetVehicleMaxNumberOfPassengers(car);
            for (int i = 0; i < seats && free == -2; i++) if (IsVehicleSeatFree(car, (seat + i) % seats)) free = (seat + i) % seats;
            if (free == -2) return; // posti finiti: arriva a piedi
            bool late = now - l.Boarding > WarpMs, away = Vector3.Distance(GetEntityCoords(ped, false), GetEntityCoords(car, false)) > 30f && GetEntitySpeed(car) > 6f;
            if (late || away)
            {
                SetPedIntoVehicle(ped, car, free);
                l.Task = "";
                return;
            }
            if (now < l.NextAt) return;
            l.NextAt = now + EnterMs;
            l.Task = "sale";
            ClearPedTasks(ped);
            TaskEnterVehicle(ped, car, WarpMs, free, 3f, 1, 0);
        }

        /// <summary>Rimasto indietro e fuori dalla vista: ricompare alle spalle del capo.</summary>
        private static void Fetch(int ped, int me)
        {
            Vector3 behind = GetOffsetFromEntityInWorldCoords(me, 0f, -8f, 0f), to = Vector3.Zero;
            if (!GetSafeCoordForPed(behind.X, behind.Y, behind.Z, false, ref to, 16) || Vector3.Distance(to, behind) > 15f) to = behind;
            SetEntityCoords(ped, to.X, to.Y, to.Z, false, false, false, false);
        }

        /// <summary>Il nemico piu' vicino che si vede: chi difende le altre zone, i giocatori delle altre bande e i loro uomini.</summary>
        private int NearestFoe(int ped, int me)
        {
            int best = 0;
            float near = FoeAt;
            Vector3 at = GetEntityCoords(ped, false);
            foreach (int foe in _foes)
            {
                if (!DoesEntityExist(foe) || IsEntityDead(foe)) continue;
                float d = Vector3.Distance(at, GetEntityCoords(foe, false));
                if (d >= near || !(Clear(ped, foe) || Clear(me, foe))) continue;
                near = d;
                best = foe;
            }
            return best;
        }

        /// <summary>Linea libera, contando l'auto se il bersaglio e' dentro.</summary>
        private static bool Clear(int ped, int foe)
        {
            int car = GetVehiclePedIsIn(foe, false);
            return HasEntityClearLosToEntity(ped, foe, 17) || car != 0 && HasEntityClearLosToEntity(ped, car, 17);
        }
    }
}
