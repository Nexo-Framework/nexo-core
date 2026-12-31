using System;
using System.Linq;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>
    /// Tachimetro scelto dalla guida F1 (ench_nui, modulo "tachimetri") e posto salvato in passato per ognuno. Ora si spostano da F7: quel posto si aggiunge (DashPage).
    /// Quello di Nexo lo disegna ench_nui: riceve il suo posto con il messaggio "dials".
    /// </summary>
    public sealed partial class DriftClient
    {
        private const string KvpPlace = "drift_posto_";
        private readonly string[] _places = Dials.Select(d => DialPlace.Clean(GetResourceKvpString(KvpPlace + d))).ToArray();
        private int _editing = -1;

        private void AddDials()
        {
            On.Event(EventHandlers, "ench_nui:client:mod:tachimetri", a => OnDials(a.Str(0) ?? "", a.Str(1) ?? ""));
            On.Event(EventHandlers, "ench_nui:client:ready", a => { SendDials(); PushGears(); });
            On.Event(EventHandlers, "ench_nui:client:menu", a => { if (a.Str(0) != "hud") Edit(-1); });
            SendDials(); // se ench_nui e' gia' pronta non ripete "ready"
        }

        /// <summary>Testo: il nome del tachimetro.</summary>
        private void OnDials(string what, string text)
        {
            int i = Array.IndexOf(Dials, text);
            switch (what)
            {
                case "leggi": SendDials(); return;
                case "sposta": Edit(i); return; // vuoto = finito
            }
            if (i < 0) return;
            switch (what)
            {
                case "scegli":
                    _dial = i;
                    SetResourceKvpInt(KvpDial, i);
                    if (_editing >= 0) Edit(i);
                    SendDials();
                    break;
                case "azzera":
                    _places[i] = "";
                    DeleteResourceKvp(KvpPlace + Dials[i]);
                    if (_editing == i) ShowEdit();
                    SendDials();
                    break;
            }
        }

        private void Edit(int dial)
        {
            if (dial == _editing) return;
            _editing = dial;
            ShowEdit();
        }

        /// <summary>Mentre si sposta la pagina mostra il tachimetro con valori finti, anche a piedi.</summary>
        private void ShowEdit() => SendNuiMessage(Json.Obj("action", "posto", "edit", _editing >= 0, "style", _editing < 0 ? "" : Dials[_editing],
            "place", _editing < 0 ? new Json.Raw("null") : DialPlace.ToJson(_places[_editing])));

        private void SendDials() => TriggerEvent(Ev.CPush, Json.Obj("action", "dials", "style", Dials[_dial],
            "places", new Json.Raw("{" + string.Join(",", Dials.Select((d, i) => "\"" + d + "\":" + DialPlace.ToJson(_places[i]).Text)) + "}")));
    }
}
