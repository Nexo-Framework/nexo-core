namespace Nexo
{
    public enum PhoneStep { None, Own, Close, Outside }

    /// <summary>Cosa fa F3 quando nell'RP può esserci il telefono di un altro script.</summary>
    public static class PhoneKeyRules
    {
        /// <summary>Il telefono dell'altro script vale solo se si è annunciato e solo in Full RP e Semi RP.</summary>
        public static bool UseOutside(bool announced, string mode) => announced && Ev.IsRp(mode);

        public static PhoneStep Press(bool announced, bool outsideOpen, string mode, string menu, bool spawned)
        {
            if (outsideOpen) return PhoneStep.Outside; // lo stesso tasto lo chiude, anche se nel frattempo si è usciti dall'RP
            if (menu == "phone") return PhoneStep.Close;
            if (!spawned) return PhoneStep.None;
            return UseOutside(announced, mode) ? PhoneStep.Outside : PhoneStep.Own;
        }
    }
}
