using System;
using System.Collections.Generic;

namespace Nexo
{
    /// <summary>
    /// Forma dei checkpoint Nexo 6 delle gare, senza chiamate al gioco: due montanti al neon turchese e corallo con un fascio alto, insegna NEXO 6
    /// in cima (a scacchi per il traguardo) e frecce che indicano la curva. Le immagini sono in nexo_cancelli.ytd, le disegna GateDraw.
    /// </summary>
    internal sealed class RaceGate
    {
        internal struct Quad { public float Ax, Ay, Az, Bx, By, Bz, Cx, Cy, Cz, Dx, Dy, Dz; public int R, G, B, A; public string Tex; }
        internal enum Look { Next, After, Finish, AfterFinish }

        public const float Height = 8.5f, BeamHeight = 45f;
        private static readonly int[] Teal = { 33, 225, 220 }, Coral = { 255, 82, 88 }, Lilac = { 150, 150, 235 }, White = { 255, 255, 255 };
        public const string Tube = "palo", Beam = "raggio", Dot = "punto", Arrow = "freccia";
        private const float PanelRatio = 8f;

        public readonly float X, Y, Z, HalfWidth;
        /// <summary>Direzione di marcia nel punto (versore) e destra di chi guida.</summary>
        public readonly float Fx, Fy, Rx, Ry;
        /// <summary>Curva dopo il punto in gradi, positiva a destra, fermata a 90.</summary>
        public readonly float Turn;
        private readonly Look _look;

        public RaceGate(float x, float y, float z, float fromX, float fromY, float toX, float toY, float radius, Look look)
        {
            X = x; Y = y; Z = z; _look = look;
            HalfWidth = Math.Max(4.5f, Math.Min(10f, radius * 0.5f));
            Unit(x - fromX, y - fromY, 0f, 1f, out float ix, out float iy);
            Unit(toX - x, toY - y, ix, iy, out float ox, out float oy);
            double right = Math.Atan2(iy * ox - ix * oy, ix * ox + iy * oy) * 180.0 / Math.PI;
            Turn = (float)Math.Max(-90.0, Math.Min(90.0, right));
            Unit(ix + ox, iy + oy, ix, iy, out Fx, out Fy);
            Rx = Fy; Ry = -Fx;
        }

        /// <summary>Quadrilateri da disegnare visti da (cx, cy) al secondo t. Da lontano tutto si ingrossa per restare leggibile.</summary>
        public void Build(List<Quad> to, float cx, float cy, float t)
        {
            float dist = (float)Math.Sqrt((cx - X) * (cx - X) + (cy - Y) * (cy - Y)), grow = Math.Max(1f, Math.Min(3f, dist / 60f));
            bool finish = _look == Look.Finish || _look == Look.AfterFinish, far = _look == Look.After || _look == Look.AfterFinish;
            float k = far ? 0.4f : 1f, pulse = far ? 1f : 0.86f + 0.14f * (float)Math.Sin(t * 5f);
            for (int side = -1; side <= 1; side += 2)
            {
                // Montanti: turchese a sinistra e corallo a destra, come il marchio. Al traguardo tutti e due corallo.
                int[] neon = finish || side > 0 ? Coral : Teal;
                float px = X + Rx * HalfWidth * side, py = Y + Ry * HalfWidth * side;
                Post(to, Tube, px, py, cx, cy, 1.5f * grow, -2f, Height, neon, (int)(255 * k * pulse));
                Post(to, Tube, px, py, cx, cy, 0.62f * grow, -2f, Height, White, (int)(235 * k));
                Post(to, Beam, px, py, cx, cy, 1.1f * grow, Height, BeamHeight, neon, (int)(190 * k));
                if (far) continue;
                // Tre luci salgono sul montante e tengono il ritmo.
                for (int i = 0; i < 3; i++)
                {
                    float up = (t * 0.55f + i / 3f) % 1f, size = 0.95f * grow;
                    Post(to, Dot, px, py, cx, cy, size, up * Height - size, up * Height + size, White, (int)(255 * Math.Sin(up * Math.PI)));
                }
            }
            if (far) return;
            // Insegna NEXO 6 tra i due montanti, con due luci che vanno dai lati al centro e tornano.
            float half = HalfWidth + 0.35f, tall = half * 2f / PanelRatio;
            Flat(to, finish ? "arrivo" : "insegna", 0f, Height + tall * 0.5f, 1f, 0f, half, tall * 0.5f, 0f, White, 255);
            float run = 1f - Math.Abs((t * 0.8f) % 2f - 1f);
            for (int side = -1; side <= 1; side += 2)
                for (int edge = 0; edge <= 1; edge++)
                    Flat(to, Dot, side * half * run, Height + tall * edge, 1f, 0f, 0.8f, 0.8f, -0.04f, White, 255);
            if (finish) return;
            // Tre frecce una dietro l'altra nel verso della curva: si accendono in sequenza.
            double a = Turn * Math.PI / 180.0;
            float rise = (float)Math.Cos(a), across = (float)Math.Sin(a), arrow = 2.3f * Math.Min(grow, 2f), mid = 4.6f + arrow * 0.3f;
            for (int i = 0; i < 3; i++)
            {
                float d = (i - 1) * arrow * 0.72f, light = Math.Max(0f, (float)Math.Cos(t * 7f - i * 1.1f));
                Flat(to, Arrow, across * d, mid + rise * d, rise, -across, arrow, arrow, -0.02f * i, Mix(i == 0 ? Teal : i == 1 ? Lilac : Coral, White, light * light), 255);
            }
        }

