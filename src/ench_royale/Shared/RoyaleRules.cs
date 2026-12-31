namespace Nexo;

internal static class RoyaleNames
{
    public const string Mode = "battleroyale";
    /// <summary>server -> client: x, y, z del lancio</summary>
    public const string CDrop = "ench_royale:client:drop";
    /// <summary>server -> client: casse "x,y;x,y;..." ("" = nessuna partita)</summary>
    public const string CCrates = "ench_royale:client:crates";
    /// <summary>server -> client: indice della cassa ormai vuota</summary>
    public const string CTaken = "ench_royale:client:taken";
    /// <summary>server -> client: centro x, y, raggio, centro x, y, raggio finale della fase, ms di attesa, ms di stretta, vivi</summary>
    public const string CZone = "ench_royale:client:zone";
    /// <summary>server -> client: giocatori ancora vivi</summary>
    public const string CAlive = "ench_royale:client:alive";
    /// <summary>client -> server: indice della cassa</summary>
    public const string SLoot = "ench_royale:server:loot";
    public const float LootDistance = 2.2f, ServerDistance = 4.5f, DropHeight = 420f;
}

/// <summary>Il cerchio: sta fermo, poi si stringe verso un cerchio piu' piccolo che gli sta dentro.</summary>
internal struct Ring
{
    public float X, Y, R, ToX, ToY, ToR;
    /// <summary>ms di attesa prima della stretta, ms della stretta</summary>
    public int WaitMs, ShrinkMs;

    /// <param name="elapsed">ms dall'inizio della fase</param>
    public void At(int elapsed, out float x, out float y, out float r)
    {
        float k = ShrinkMs <= 0 ? 1f : Math.Max(0f, Math.Min(1f, (elapsed - WaitMs) / (float)ShrinkMs));
        x = X + (ToX - X) * k;
        y = Y + (ToY - Y) * k;
        r = R + (ToR - R) * k;
    }

    /// <summary>Cerchio della fase dopo: sempre tutto dentro quello di adesso.</summary>
    /// <param name="angle">0..1</param>
    /// <param name="far">0..1, quanto lontano dal centro</param>
    public static Ring Next(float x, float y, float r, float shrink, double angle, double far, int waitMs, int shrinkMs)
    {
        float to = r * shrink, free = (r - to) * (float)far;
        double a = angle * Math.PI * 2;
        return new Ring { X = x, Y = y, R = r, ToX = x + (float)Math.Cos(a) * free, ToY = y + (float)Math.Sin(a) * free, ToR = to, WaitMs = waitMs, ShrinkMs = shrinkMs };
    }
}
