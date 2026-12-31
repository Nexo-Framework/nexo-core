using System;

namespace Nexo
{
    /// <summary>NOS del Drift: si ricarica guidando, di piu' in derapata, e si consuma mentre spinge. Valori di ENCH 2.</summary>
    internal static class Nos
    {
        public const double Full = 100;
        private const double Regen = 4, DriftBonus = 8, Drain = 26;
        /// <summary>m/s guadagnati al secondo e velocita' oltre la quale non spinge piu' (circa 280 km/h).</summary>
        private const float Accel = 6.5f, Cap = 78f;

        public static double Refill(double nos, bool drifting, double dt) => Math.Min(Full, nos + (Regen + (drifting ? DriftBonus : 0)) * dt);
        public static double Burn(double nos, double dt) => Math.Max(0, nos - Drain * dt);
        public static float Push(float speed, float dt) => speed >= Cap ? 0f : Math.Min(Accel * dt, Cap - speed);
    }

    /// <summary>Temperatura delle gomme in gradi: derapata e burnout le scaldano, l'aria le raffredda. Solo da vedere, non cambia la tenuta.</summary>
    internal sealed class TyreHeat
    {
        private const double Start = 35, Ambient = 28, MaxFront = 120, MaxRear = 135, FrontShare = 0.45;
        public double FrontLeft = Start, FrontRight = Start, RearLeft = Start, RearRight = Start;

        public void Step(double dt, double kmh, double angle, double rpm, bool drifting, bool burnout)
        {
            double heat = burnout ? 34 * dt : drifting ? (angle * 0.48 + rpm * 7.2) * dt : 0;
            double front = burnout ? 0 : heat * FrontShare, cool = (kmh * 0.1 + 1.6) * dt;
            FrontLeft = Next(FrontLeft, front, cool, MaxFront);
            FrontRight = Next(FrontRight, front, cool, MaxFront);
            RearLeft = Next(RearLeft, heat, cool, MaxRear);
            RearRight = Next(RearRight, heat, cool, MaxRear);
        }

        private static double Next(double t, double heat, double cool, double max) => Math.Max(Ambient, Math.Min(max, t + heat) - cool);
    }
}
