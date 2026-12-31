using System;

namespace Nexo
{
    /// <summary>
    /// Freni della moto, uno per ruota: solo conti, nessuna chiamata al gioco. Davanti frena forte, abbassa il muso e a fondo alza la ruota
    /// dietro; in piega tiene meno. Dietro frena poco, abbassa la moto in impennata e premuto a fondo blocca la ruota.
    /// </summary>
    internal sealed class BikeBrakes
    {
        public const float LockAt = 0.92f, UnlockAt = 0.8f, StoppieMax = 20;
        private readonly GearSetup _s;
        private float _level;
        private bool _known;

        public BikeBrakes(GearSetup s) { _s = s; }

        /// <summary>Frenata lungo la strada, m/s2.</summary>
        public float Slow { get; private set; }
        /// <summary>Spinta in alto sulla ruota dietro, m/s2: sotto 5 comprime solo la forcella, sopra alza la ruota.</summary>
        public float Dive { get; private set; }
        /// <summary>Spinta in basso sulla ruota davanti, m/s2: il freno dietro che chiude l'impennata.</summary>
        public float Settle { get; private set; }
        /// <summary>Ruota dietro bloccata: la moto scoda.</summary>
        public bool Lock { get; private set; }

        /// <param name="pitch">Muso in su positivo, gradi.</param>
        /// <param name="wheels">Tutte e due le ruote a terra.</param>
        /// <param name="ground">Almeno una ruota a terra.</param>
        /// <param name="lean">Gradi di piega.</param>
        /// <param name="front">Freno davanti e dietro, 0..1.</param>
        public void Step(float dt, float kmh, float pitch, bool wheels, bool ground, float lean, float front, float rear)
        {
            // La pendenza della strada si impara con tutte e due le ruote a terra: serve a capire quale delle due e' alzata.
            if (!_known) { _level = pitch; _known = true; }
            else if (wheels) _level += (pitch - _level) * Math.Min(1, dt * 4);
            Slow = Dive = Settle = 0;
            if (!ground || kmh < 3) { Lock = false; return; }
            float tilt = wheels ? 0 : pitch - _level;
            bool frontUp = tilt > 5, rearUp = tilt < -5;
            float lean01 = GearSetup.Clamp((Math.Abs(lean) - 15) / 35, 0, 1);
            float f = frontUp ? 0 : front * (1 - 0.45f * lean01);
            Lock = !rearUp && kmh > 12 && rear > (Lock ? UnlockAt : LockAt);
            // Frenando davanti il peso lascia la ruota dietro: le resta meno presa. Bloccata frena meno di quando gira.
            float r = rearUp ? 0 : rear * (1 - 0.5f * f) * (Lock ? 0.7f : 1);
            Slow = f * _s.Front + r * _s.Rear;
            float fast = GearSetup.Clamp((kmh - 8) / 20, 0, 1);
            float nose = 4.2f * f + 3.4f * GearSetup.Clamp((f - 0.88f) / 0.12f, 0, 1);
            Dive = nose * fast * (rearUp ? GearSetup.Clamp((StoppieMax + tilt) / 12, 0, 1) : 1);
            Settle = frontUp ? 6 * rear : 0;
        }
    }
}
