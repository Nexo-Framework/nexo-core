// Lettore e scrittore JSON con gli stessi nomi di System.Text.Json (che su Mono di Legacy non gira): solo cio' che usano le risorse portate da ENCH 2.
using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Text;

namespace System.Text.Json.Serialization
{
    internal enum JsonIgnoreCondition { Never, Always, WhenWritingDefault, WhenWritingNull }
    [Flags] internal enum JsonNumberHandling { Strict = 0, AllowReadingFromString = 1 }
    [AttributeUsage(AttributeTargets.Property)] internal sealed class JsonPropertyNameAttribute : Attribute { public string Name { get; } public JsonPropertyNameAttribute(string name) { Name = name; } }
    [AttributeUsage(AttributeTargets.Property)] internal sealed class JsonIgnoreAttribute : Attribute { public JsonIgnoreCondition Condition { get; set; } = JsonIgnoreCondition.Always; }
}

namespace System.Text.Json
{
    using Serialization;

    internal sealed class JsonException : Exception { public JsonException(string message) : base(message) { } }
    internal sealed class JsonNamingPolicy { public static readonly JsonNamingPolicy CamelCase = new JsonNamingPolicy(); }
    internal enum JsonCommentHandling { Disallow, Skip, Allow }

    internal sealed class JsonSerializerOptions
    {
        public JsonNamingPolicy PropertyNamingPolicy { get; set; }
        /// <summary>Qui i nomi si confrontano sempre senza maiuscole.</summary>
        public bool PropertyNameCaseInsensitive { get; set; }
        public JsonCommentHandling ReadCommentHandling { get; set; }
        public bool AllowTrailingCommas { get; set; }
        public bool WriteIndented { get; set; }
        public JsonIgnoreCondition DefaultIgnoreCondition { get; set; }
        public JsonNumberHandling NumberHandling { get; set; }
    }

    internal static class JsonSerializer
    {
        public static string Serialize<T>(T value, JsonSerializerOptions options = null)
        {
            var sb = new StringBuilder(256);
            Write(sb, value, options ?? new JsonSerializerOptions(), 0);
            return sb.ToString();
        }

        public static T Deserialize<T>(string json, JsonSerializerOptions options = null)
        {
            try { return (T)To(new Reader(json).Document(), typeof(T)); }
            catch (JsonException) { throw; }
            catch (Exception ex) { throw new JsonException(ex.Message); }
        }

        /// <summary>Oggetti come Dictionary, elenchi come List, numeri come double o long.</summary>
        public static object Tree(string json) => new Reader(json).Document();

        // ------------------------------------------------------------------ scrittura
        private static void Write(StringBuilder sb, object v, JsonSerializerOptions o, int depth)
        {
            if (depth > 32) throw new JsonException("troppi livelli");
            switch (v)
            {
                case null: sb.Append("null"); return;
                case string s: Quote(sb, s); return;
                case char c: Quote(sb, c.ToString()); return;
                case bool b: sb.Append(b ? "true" : "false"); return;
                case Enum e: sb.Append(Convert.ToInt64(e, CultureInfo.InvariantCulture)); return;
                case double d: sb.Append(double.IsNaN(d) || double.IsInfinity(d) ? "0" : d.ToString("R", CultureInfo.InvariantCulture)); return;
                case float f: sb.Append(float.IsNaN(f) || float.IsInfinity(f) ? "0" : f.ToString("R", CultureInfo.InvariantCulture)); return;
            }
            if (v.GetType().IsPrimitive || v is decimal) { sb.Append(((IFormattable)v).ToString(null, CultureInfo.InvariantCulture)); return; }
            if (v is IDictionary map)
            {
                sb.Append('{');
                bool any = false;
                foreach (DictionaryEntry p in map)
                {
                    if (any) sb.Append(',');
                    any = true;
                    Quote(sb, Convert.ToString(p.Key, CultureInfo.InvariantCulture));
                    sb.Append(':');
                    Write(sb, p.Value, o, depth + 1);
                }
                sb.Append('}');
                return;
            }
            if (v is IEnumerable list)
            {
                sb.Append('[');
                bool any = false;
                foreach (object item in list) { if (any) sb.Append(','); any = true; Write(sb, item, o, depth + 1); }
                sb.Append(']');
                return;
            }
            sb.Append('{');
            bool some = false;
            foreach (var p in Shape.Of(v.GetType()).Props)
            {
                if (!p.Info.CanRead) continue;
                object value = p.Info.GetValue(v, null);
                if (value == null && (o.DefaultIgnoreCondition == JsonIgnoreCondition.WhenWritingNull || p.SkipNull)) continue;
                if (some) sb.Append(',');
                some = true;
                Quote(sb, p.Fixed ? p.Name : o.PropertyNamingPolicy == null ? p.Name : char.ToLowerInvariant(p.Name[0]) + p.Name.Substring(1));
                sb.Append(':');
                Write(sb, value, o, depth + 1);
            }
            sb.Append('}');
        }

