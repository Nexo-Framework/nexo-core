using System;

namespace Nexo
{
    /// <summary>Quando e dove accendere gli effetti delle gare, senza chiamate al gioco. Per adesso solo sulla RB Ring.</summary>
    internal static class FxZone
    {
        public const float Lead = 0.35f; // secondi prima del cancello: a 200 km/h un effetto acceso al passaggio resta alle spalle

        /// <summary>Dentro il circuito RB Ring (la citta' e le altre piste sono a piu' di 2 km).</summary>
        public static bool RbRing(float x, float y) => x > -7300f && x < -5900f && y > 6100f && y < 8000f;

        /// <summary>Si sta per passare il cancello: (fx, fy) = verso di marcia, vx e vy = velocita' in m/s.</summary>
        public static bool Crossing(float x, float y, float vx, float vy, float gateX, float gateY, float fx, float fy, float radius)
        {
            float dx = gateX - x, dy = gateY - y, ahead = dx * fx + dy * fy, side = Math.Abs(dx * fy - dy * fx), speed = vx * fx + vy * fy;
            return speed > 3f && side <= radius && ahead > -3f && ahead <= Math.Max(5f, speed * Lead);
        }

        /// <summary>Direzione del gioco (gradi, 0 = nord) di un verso di marcia.</summary>
        public static float Heading(float fx, float fy) => (float)(Math.Atan2(-fx, fy) * 180 / Math.PI);
    }
}
