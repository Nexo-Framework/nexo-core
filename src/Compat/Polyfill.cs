// Pezzi di .NET recente che mancano al Mono di FiveM Legacy: servono solo alle risorse portate da ENCH 2 (Compat=true nel .csproj),
// cosi' le regole di gioco restano uguali a quelle provate la'. Tutto internal: ogni DLL ha la sua copia e non si pesta con altre.
using System.Runtime.CompilerServices;

namespace System.Runtime.CompilerServices
{
    internal static class IsExternalInit { }
    [AttributeUsage(AttributeTargets.All)] internal sealed class RequiredMemberAttribute : Attribute { }
    [AttributeUsage(AttributeTargets.All, AllowMultiple = true)] internal sealed class CompilerFeatureRequiredAttribute : Attribute { public CompilerFeatureRequiredAttribute(string name) { } }
    [AttributeUsage(AttributeTargets.All)]
    internal sealed class TupleElementNamesAttribute : Attribute { public TupleElementNamesAttribute(string[] names) { } }
}

namespace System.Diagnostics.CodeAnalysis
{
    [AttributeUsage(AttributeTargets.All)] internal sealed class SetsRequiredMembersAttribute : Attribute { }
    [AttributeUsage(AttributeTargets.Parameter)] internal sealed class NotNullWhenAttribute : Attribute { public NotNullWhenAttribute(bool value) { } }
}

namespace System
{
    internal struct ValueTuple<T1, T2> : IEquatable<(T1, T2)>
    {
        public T1 Item1; public T2 Item2;
        public ValueTuple(T1 a, T2 b) { Item1 = a; Item2 = b; }
        public bool Equals((T1, T2) o) => EqualityComparer<T1>.Default.Equals(Item1, o.Item1) && EqualityComparer<T2>.Default.Equals(Item2, o.Item2);
        public override bool Equals(object o) => o is ValueTuple<T1, T2> t && Equals(t);
        public override int GetHashCode() => (Item1?.GetHashCode() ?? 0) * 397 ^ (Item2?.GetHashCode() ?? 0);
    }

    internal struct ValueTuple<T1, T2, T3> : IEquatable<(T1, T2, T3)>
    {
        public T1 Item1; public T2 Item2; public T3 Item3;
        public ValueTuple(T1 a, T2 b, T3 c) { Item1 = a; Item2 = b; Item3 = c; }
        public bool Equals((T1, T2, T3) o) => EqualityComparer<T1>.Default.Equals(Item1, o.Item1) && EqualityComparer<T2>.Default.Equals(Item2, o.Item2) && EqualityComparer<T3>.Default.Equals(Item3, o.Item3);
        public override bool Equals(object o) => o is ValueTuple<T1, T2, T3> t && Equals(t);
        public override int GetHashCode() => ((Item1?.GetHashCode() ?? 0) * 397 ^ (Item2?.GetHashCode() ?? 0)) * 397 ^ (Item3?.GetHashCode() ?? 0);
    }

    internal struct ValueTuple<T1, T2, T3, T4>
    {
        public T1 Item1; public T2 Item2; public T3 Item3; public T4 Item4;
        public ValueTuple(T1 a, T2 b, T3 c, T4 d) { Item1 = a; Item2 = b; Item3 = c; Item4 = d; }
    }

    internal struct ValueTuple<T1, T2, T3, T4, T5>
    {
        public T1 Item1; public T2 Item2; public T3 Item3; public T4 Item4; public T5 Item5;
        public ValueTuple(T1 a, T2 b, T3 c, T4 d, T5 e) { Item1 = a; Item2 = b; Item3 = c; Item4 = d; Item5 = e; }
    }

    internal struct ValueTuple<T1, T2, T3, T4, T5, T6>
    {
        public T1 Item1; public T2 Item2; public T3 Item3; public T4 Item4; public T5 Item5; public T6 Item6;
        public ValueTuple(T1 a, T2 b, T3 c, T4 d, T5 e, T6 f) { Item1 = a; Item2 = b; Item3 = c; Item4 = d; Item5 = e; Item6 = f; }
    }

    internal readonly struct Index
    {
        private readonly int _value;
        public Index(int value, bool fromEnd = false) { _value = fromEnd ? ~value : value; }
        public int GetOffset(int length) => _value < 0 ? length + _value + 1 : _value;
        public static implicit operator Index(int value) => new Index(value);
    }

    internal readonly struct Range
    {
        public Index Start { get; }
        public Index End { get; }
        public Range(Index start, Index end) { Start = start; End = end; }
        public static Range StartAt(Index start) => new Range(start, new Index(0, true));
        public static Range EndAt(Index end) => new Range(0, end);
    }