        private static void Quote(StringBuilder sb, string s)
        {
            sb.Append('"');
            foreach (char c in s)
            {
                if (c == '"' || c == '\\') sb.Append('\\').Append(c);
                else if (c == '\n') sb.Append("\\n");
                else if (c < ' ' || c == '\u2028' || c == '\u2029') sb.Append("\\u").Append(((int)c).ToString("x4"));
                else sb.Append(c);
            }
            sb.Append('"');
        }

        // ------------------------------------------------------------------ forma dei tipi
        private sealed class Prop { public PropertyInfo Info; public string Name; public bool Fixed, SkipNull; }

        private sealed class Shape
        {
            private static readonly Dictionary<Type, Shape> Known = new Dictionary<Type, Shape>();
            public readonly List<Prop> Props = new List<Prop>();
            public readonly Dictionary<string, Prop> ByName = new Dictionary<string, Prop>(StringComparer.OrdinalIgnoreCase);
            public ConstructorInfo Build;
            public ParameterInfo[] Args;

            public static Shape Of(Type t)
            {
                if (Known.TryGetValue(t, out var s)) return s;
                s = new Shape();
                foreach (var p in t.GetProperties(BindingFlags.Public | BindingFlags.Instance))
                {
                    if (p.GetIndexParameters().Length > 0) continue;
                    var ignore = (JsonIgnoreAttribute)Attribute.GetCustomAttribute(p, typeof(JsonIgnoreAttribute));
                    if (ignore != null && ignore.Condition == JsonIgnoreCondition.Always) continue;
                    var name = (JsonPropertyNameAttribute)Attribute.GetCustomAttribute(p, typeof(JsonPropertyNameAttribute));
                    var prop = new Prop { Info = p, Name = name != null ? name.Name : p.Name, Fixed = name != null, SkipNull = ignore != null };
                    s.Props.Add(prop);
                    s.ByName[prop.Name] = prop;
                }
                // Senza costruttore vuoto (record posizionali) si usa quello con piu' parametri.
                foreach (var c in t.GetConstructors(BindingFlags.Public | BindingFlags.Instance))
                {
                    var args = c.GetParameters();
                    if (args.Length == 1 && args[0].ParameterType == t) continue;
                    if (s.Build == null || args.Length == 0 || (s.Args.Length > 0 && args.Length > s.Args.Length)) { s.Build = c; s.Args = args; }
                    if (args.Length == 0) break;
                }
                Known[t] = s;
                return s;
            }
        }

        // ------------------------------------------------------------------ lettura
        private static object To(object v, Type t)
        {
            Type inner = Nullable.GetUnderlyingType(t);
            if (inner != null) return v == null ? null : To(v, inner);
            if (v == null) return t.IsValueType ? throw new JsonException("null non ammesso") : null;
            if (t == typeof(object)) return v;
            if (t == typeof(string)) return v as string ?? throw new JsonException("serve un testo");
            if (t == typeof(bool)) return v is bool b ? b : throw new JsonException("serve vero o falso");
            if (t.IsEnum) return Enum.Parse(t, Convert.ToString(v, CultureInfo.InvariantCulture), true); // Enum.ToObject e' vietata nel client FiveM: bloccava tutta la lettura
            if (t.IsPrimitive || t == typeof(decimal))
            {
                if (v is string || v is bool) throw new JsonException("serve un numero");
                return Convert.ChangeType(v, t, CultureInfo.InvariantCulture);
            }
            if (v is List<object> list)
            {
                Type item = t.IsArray ? t.GetElementType() : t.IsGenericType ? t.GetGenericArguments()[0] : throw new JsonException("elenco inatteso");
                if (t.IsArray)
                {
                    var a = Array.CreateInstance(item, list.Count);
                    for (int i = 0; i < list.Count; i++) a.SetValue(To(list[i], item), i);
                    return a;
                }
                if (t.GetGenericTypeDefinition() == typeof(HashSet<>))
                {
                    object set = Activator.CreateInstance(t);
                    var add = t.GetMethod("Add");
                    foreach (object x in list) add.Invoke(set, new[] { To(x, item) });
                    return set;
                }
                var made = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(item));
                foreach (object x in list) made.Add(To(x, item));
                return made;
            }
            if (!(v is Dictionary<string, object> map)) throw new JsonException("tipo inatteso per " + t.Name);
            if (t.IsGenericType && typeof(IDictionary).IsAssignableFrom(t))
            {
                var g = t.GetGenericArguments();
                var d = (IDictionary)Activator.CreateInstance(t);
                foreach (var p in map) d[Convert.ChangeType(p.Key, g[0], CultureInfo.InvariantCulture)] = To(p.Value, g[1]);
                return d;
            }
            var shape = Shape.Of(t);
            object o;
            var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (shape.Build == null) o = Activator.CreateInstance(t);
            else
            {
                var values = new object[shape.Args.Length];
                for (int i = 0; i < values.Length; i++)
                {
                    var a = shape.Args[i];
                    used.Add(a.Name);
                    values[i] = Find(map, a.Name, out object raw) ? To(raw, a.ParameterType)
                        : a.IsOptional ? a.DefaultValue : a.ParameterType.IsValueType ? Activator.CreateInstance(a.ParameterType) : null;
                }
                o = shape.Build.Invoke(values);
            }
            foreach (var p in map)
                if (!used.Contains(p.Key) && shape.ByName.TryGetValue(p.Key, out var prop) && prop.Info.CanWrite) prop.Info.SetValue(o, To(p.Value, prop.Info.PropertyType), null);
            return o;
        }

