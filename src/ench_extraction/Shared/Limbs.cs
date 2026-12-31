namespace Nexo;

/// <summary>Vita per arti: stima fatta sull'ultimo osso colpito. Sotto il 30% alle gambe si zoppica.</summary>
internal sealed class Limbs
{
    private const int HeadBone = 31086;
    private static readonly int[] LegBones = { 58271, 51826, 36864, 63931 };
    private static readonly int[] ArmBones = { 45509, 61163, 40269, 28252 };

    public double Head { get; private set; } = 100;
    public double Torso { get; private set; } = 100;
    public double Arms { get; private set; } = 100;
    public double Legs { get; private set; } = 100;
    public bool Limping => Legs < 30;

    public void Reset() => Head = Torso = Arms = Legs = 100;

    /// <param name="bone">osso colpito, 0 = sconosciuto (conta come torso)</param>
    public void Hit(int bone, int damage)
    {
        if (damage <= 0) return;
        if (bone == HeadBone) Head = Less(Head, damage * 1.5);
        else if (Array.IndexOf(LegBones, bone) >= 0) Legs = Less(Legs, damage);
        else if (Array.IndexOf(ArmBones, bone) >= 0) Arms = Less(Arms, damage);
        else Torso = Less(Torso, damage);
    }

    private static double Less(double now, double damage) => Math.Max(0, now - damage);
}
