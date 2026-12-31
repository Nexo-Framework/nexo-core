using System;
using System.Collections.Generic;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>
    /// Telecamere di script di questa risorsa. Chi accende la visuale con RenderScriptCams(true) deve sempre spegnerla lui, con RenderScriptCams(false):
    /// GTA tiene il conto per ogni risorsa. Se la si salta perche' intanto inquadra un altro, appena l'altro finisce resta un'immagine ferma,
    /// e nessun'altra risorsa puo' sbloccarla. Spegnere la propria richiesta non tocca la telecamera degli altri.
    /// </summary>
    internal static class CamEnd
    {
        /// <summary>Evento locale di nexo_visuali: chi non sta inquadrando niente toglie la sua richiesta.</summary>
        public const string Free = "nexo:visuale:libera";
        private static readonly HashSet<int> Live = new HashSet<int>();

        public static void Show(int cam, int easeMs)
        {
            Live.Add(cam);
            RenderScriptCams(true, easeMs > 0, easeMs, true, false);
        }

        /// <summary>Fine di una telecamera, anche se nel frattempo la visuale e' passata a un altro script.</summary>
        public static void Stop(int cam, int easeMs)
        {
            int rendering = GetRenderingCam();
            if (rendering != cam && rendering != -1) easeMs = 0; // inquadra un altro: niente passaggio morbido
            bool shown = Live.Remove(cam);
            Live.RemoveWhere(c => !DoesCamExist(c));
            if (shown && Live.Count == 0) RenderScriptCams(false, easeMs > 0, easeMs, true, false);
            After(cam, easeMs);
        }

        /// <summary>Distruggerla durante il passaggio blocca la visuale sull'ultimo fotogramma: si aspetta che finisca.</summary>
        public static async void After(int cam, int easeMs)
        {
            if (easeMs > 0) await BaseScript.Delay(easeMs + 50);
            if (DoesCamExist(cam)) DestroyCam(cam, false);
        }

        /// <summary>Una volta per risorsa, all'avvio. L'argomento "bloccata" = la visuale e' ferma davvero: si scrive nel registro chi aveva ancora una telecamera.</summary>
        public static void Listen(EventHandlerDictionary handlers)
        {
            On.Event(handlers, Free, a =>
            {
                if (GetRenderingCam() != -1) return;
                if (Live.Count > 0) Debug.WriteLine("[" + GetCurrentResourceName() + "] visuale: telecamera ancora accesa, la tolgo (" + a.Str(0) + ")");
                Live.Clear();
                RenderScriptCams(false, false, 0, true, false);
            });
        }
    }
}