        private static bool Find(Dictionary<string, object> map, string name, out object value)
        {
            foreach (var p in map) if (string.Equals(p.Key, name, StringComparison.OrdinalIgnoreCase)) { value = p.Value; return true; }
            value = null;
            return false;
        }

        private sealed class Reader
        {
            private readonly string _s;
            private int _i;
            public Reader(string s) { _s = s ?? throw new JsonException("testo vuoto"); if (_s.Length > 0 && _s[0] == '\uFEFF') _i = 1; }

            public object Document() { object v = Value(0); Space(); if (_i < _s.Length) throw Bad(); return v; }

            private JsonException Bad() => new JsonException("JSON non valido alla posizione " + _i);

            private void Space()
            {
                while (_i < _s.Length)
                {
                    char c = _s[_i];
                    if (char.IsWhiteSpace(c)) _i++;
                    else if (c == '/' && _i + 1 < _s.Length && _s[_i + 1] == '/') { while (_i < _s.Length && _s[_i] != '\n') _i++; }
                    else if (c == '/' && _i + 1 < _s.Length && _s[_i + 1] == '*') { int e = _s.IndexOf("*/", _i + 2, StringComparison.Ordinal); if (e < 0) throw Bad(); _i = e + 2; }
                    else return;
                }
            }

            private char Peek() { Space(); return _i < _s.Length ? _s[_i] : throw Bad(); }

            private object Value(int depth)
            {
                if (depth > 64) throw Bad();
                char c = Peek();
                if (c == '"') return Text();
                if (c == '{')
                {
                    var map = new Dictionary<string, object>();
                    _i++;
                    while (Peek() != '}')
                    {
                        string key = Peek() == '"' ? Text() : throw Bad();
                        if (Peek() != ':') throw Bad();
                        _i++;
                        map[key] = Value(depth + 1);
                        if (Peek() == ',') _i++;
                        else if (Peek() != '}') throw Bad();
                    }
                    _i++;
                    return map;
                }
                if (c == '[')
                {
                    var list = new List<object>();
                    _i++;
                    while (Peek() != ']')
                    {
                        list.Add(Value(depth + 1));
                        if (Peek() == ',') _i++;
                        else if (Peek() != ']') throw Bad();
                    }
                    _i++;
                    return list;
                }
                if (Word("true")) return true;
                if (Word("false")) return false;
                if (Word("null")) return null;
                int from = _i;
                while (_i < _s.Length && "+-.eE0123456789".IndexOf(_s[_i]) >= 0) _i++;
                string n = _s.Substring(from, _i - from);
                if (long.TryParse(n, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long l)) return l;
                if (double.TryParse(n, NumberStyles.Float, CultureInfo.InvariantCulture, out double d)) return d;
                throw Bad();
            }

            private bool Word(string w)
            {
                if (string.CompareOrdinal(_s, _i, w, 0, w.Length) != 0) return false;
                _i += w.Length;
                return true;
            }

            private string Text()
            {
                var sb = new StringBuilder();
                for (_i++; _i < _s.Length; _i++)
                {
                    char c = _s[_i];
                    if (c == '"') { _i++; return sb.ToString(); }
                    if (c != '\\') { sb.Append(c); continue; }
                    if (++_i >= _s.Length) throw Bad();
                    c = _s[_i];
                    if (c == 'u')
                    {
                        if (_i + 4 >= _s.Length || !int.TryParse(_s.Substring(_i + 1, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int code)) throw Bad();
                        sb.Append((char)code);
                        _i += 4;
                    }
                    else sb.Append(c == 'n' ? '\n' : c == 't' ? '\t' : c == 'r' ? '\r' : c == 'b' ? '\b' : c == 'f' ? '\f' : c);
                }
                throw Bad();
            }
        }
    }
}
