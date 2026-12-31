using System.Collections.Generic;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>Disegna i checkpoint di RaceGate con le immagini di nexo_cancelli.ytd (risorsa nexo_rbring). Senza la risorsa restano i montanti pieni.</summary>
    internal static class GateDraw
    {
        private const string Dict = "nexo_cancelli";
        private static int _askAt;

        public static void All(List<RaceGate.Quad> quads)
        {
            bool ready = HasStreamedTextureDictLoaded(Dict);
            if (!ready && GetGameTimer() >= _askAt) { _askAt = GetGameTimer() + 1000; RequestStreamedTextureDict(Dict, false); }
            foreach (var q in quads)
            {
                if (ready)
                {
                    // Si vede da un lato solo: ogni triangolo si disegna nei due versi.
                    Sprite(q, q.Ax, q.Ay, q.Az, 0f, 1f, q.Bx, q.By, q.Bz, 1f, 1f, q.Cx, q.Cy, q.Cz, 1f, 0f);
                    Sprite(q, q.Ax, q.Ay, q.Az, 0f, 1f, q.Cx, q.Cy, q.Cz, 1f, 0f, q.Dx, q.Dy, q.Dz, 0f, 0f);
                }
                else if (q.Tex == RaceGate.Tube)
                {
                    Plain(q, q.Ax, q.Ay, q.Az, q.Bx, q.By, q.Bz, q.Cx, q.Cy, q.Cz);
                    Plain(q, q.Ax, q.Ay, q.Az, q.Cx, q.Cy, q.Cz, q.Dx, q.Dy, q.Dz);
                }
            }
        }

        private static void Sprite(RaceGate.Quad q, float ax, float ay, float az, float au, float av, float bx, float by, float bz, float bu, float bv, float cx, float cy, float cz, float cu, float cv)
        {
            DrawSpritePoly(ax, ay, az, bx, by, bz, cx, cy, cz, q.R, q.G, q.B, q.A, Dict, q.Tex, au, av, 1f, bu, bv, 1f, cu, cv, 1f);
            DrawSpritePoly(cx, cy, cz, bx, by, bz, ax, ay, az, q.R, q.G, q.B, q.A, Dict, q.Tex, cu, cv, 1f, bu, bv, 1f, au, av, 1f);
        }

        private static void Plain(RaceGate.Quad q, float ax, float ay, float az, float bx, float by, float bz, float cx, float cy, float cz)
        {
            int a = q.A / 3;
            DrawPoly(ax, ay, az, bx, by, bz, cx, cy, cz, q.R, q.G, q.B, a);
            DrawPoly(cx, cy, cz, bx, by, bz, ax, ay, az, q.R, q.G, q.B, a);
        }
    }
}
