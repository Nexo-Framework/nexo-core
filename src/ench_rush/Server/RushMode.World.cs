using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo;

/// <summary>
/// Auto per la fuga, create dal server: nel bucket "strict" i client non possono creare niente e il traffico non compare.
/// ench_rush_police 1 porta SOLO il bucket 1300 a "relaxed" con popolazione: traffico e polizia di GTA. Spento di fabbrica.
/// </summary>
public sealed partial class RushMode
{
    private const int CarsEveryMs = 10000;
    private const int CarGraceMs = 15000;
    private const int MaxCars = 16;
    private const double SlotFree = 6.0;

    private sealed record Car(int Entity, int Slot, long At);

    private readonly List<Car> _cars = new();
    private long _nextCarsAt;

    private void WorldTick(long ms)
    {
        if (ms < _nextCarsAt) return;
        _nextCarsAt = ms + CarsEveryMs;
        if (GetConvarInt("ench_rush_police", 0) == 1)
        {
            SetRoutingBucketEntityLockdownMode(Bucket1300, "relaxed");
            SetRoutingBucketPopulationEnabled(Bucket1300, true);
        }
        if (_seats.Count == 0) { RemoveCars(); return; }
        _cars.RemoveAll(c => ms - c.At > CarGraceMs && !DoesEntityExist(c.Entity));
        List<CarSlot> slots = _game.Config.Cars;
        for (int i = 0; i < slots.Count; i++)
        {
            CarSlot slot = slots[i];
            if (_cars.Exists(c => Occupies(c, i, slot, ms))) continue;
            if (_cars.Count >= MaxCars && !RemoveOldestEmpty()) return;
            int car = CreateVehicleServerSetter(unchecked((uint)GetHashKey(slot.Model)), slot.Model is "sanchez" or "bati" ? "bike" : "automobile",
                (float)slot.X, (float)slot.Y, (float)slot.Z, (float)slot.Heading);
            if (car == 0) { Log(L.T("[{0}] auto non creata: {1}", "ench_rush", slot.Model)); continue; }
            TriggerEvent(Ev.LTempCar, Token.Get(), car);
            SetEntityRoutingBucket(car, Bucket1300);
            _cars.Add(new Car(car, i, ms));
        }
    }

    private static bool Occupies(Car car, int index, CarSlot slot, long ms)
    {
        if (!DoesEntityExist(car.Entity)) return car.Slot == index;
        if (car.Slot == index && ms - car.At < CarGraceMs) return true;
        Vector3 at = GetEntityCoords(car.Entity);
        return RobRunGame.Distance(at.X, at.Y, at.Z, slot.X, slot.Y, slot.Z) < SlotFree;
    }

    private bool RemoveOldestEmpty()
    {
        for (int i = 0; i < _cars.Count; i++)
        {
            int entity = _cars[i].Entity;
            bool used = false;
            for (int seat = -1; seat < 3 && !used; seat++) used = DoesEntityExist(entity) && GetPedInVehicleSeat(entity, seat) != 0;
            if (used) continue;
            if (DoesEntityExist(entity)) DeleteEntity(entity);
            _cars.RemoveAt(i);
            return true;
        }
        return false;
    }

    private void RemoveCars()
    {
        foreach (Car c in _cars)
            try { if (DoesEntityExist(c.Entity)) DeleteEntity(c.Entity); } catch { /* gia' tolta */ }
        _cars.Clear();
    }
}
