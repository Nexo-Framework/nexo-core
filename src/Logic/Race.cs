using System;
using System.Collections.Generic;
using System.Linq;

namespace Nexo
{
    /// <summary>Un pilota in gara. I tempi sono in millisecondi, nello stesso orologio passato a Race.</summary>
    internal sealed class Racer
    {
        public int Id;
        public string Name;
        /// <summary>Giro in corso, da 1.</summary>
        public int Lap = 1;
        /// <summary>Prossimo checkpoint da prendere.</summary>
        public int Next;
        public long LapStart, LastLap, BestLap, Total;
        public bool Finished;
        /// <summary>Ordine d'arrivo, 0 = ancora in gara.</summary>
        public int Place;
        public float X, Y;
        public bool Placed;
        /// <summary>Distanza dal prossimo checkpoint, per la classifica.</summary>
        public float Gap;
    }

    internal enum RacePass { None, Checkpoint, Lap, Finish }

    /// <summary>
    /// Gara a checkpoint, senza chiamate al gioco: ordine dei passaggi, giri, tempi e classifica.
    /// L'ultimo checkpoint e' il traguardo. Le posizioni le legge il server: il client non dichiara niente.
    /// </summary>
    internal sealed class Race
    {
        /// <summary>Oltre questi metri tra due letture non e' guida ma uno spostamento: conta solo il punto d'arrivo.</summary>
        private const float MaxStep = 60f;
        public const int MinPoints = 2, MaxLaps = 10;

        public readonly List<SpawnPoint> Points;
        public readonly int Laps;
        public readonly float Radius;
        public readonly List<Racer> Racers = new List<Racer>();
        private long _start;
        private int _arrived;

        public Race(List<SpawnPoint> points, int laps, float radius)
        {
            Points = points;
            Laps = Math.Max(1, Math.Min(MaxLaps, laps));
            Radius = radius;
        }

        public Racer Find(int id) => Racers.FirstOrDefault(r => r.Id == id);
        public bool Over => Racers.All(r => r.Finished);

        public void Go(long now)
        {
            _start = now;
            foreach (var r in Racers) { r.LapStart = now; r.Placed = false; }
        }

        /// <summary>Nuova posizione del pilota: dice se ha preso il checkpoint. Si guarda tutto il tratto fatto, cosi' ad alta velocita' non lo salta.</summary>
        public RacePass Move(Racer r, float x, float y, long now)
        {
            if (r.Finished) return RacePass.None;
            var cp = Points[r.Next];
            float step = r.Placed ? Dist(x, y, r.X, r.Y) : float.MaxValue;
            bool hit = Dist(x, y, cp.X, cp.Y) <= Radius || (step <= MaxStep && Segment(cp.X, cp.Y, r.X, r.Y, x, y) <= Radius);
            r.X = x; r.Y = y; r.Placed = true;
            r.Gap = Dist(x, y, cp.X, cp.Y);
            if (!hit) return RacePass.None;

            r.Next = (r.Next + 1) % Points.Count;
            r.Gap = Dist(x, y, Points[r.Next].X, Points[r.Next].Y);
            if (r.Next != 0) return RacePass.Checkpoint;

            r.LastLap = now - r.LapStart;
            if (r.BestLap == 0 || r.LastLap < r.BestLap) r.BestLap = r.LastLap;
            r.LapStart = now;
            if (r.Lap < Laps) { r.Lap++; return RacePass.Lap; }
            r.Finished = true;
            r.Place = ++_arrived;
            r.Total = now - _start;
            return RacePass.Finish;
        }

        /// <summary>Prima chi e' arrivato, poi giro, checkpoint e distanza dal prossimo.</summary>
        public List<Racer> Order() => Racers.OrderBy(r => r.Finished ? r.Place : int.MaxValue)
            .ThenByDescending(r => r.Lap).ThenByDescending(r => r.Next).ThenBy(r => r.Gap).ToList();

        /// <summary>Dove rimettere l'auto: l'ultimo checkpoint preso, girata verso il prossimo. null = non ne ha ancora presi.</summary>
        public SpawnPoint Back(Racer r)
        {
            if (r.Next == 0 && r.Lap == 1) return null;
            var last = Points[(r.Next + Points.Count - 1) % Points.Count];
            var next = Points[r.Next];
            // La direzione scritta nel file segue la strada: in curva e' meglio della linea dritta verso il prossimo punto.
            return new SpawnPoint(last.X, last.Y, last.Z, last.H != 0f ? last.H : Heading(last.X, last.Y, next.X, next.Y));
        }

        /// <summary>Direzione di GTA (0 = nord, cresce in senso antiorario) per andare da un punto all'altro.</summary>
        public static float Heading(float x, float y, float toX, float toY)
        {
            double h = Math.Atan2(-(toX - x), toY - y) * 180.0 / Math.PI;
            return (float)(h < 0 ? h + 360.0 : h);
        }

        /// <summary>"1:04.82"</summary>
        public static string Time(long ms)
        {
            if (ms < 0) ms = 0;
            return (ms / 60000) + ":" + (ms / 1000 % 60).ToString("00") + "." + (ms / 10 % 100).ToString("00");
        }

        private static float Dist(float ax, float ay, float bx, float by)
        {
            float dx = ax - bx, dy = ay - by;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }

        /// <summary>Distanza del punto p dal tratto a-b.</summary>
        private static float Segment(float px, float py, float ax, float ay, float bx, float by)
        {
            float dx = bx - ax, dy = by - ay, len = dx * dx + dy * dy;
            float t = len <= 0f ? 0f : Math.Max(0f, Math.Min(1f, ((px - ax) * dx + (py - ay) * dy) / len));
            return Dist(px, py, ax + dx * t, ay + dy * t);
        }
    }
}
