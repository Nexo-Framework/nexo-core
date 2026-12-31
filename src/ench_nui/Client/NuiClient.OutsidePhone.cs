using System;
using System.Collections.Generic;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>
    /// Telefono di un altro script al posto del nostro, solo in Full RP e Semi RP. Lo script (o chi lo collega) manda questi avvisi locali:
    /// ench_nui:client:phoneOutside (bool) = c'è e può aprirsi; ench_nui:client:phoneOutsideOpen (bool) = è aperto adesso.
    /// Noi mandiamo ench_nui:client:phoneKey quando va aperto o chiuso. Le app di NEXO (Lavori, Polizia, Fatture...) restano su F9.
    /// </summary>
    public partial class NuiClient
    {
        private bool _outsidePhone, _outsideOpen;

        private bool UseOutside => PhoneKeyRules.UseOutside(_outsidePhone, _mode);

        private void AddOutsidePhone()
        {
            On.Event(EventHandlers, "ench_nui:client:phoneOutside", a => { _outsidePhone = a.Bool(0); if (!_outsidePhone) _outsideOpen = false; });
            On.Event(EventHandlers, "ench_nui:client:phoneOutsideOpen", a => _outsideOpen = _outsidePhone && a.Bool(0));
            // Non passa da Key: lo stesso tasto deve anche chiuderlo.
            RegisterCommand("ench_telefono", new Action<int, List<object>, string>((s, a, r) => PhoneKey()), false);
            RegisterKeyMapping("ench_telefono", L.T("NEXO: telefono"), "keyboard", "F3");
            Key("ench_servizi", L.T("NEXO: app di NEXO, se nell'RP c'è un altro telefono"), "F9", () => { if (UseOutside) Toggle("phone"); });
        }

        private void PhoneKey()
        {
            switch (PhoneKeyRules.Press(_outsidePhone, _outsideOpen, _mode, _menu, _spawned))
            {
                case PhoneStep.Close: SetMenu(null); break;
                case PhoneStep.Own: OpenPhone(); break;
                case PhoneStep.Outside: if (_outsideOpen) TriggerEvent("ench_nui:client:phoneKey"); else OpenPhone(); break;
            }
        }

        private void OpenPhone()
        {
            if (!UseOutside) { SetMenu("phone"); return; }
            SetMenu(null); // l'inventario, se il telefono è stato usato da lì
            TriggerEvent("ench_nui:client:phoneKey");
        }
    }
}
