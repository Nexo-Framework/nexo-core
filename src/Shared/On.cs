using System;
using CitizenFX.Core;

namespace Nexo
{
    /// <summary>Argomenti di un evento, letti senza mai lanciare eccezioni: un valore del tipo sbagliato diventa 0 o null.</summary>
    internal sealed class Args
    {
        private readonly object[] _a;
        private readonly int _skip;
        public Args(object[] a, int skip) { _a = a ?? new object[0]; _skip = skip; }

        public Args Next() => new Args(_a, _skip + 1);
        private object At(int i) => i + _skip < _a.Length ? _a[i + _skip] : null;
        public object Raw(int i) => At(i);
        public string Str(int i) => At(i) as string;
        public bool Bool(int i) => At(i) is bool b && b;
        public float Float(int i)
        {
            try { return Convert.ToSingle(At(i), System.Globalization.CultureInfo.InvariantCulture); }
            catch (Exception) { return 0f; }
        }
        public int Int(int i)
        {
            long v = Conv.Long(At(i));
            return v > int.MaxValue || v < int.MinValue ? 0 : (int)v;
        }
        /// <summary>Hash a 32 bit: puo' arrivare con o senza segno.</summary>
        public int Hash(int i) => unchecked((int)Conv.Long(At(i)));
    }

    /// <summary>
    /// Unico modo di registrare eventi in questo progetto.
    /// Il runtime C# di Legacy CANCELLA per sempre un gestore appena lancia un'eccezione, anche solo perche' un client
    /// ha mandato un argomento del tipo sbagliato: basterebbe un messaggio storto per bloccare il server a tutti.
    /// Qui ogni gestore accetta qualsiasi argomento e non lancia mai.
    /// </summary>
    internal static class On
    {
        private delegate void Raw(object[] args);

        public static void Event(EventHandlerDictionary eh, string name, Action<Args> run)
            => eh[name] += new Raw(new Handler { Name = name, Run = run }.Invoke);

        private sealed class Handler
        {
            public string Name;
            public Action<Args> Run;
            public void Invoke(params object[] args) => Try(Name, () => Run(new Args(args, 0)));
        }

        public static void Try(string name, Action a)
        {
            try { a(); }
            catch (Exception ex) { Debug.WriteLine(L.T("[nexo] errore in {0}: {1}", name, ex)); }
        }
    }
}
