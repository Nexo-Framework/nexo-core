using System;
using CitizenFX.Core;

namespace Nexo
{
    internal static class OnServer
    {
        private delegate void Raw(Player src, object[] args);

        /// <summary>Evento inviato da un client. Ignorato se non arriva da un giocatore.</summary>
        public static void Net(EventHandlerDictionary eh, string name, Action<Player, int, Args> run)
            => eh[name] += new Raw(new Handler { Name = name, Run = run }.Invoke);

        /// <summary>Evento interno tra risorse: ignorato senza il token giusto (che viene tolto dagli argomenti).</summary>
        public static void Local(EventHandlerDictionary eh, string name, Action<Args> run)
            => On.Event(eh, name, a => { if (Token.Ok(a.Str(0))) run(a.Next()); });

        /// <summary>Evento creato dal gioco sul server (per esempio weaponDamageEvent): se lo manda un client si scarta.</summary>
        public static void Game(EventHandlerDictionary eh, string name, Action<Args> run)
            => eh[name] += new Raw(new Handler { Name = name, Run = (p, id, a) => run(a), FromGame = true }.Invoke);

        private sealed class Handler
        {
            public string Name;
            public Action<Player, int, Args> Run;
            public bool FromGame;
            public void Invoke([FromSource] Player src, params object[] args)
            {
                if (FromGame) { if (src is null) On.Try(Name, () => Run(null, 0, new Args(args, 0))); return; }
                if (src is null || !int.TryParse(src.Handle, out int id) || id <= 0) return;
                // I nomi con ":" sono i nostri messaggi; quelli di FiveM (playerDropped, playerConnecting) non si scartano mai.
                bool pass = true;
                if (Name.IndexOf(':') >= 0) On.Try("guardia", () => pass = Flood.Pass(id, Name));
                if (pass) On.Try(Name, () => Run(src, id, new Args(args, 0)));
            }
        }
    }
}
