using System;
using System.Collections.Generic;
using System.Linq;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>
    /// Guardia, fase 1 (prevenzione): veicoli e oggetti creati dai client, e avvisi agli admin.
    /// ench_guard: 0 = spenta, 1 = avvisa soltanto (di fabbrica), 2 = blocca. Non espelle e non banna mai da sola.
    /// Le auto di NEXO le crea il server: qui non passano.
    /// </summary>
    public sealed partial class ServerMain
    {
        private readonly RateLimiter _created = new RateLimiter();
        private readonly Quiet _guardSaid = new Quiet();
        private readonly Dictionary<int, string> _badModels = new Dictionary<int, string>();
        private string _badModelsText;

        private void AddGuard()
        {
            OnServer.Local(EventHandlers, Ev.LGuard, a => Alarm(a.Int(0), a.Str(1), a.Str(2), a.Bool(3)));
            OnServer.Game(EventHandlers, "entityCreating", a => OnEntityCreating(a.Int(0)));
        }

        private void OnEntityCreating(int entity)
        {
            int mode = GuardRules.Mode(GetConvar("ench_guard", "1"));
            if (mode == GuardRules.Off || entity == 0 || GetEntityPopulationType(entity) != GuardRules.ScriptEntity) return;
            int owner = NetworkGetEntityOwner(entity);
            if (owner <= 0 || Perms.IsAdmin(owner)) return;

            string why = null;
            int limit = GetConvarInt("ench_guard_entities", 40);
            if (BadModels().TryGetValue(GetEntityModel(entity), out string model)) why = L.T("ha creato un modello vietato: {0}", model);
            else if (limit > 0 && !_created.Take(owner, limit / 10.0, limit, GetGameTimer())) why = L.T("crea troppi veicoli, oggetti o personaggi");
            if (why == null) return;
            if (mode == GuardRules.Block) CancelEvent();
            Alarm(owner, "creazione", why, mode == GuardRules.Block);
        }

        private Dictionary<int, string> BadModels()
        {
            string text = GetConvar("ench_guard_models", "");
            if (text == _badModelsText) return _badModels;
            _badModelsText = text;
            _badModels.Clear();
            foreach (string m in GuardRules.Models(text)) _badModels[GetHashKey(m)] = m;
            return _badModels;
        }

        /// <summary>Un avviso al minuto per giocatore e tipo: registro azioni, admin online e nexo:guard per gli altri script.</summary>
        private void Alarm(int id, string kind, string detail, bool blocked)
        {
            if (string.IsNullOrEmpty(kind) || !_guardSaid.Say(id + "|" + kind, GetGameTimer(), 60000)) return;
            string name = GetPlayerName(id.ToString()) ?? "?";
            string text = name + " (id " + id + ") " + detail + (blocked ? L.T(" [bloccato]") : L.T(" [solo avviso]"));
            AddAction(_sessions.TryGetValue(id, out var s) && !string.IsNullOrEmpty(s.Cid) ? s.Cid : name, "guardia:" + kind, text);
            foreach (var o in _sessions.Values.Where(o => o.Slot >= 0).ToArray())
                if (Perms.IsAdmin(o.Id)) Ui.Notify(Players[o.Id], "warn", L.T("Guardia: {0}", text));
            TriggerEvent("nexo:guard", id, kind, detail, blocked);
        }
    }
}
