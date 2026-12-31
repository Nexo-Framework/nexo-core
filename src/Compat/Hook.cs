using System.Globalization;
using CitizenFX.Core;

namespace Nexo
{
    /// <summary>
    /// Collega un metodo con argomenti normali passando da On/OnServer: un argomento storto diventa 0 o null e un errore non cancella il gestore.
    /// </summary>
    internal static class Hook
    {
        public static void Event(EventHandlerDictionary eh, string name, Delegate run)
            => On.Event(eh, name, a => run.DynamicInvoke(Fit(run, 0, a)));

        public static object[] Fit(Delegate run, int skip, Args a)
        {
            var p = run.Method.GetParameters();
            var v = new object[p.Length];
            for (int i = skip; i < p.Length; i++) v[i] = Fit(a.Raw(i - skip), p[i].ParameterType);
            return v;
        }

        private static object Fit(object v, Type t)
        {
            if (t == typeof(string)) return v as string;
            if (t == typeof(bool)) return v is bool b && b;
            if (t == typeof(object)) return v;
            if (v != null && t.IsInstanceOfType(v)) return v;
            if (!t.IsValueType) return null;
            try { return Convert.ChangeType(v, t, CultureInfo.InvariantCulture); }
            catch (Exception) { return Activator.CreateInstance(t); }
        }
    }
}
