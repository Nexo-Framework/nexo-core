namespace Nexo;

/// <summary>Conti della visuale, senza funzioni di gioco: si provano fuori da FiveM.</summary>
internal static class CameraMath
{
    private const float Deg = MathF.PI / 180f;

    /// <summary>Angolo riportato fra -180 e 180.</summary>
    public static float Wrap(float angle)
    {
        angle %= 360f;
        if (angle > 180f) angle -= 360f;
        else if (angle <= -180f) angle += 360f;
        return angle;
    }

    /// <summary>Quanta parte della distanza si recupera in questo fotogramma: uguale a 30 e a 144 FPS.</summary>
    public static float Follow(float stiffness, float dt) => 1f - MathF.Exp(-stiffness * dt);

    public static float SmoothStep(float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return t * t * (3f - 2f * t);
    }

    /// <summary>Direzione per rotazione GTA (yaw 0 = nord, positivo in senso antiorario).</summary>
    public static (float X, float Y, float Z) Direction(float yaw, float pitch)
    {
        float cos = MathF.Cos(pitch * Deg);
        return (-MathF.Sin(yaw * Deg) * cos, MathF.Cos(yaw * Deg) * cos, MathF.Sin(pitch * Deg));
    }

    public static (float Yaw, float Pitch) Angles(float x, float y, float z)
        => (MathF.Atan2(-x, y) / Deg, MathF.Atan2(z, MathF.Sqrt(x * x + y * y)) / Deg);
}