        private static int[] Mix(int[] a, int[] b, float k) => new[] { (int)(a[0] + (b[0] - a[0]) * k), (int)(a[1] + (b[1] - a[1]) * k), (int)(a[2] + (b[2] - a[2]) * k) };

        /// <summary>Immagine nel piano del cancello: (s, h) = centro, (rs, rh) = verso della sua destra, w e t = meta' larghezza e meta' altezza.</summary>
        private void Flat(List<Quad> to, string tex, float s, float h, float rs, float rh, float w, float t, float back, int[] c, int alpha)
        {
            float us = -rh, uh = rs; // il sopra dell'immagine
            Add(to, tex, P(s - rs * w - us * t, h - rh * w - uh * t, back), P(s + rs * w - us * t, h + rh * w - uh * t, back),
                P(s + rs * w + us * t, h + rh * w + uh * t, back), P(s - rs * w + us * t, h - rh * w + uh * t, back), c, alpha);
        }

        /// <summary>Montante sempre girato verso chi guarda.</summary>
        private void Post(List<Quad> to, string tex, float px, float py, float cx, float cy, float half, float low, float high, int[] c, int alpha)
        {
            Unit(px - cx, py - cy, Fx, Fy, out float dx, out float dy);
            float sx = dy * half, sy = -dx * half;
            Add(to, tex, new[] { px - sx, py - sy, Z + low }, new[] { px + sx, py + sy, Z + low }, new[] { px + sx, py + sy, Z + high }, new[] { px - sx, py - sy, Z + high }, c, alpha);
        }

        private float[] P(float s, float h, float back) => new[] { X + Rx * s + Fx * back, Y + Ry * s + Fy * back, Z + h };

        /// <summary>a, b, c, d = basso sinistra, basso destra, alto destra, alto sinistra dell'immagine.</summary>
        private static void Add(List<Quad> to, string tex, float[] a, float[] b, float[] c, float[] d, int[] col, int alpha) => to.Add(new Quad
        {
            Ax = a[0], Ay = a[1], Az = a[2], Bx = b[0], By = b[1], Bz = b[2], Cx = c[0], Cy = c[1], Cz = c[2], Dx = d[0], Dy = d[1], Dz = d[2],
            R = col[0], G = col[1], B = col[2], A = alpha, Tex = tex
        });

        private static void Unit(float x, float y, float elseX, float elseY, out float ux, out float uy)
        {
            float len = (float)Math.Sqrt(x * x + y * y);
            if (len < 0.01f) { ux = elseX; uy = elseY; } else { ux = x / len; uy = y / len; }
        }
    }
}
