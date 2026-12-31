using CitizenFX.Core.Native;

namespace Nexo
{
    /// <summary>
    /// Un pulsante del controller letto dai comandi di gioco a ogni fotogramma. RegisterKeyMapping con PAD_DIGITALBUTTON non serve:
    /// FiveM lo rifiuta ("Invalid I/O parameter pairing" nel log del client) e il comando non parte mai.
    /// Gli stessi comandi hanno anche un tasto della tastiera (INVIO, SPAZIO, Q): una pressione vale solo se in quel momento si usa il controller.
    /// </summary>
    public sealed class PadButton
    {
        public const int A = 201, B = 202, X = 203, LB = 205, RB = 206, View = 217;
        private readonly int _control, _holdMs;
        private bool _raw, _fired;
        private int _since;

        /// <summary>Premuto adesso, da quando si poteva usare.</summary>
        public bool Down { get; private set; }

        /// <param name="holdMs">0 = scatta appena si preme; altrimenti dopo averlo tenuto cosi' a lungo.</param>
        public PadButton(int control, int holdMs = 0) { _control = control; _holdMs = holdMs; }

        /// <summary>Da chiamare una volta a fotogramma. Vero una volta sola per pressione. Una pressione iniziata dentro un menu non conta.</summary>
        public bool Step(bool allowed)
        {
            bool raw = API.IsDisabledControlPressed(2, _control) || API.IsControlPressed(2, _control);
            bool start = raw && !_raw;
            _raw = raw;
            if (!raw || !allowed) { Down = false; return false; }
            if (start && !API.IsUsingKeyboard(0)) { Down = true; _fired = false; _since = API.GetGameTimer(); }
            if (!Down || _fired || API.GetGameTimer() - _since < _holdMs) return false;
            return _fired = true;
        }
    }
}
