namespace Nexo
{
    /// <summary>
    /// Frizione automatica per chi cambia a mano senza pedale: dice quanto tirare la leva (0 lasciata, 1 tirata) da passare a Gearbox.
    /// Attacca con i giri: al minimo e' staccata, quindi da fermi il motore non si spegne, e con il gas l'auto parte senza strappi.
    /// </summary>
    internal sealed class AutoClutch
    {
        private const float Open = 0.15f, Closed = 0.33f; // giri a cui comincia ad attaccare e a cui ha attaccato del tutto
        public float Lever { get; private set; } = 1;

        public void Reset() => Lever = 1;

        /// <param name="engine">Giri del motore (Gearbox.Engine).</param>
        /// <param name="wheel">Giri che avrebbe il motore attaccato alla ruota; 0 in folle.</param>
        /// <param name="hold">true = tieni staccato: auto ferma sulla griglia, motore spento da un EMP.</param>
        public float Step(float dt, float engine, float wheel, bool hold)
        {
            float want = hold ? 1 : 1 - GearSetup.Clamp((System.Math.Max(engine, wheel) - Open) / (Closed - Open), 0, 1);
            return Lever = GearSetup.Clamp(want, Lever - 5 * dt, Lever + 14 * dt);
        }
    }
}
