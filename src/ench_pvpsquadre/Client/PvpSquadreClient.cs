using System;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>PvP Squadre: il client inoltra lo stato alla NUI e le scelte del menu F6 al server.</summary>
    public sealed class PvpSquadreClient : BaseScript
    {
        private readonly PvpKit _kit = new PvpKit();
        private bool _on;

        public PvpSquadreClient()
        {
            string mode = GetStateBagValue("player:" + GetPlayerServerId(PlayerId()), Ev.BagMode) as object as string;
            _on = mode == PvpSquadreNames.Mode;
            if (_on) TriggerServerEvent(PvpSquadreNames.ServerAction, "sync");

            On.Event(EventHandlers, Ev.CMode, a =>
            {
                bool on = a.Str(0) == PvpSquadreNames.Mode;
                if (on == _on) return;
                _on = on;
                if (!on) _kit.Set(-1);
                if (on) TriggerServerEvent(PvpSquadreNames.ServerAction, "sync");
            });
            On.Event(EventHandlers, PvpSquadreNames.ClientState, a =>
            {
                string json = a.Str(0) ?? "";
                if (json.Length == 0) return;
                try { TriggerEvent(Ev.CPush, json); }
                catch (Exception ex) { Debug.WriteLine("[ench_pvpsquadre] stato: " + ex.Message); }
            });
            On.Event(EventHandlers, PvpSquadreNames.LocalAction, a =>
            {
                string action = a.Str(0) ?? "";
                if (!_on || _kit.Handle(action)) return;
                if (action.Length > 0 && action.Length <= 160) TriggerServerEvent(PvpSquadreNames.ServerAction, action);
            });
            On.Event(EventHandlers, PvpSquadreNames.ClientKit, a => { if (_on) _kit.Set(a.Int(0)); });
            On.Event(EventHandlers, "onClientResourceStop", a => { if (a.Str(0) == GetCurrentResourceName()) _kit.Set(-1); });
            Tick += async () => { _kit.Keep(); await Delay(1000); };
            On.Event(EventHandlers, "ench_nui:client:ready", a => { if (_on) TriggerServerEvent(PvpSquadreNames.ServerAction, "sync"); });
        }
    }
}