    internal static class MathF
    {
        public const float PI = 3.14159274f;
        public static float Sin(float v) => (float)Math.Sin(v);
        public static float Cos(float v) => (float)Math.Cos(v);
        public static float Tan(float v) => (float)Math.Tan(v);
        public static float Asin(float v) => (float)Math.Asin(v);
        public static float Acos(float v) => (float)Math.Acos(v);
        public static float Atan(float v) => (float)Math.Atan(v);
        public static float Atan2(float y, float x) => (float)Math.Atan2(y, x);
        public static float Sqrt(float v) => (float)Math.Sqrt(v);
        public static float Pow(float a, float b) => (float)Math.Pow(a, b);
        public static float Exp(float v) => (float)Math.Exp(v);
        public static float Abs(float v) => Math.Abs(v);
        public static float Floor(float v) => (float)Math.Floor(v);
        public static float Ceiling(float v) => (float)Math.Ceiling(v);
        public static float Round(float v) => (float)Math.Round(v);
        public static float Max(float a, float b) => Math.Max(a, b);
        public static float Min(float a, float b) => Math.Min(a, b);
    }
}

namespace Nexo
{
    /// <summary>Metodi comodi delle versioni nuove di .NET, scritti sopra quelli che Mono ha gia'.</summary>
    internal static class NetCompat
    {
        private static readonly DateTimeOffset Epoch = new DateTimeOffset(1970, 1, 1, 0, 0, 0, TimeSpan.Zero);
        private static readonly Random SharedRandom = new Random();
        private static readonly Task Done = Task.FromResult(0);

        extension(Math)
        {
            public static int Clamp(int v, int min, int max) => v < min ? min : v > max ? max : v;
            public static long Clamp(long v, long min, long max) => v < min ? min : v > max ? max : v;
            public static float Clamp(float v, float min, float max) => v < min ? min : v > max ? max : v;
            public static double Clamp(double v, double min, double max) => v < min ? min : v > max ? max : v;
        }

        extension(double) { public static bool IsFinite(double v) => !double.IsNaN(v) && !double.IsInfinity(v); }
        extension(float) { public static bool IsFinite(float v) => !float.IsNaN(v) && !float.IsInfinity(v); }
        extension(Task) { public static Task CompletedTask => Done; }
        extension(Random) { public static Random Shared => SharedRandom; }
        extension(DateTimeOffset at)
        {
            public long ToUnixTimeSeconds() => (at.UtcTicks - Epoch.UtcTicks) / TimeSpan.TicksPerSecond;
            public long ToUnixTimeMilliseconds() => (at.UtcTicks - Epoch.UtcTicks) / TimeSpan.TicksPerMillisecond;
        }
        extension(DateTimeOffset)
        {
            public static DateTimeOffset FromUnixTimeSeconds(long s) => Epoch.AddSeconds(s);
            public static DateTimeOffset FromUnixTimeMilliseconds(long ms) => Epoch.AddMilliseconds(ms);
        }
        extension(Array) { public static T[] Empty<T>() => new T[0]; }

        public static bool Remove<K, V>(this Dictionary<K, V> d, K key, out V value) { if (!d.TryGetValue(key, out value)) return false; d.Remove(key); return true; }
        public static bool TryAdd<K, V>(this Dictionary<K, V> d, K key, V value) { if (d.ContainsKey(key)) return false; d[key] = value; return true; }
        public static V GetValueOrDefault<K, V>(this Dictionary<K, V> d, K key) => d.TryGetValue(key, out var v) ? v : default;
        public static V GetValueOrDefault<K, V>(this Dictionary<K, V> d, K key, V fallback) => d.TryGetValue(key, out var v) ? v : fallback;
        public static void Deconstruct<K, V>(this KeyValuePair<K, V> p, out K key, out V value) { key = p.Key; value = p.Value; }
        public static HashSet<T> ToHashSet<T>(this IEnumerable<T> list) => new HashSet<T>(list);
        public static HashSet<T> ToHashSet<T>(this IEnumerable<T> list, IEqualityComparer<T> eq) => new HashSet<T>(list, eq);
        public static T MinBy<T, K>(this IEnumerable<T> list, Func<T, K> key) => list.OrderBy(key).FirstOrDefault();
        public static T MaxBy<T, K>(this IEnumerable<T> list, Func<T, K> key) => list.OrderByDescending(key).FirstOrDefault();
        public static bool Contains(this string s, string what, StringComparison how) => s.IndexOf(what, how) >= 0;
        public static bool Contains(this string s, char c) => s.IndexOf(c) >= 0;
        public static bool StartsWith(this string s, char c) => s.Length > 0 && s[0] == c;
        public static bool EndsWith(this string s, char c) => s.Length > 0 && s[s.Length - 1] == c;
        public static string[] Split(this string s, char c, StringSplitOptions o) => s.Split(new[] { c }, o);
        public static string[] Split(this string s, char c, int count) => s.Split(new[] { c }, count);
        public static string[] Split(this string s, string sep, StringSplitOptions o = StringSplitOptions.None) => s.Split(new[] { sep }, o);
        public static string Replace(this string s, string a, string b, StringComparison how) => how == StringComparison.Ordinal ? s.Replace(a, b) : throw new NotSupportedException();
    }
}
