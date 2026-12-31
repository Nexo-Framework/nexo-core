using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>
    /// Opzioni vere di GTA (grafica, schermo, visuale, volumi, voce, gamepad, mouse) disegnate dalla nostra pagina. Uno script non ha il permesso di
    /// cambiarle, il menu di GTA si': resta aperto ma non disegnato, e quattro funzioni nostre nel suo file (nexo_gta_menu, src/gta_menu/crea.py)
    /// leggono le righe e le cambiano come farebbe un clic. Nessun tasto simulato, tranne "Applica" della grafica, che GTA accetta solo da tasto.
    /// Le conferme di GTA (tenere la risoluzione, valori predefiniti) e i tasti del gioco si vedono nel suo menu; chiuso quello si torna al nostro.
    /// </summary>
    public sealed partial class NuiClient
    {
        private const string GtaResource = "nexo_gta_menu";
        private const int GtaOpenMs = 6000, GtaPageMs = 2500, GtaAnswerMs = 600, GtaAgainMs = 1500, GtaAfterSetMs = 150, GtaAtOnce = 6, GtaMaxRows = 80;
        private const int GtaPressMs = 1500, GtaQuietMs = 900, ControlApply = 203; // INPUT_FRONTEND_X
        private static readonly int[] GtaKeys = { 187, 188, 189, 190, 199, 200, 201, 202, 203, 204, 205, 206, 207, 208 };
        // Pagina -> id di GTA. "advanced" non ha un numero noto: è la voce subito dopo la grafica.
        private static readonly Dictionary<string, int> GtaPages = new Dictionary<string, int>
        {
            { "video", 1138 }, { "advanced", 1138 }, { "display", 1023 }, { "camera", 1136 }, { "audio", 1022 }, { "voice", 1139 }, { "controls", 1024 }, { "mouse", 1140 }, { "keymap", 0 }, { "native", 0 }
        };

        private string _gtaPage, _gtaSent;
        private List<GtaRow> _gtaRows = new List<GtaRow>();
        private bool _gtaFailed, _gtaStopped, _gtaDirty, _gtaVisible, _gtaMine;
        private int _gtaRun, _gtaState = -1, _gtaReadAt;

        private bool GtaStarted => !_gtaStopped && GetResourceState(GtaResource) == "started";

        /// <summary>Il menu di GTA è aperto sotto al nostro, senza essere disegnato: per il resto dell'interfaccia comanda il nostro.</summary>
        private bool GtaHidden => _gtaMine && !_gtaVisible;

        private void AddGtaPages()
        {
            Callback("gtaPage", (data, cb) =>
            {
                cb(Ok());
                string page = Text(data, "page");
                if (_menu != "pause" || _gtaVisible) return;
                if (page.Length == 0) { CloseGta(); return; }
                if (!GtaPages.ContainsKey(page) ) return;
                if (page == _gtaPage) { _gtaSent = null; _gtaReadAt = GetGameTimer(); return; } // gia' aperta: si rimandano le righe
                if (!GtaStarted) { SendSettings(); return; }
                if (page == "keymap") ShowGta(null, null, "FE_MENU_VERSION_LANDING_KEYMAPPING_MENU");
                else if (page == "native") ShowGta(null, null, "FE_MENU_VERSION_SP_PAUSE"); // il menu di GTA intero, com'e' in storia
                else RunGta(page);
            });
            Callback("gtaRetry", (data, cb) => { cb(Ok()); _gtaFailed = false; SendSettings(); });
            Callback("gtaSet", (data, cb) =>
            {
                cb(Ok());
                GtaRow row = GtaRowOf(data);
                int value = (int)Conv.Long(data.TryGetValue("value", out var v) ? v : null);
                if (row == null || row.Kind == "press" || value < 0 || value > row.Max || value == row.Value) return;
                row.Value = value;
                GtaDo("NEXO_SET", row.Slot, value);
                _gtaReadAt = GetGameTimer() + GtaAfterSetMs;
            });
            Callback("gtaPress", (data, cb) =>
            {
                cb(Ok());
                GtaRow row = GtaRowOf(data);
                if (row != null && row.Kind == "press") ShowGta(() => GtaDo("NEXO_PRESS", row.Slot), () => true);
            });
            Callback("gtaApply", (data, cb) =>
            {
                cb(Ok());
                if (_menu == "pause" && GtaHidden && _gtaDirty) ShowGta(null, () => !GtaChanged());
            });
            // Acceso o spento mentre si gioca: la pagina deve sapere quale pulsante mostrare.
            On.Event(EventHandlers, "onClientResourceStart", a => { if (a.Str(0) == GtaResource) { _gtaFailed = _gtaStopped = false; SendSettings(); } });
            On.Event(EventHandlers, "onClientResourceStop", a =>
            {
                if (a.Str(0) == GetCurrentResourceName()) CloseGta();
                if (a.Str(0) != GtaResource) return;
                _gtaStopped = true;
                CloseGta();
                SendSettings();
            });
        }

        private GtaRow GtaRowOf(IDictionary<string, object> data)
        {
            int slot = (int)Conv.Long(data.TryGetValue("slot", out var s) ? s : null);
            return _menu == "pause" && GtaHidden && _gtaPage != null ? _gtaRows.FirstOrDefault(r => r.Slot == slot && r.Enabled) : null;
        }

        private static async Task GtaClosed()
        {
            for (int i = 0; i < 60 && IsPauseMenuActive(); i++) await Delay(50);
        }

        private static bool GtaChanged() => PauseMenuIsContextActive((uint)GetHashKey("GFX_Dirty"));

        /// <summary>Ogni fotogramma, da PauseTick. true = il menu di GTA è aperto da noi: ESC e P non aprono la pausa.</summary>
        private bool GtaPageTick()
        {
            if (!_gtaMine) return false;
            if (_gtaVisible) return true;
            if (_menu != "pause" || IsEntityDead(PlayerPedId())) { CloseGta(); return false; }
            SuppressFrontendRenderingThisFrame();
            foreach (int key in GtaKeys) DisableControlAction(2, key, true);
            DisableControlAction(0, ControlPause, true);
            DisableControlAction(0, ControlPauseAlt, true);
            if (IsWarningMessageActive()) ShowGta(null, () => true); // GTA chiede una conferma: si deve vedere e rispondere
            return true;
        }

        private void CloseGta()
        {
            _gtaRun++;
            _gtaPage = _gtaSent = null;
            _gtaState = -1;
            _gtaRows.Clear();
            _gtaVisible = _gtaDirty = false;
            if (!_gtaMine) return;
            _gtaMine = false;
            _pauseWait = true; // lo stesso ESC non deve anche riaprire la pausa
            _closedAt = GetGameTimer();
            if (IsPauseMenuActive()) SetFrontendActive(false);
        }

        // ================================================================== righe
        private async void RunGta(string page)
        {
            int run = ++_gtaRun;
            _gtaPage = page;
            _gtaSent = null;
            _gtaRows.Clear();
            _gtaDirty = false;
            string why;
            try { why = await ReadGta(page, run); }
            catch (Exception ex) { why = ex.Message; }
            if (why == null || run != _gtaRun) return;
            CitizenFX.Core.Debug.WriteLine("[ench_nui] opzioni di GTA, pagina " + page + ": " + why);
            CloseGta();
            _gtaFailed = true;
            SendSettings();
        }

        /// <summary>Resta in ascolto finché la pagina è aperta. null = chiusa da chi l'ha aperta, altrimenti il motivo per cui non funziona.</summary>
        private async Task<string> ReadGta(string page, int run)
        {
            int end = GetGameTimer() + GtaOpenMs;
            // Il menu di prima si sta ancora chiudendo.
            while (!_gtaMine && IsPauseMenuActive() && GetGameTimer() < end) { await Delay(50); if (run != _gtaRun) return null; }
            if (!_gtaMine)
            {
                _gtaMine = true;
                ActivateFrontendMenu((uint)GetHashKey("FE_MENU_VERSION_LANDING_MENU"), false, -1);
            }
            int count = 0, state = -1;
            while (!(IsPauseMenuActive() && GtaRows.Info(await GtaLine(0, -1, 0), out count, out state)))
            {
                if (run != _gtaRun) return null;
                if (GetGameTimer() > end) return IsPauseMenuActive() ? "il menu di GTA non risponde" : "il menu di GTA non si apre";
                await Delay(50);
            }
            List<GtaRow> menu = await GtaColumn(0, count, run);
            if (run != _gtaRun) return null;
            int at = menu.FindIndex(r => r.Menu == GtaPages[page]);
            if (at >= 0 && page == "advanced") at++;
            if (at < 0 || at >= menu.Count) return "voce non trovata tra " + string.Join(", ", menu.Select(r => r.Menu + " " + r.Label));

            GtaRow entry = menu[at];
            GtaDo("NEXO_GO", entry.Slot);
            end = GetGameTimer() + GtaPageMs;
            for (; ; )
            {
                await Delay(100);
                if (run != _gtaRun) return null;
                if (GtaRows.Info(await GtaLine(1, -1, 0), out count, out state) && state == entry.Menu) break;
                if (GetGameTimer() > end) return "pagina " + entry.Menu + " non aperta, resta " + state + " con " + count + " righe";
            }
            _gtaState = state;
            await Delay(100); // le righe arrivano in due o tre fotogrammi

            int silent = 0;
            while (run == _gtaRun)
            {
                if (!IsPauseMenuActive()) return "il menu di GTA si e' chiuso da solo";
                bool alive = GtaRows.Info(await GtaLine(1, -1, 0), out count, out state);
                if (run != _gtaRun) return null;
                if (alive && state != _gtaState) { GtaDo("NEXO_GO", entry.Slot); await Delay(200); continue; }
                silent = alive ? 0 : silent + 1;
                if (silent > 5) return "righe perse";
                if (alive)
                {
                    int from = GetGameTimer();
                    var rows = await GtaColumn(1, count, run);
                    if (run != _gtaRun) return null;
                    // Una modifica fatta durante la lettura vale di piu' di quello che si e' letto.
                    if (rows.Count > 0 && _gtaReadAt <= from)
                    {
                        if (_gtaRows.Count == 0) LogGrey(page, rows);
                        _gtaRows = rows;
                        SendGta(page);
                    }
                }
                int next = GetGameTimer() + GtaAgainMs;
                while (run == _gtaRun && GetGameTimer() < next && !(_gtaReadAt != 0 && GetGameTimer() >= _gtaReadAt)) await Delay(30);
                _gtaReadAt = 0;
            }
            return null;
        }

        /// <summary>Nel registro F8, una volta per apertura: quali righe non si possono cambiare e chi le blocca.</summary>
        private static void LogGrey(string page, List<GtaRow> rows)
        {
            var grey = rows.Where(r => !r.Enabled && (r.Kind == "list" || r.Kind == "bar")).Select(r => r.Label + (r.Locked ? " (GTA)" : " (scelte " + (r.Max + 1) + ", id " + r.Pref + ")")).ToArray();
            if (grey.Length > 0) CitizenFX.Core.Debug.WriteLine("[ench_nui] opzioni di GTA, righe grigie in " + page + ": " + string.Join(", ", grey));
        }

        private void SendGta(string page)
        {
            _gtaDirty = GtaChanged();
            string json = Json.Obj("action", "gtaRows", "page", page, "dirty", _gtaDirty, "rows", new Json.Raw("[" + string.Join(",", _gtaRows.Select(r =>
                Json.Obj("slot", r.Slot, "kind", r.Kind, "label", r.Label, "text", r.Text, "value", r.Value, "max", r.Max, "on", r.Enabled, "changed", r.Changed))) + "]"));
            if (json == _gtaSent) return;
            _gtaSent = json;
            SendNuiMessage(json);
        }

        private async Task<List<GtaRow>> GtaColumn(int column, int count, int run)
        {
            var found = new List<GtaRow>();
            count = Math.Min(count, GtaMaxRows);
            for (int from = 0; from < count && run == _gtaRun; from += GtaAtOnce)
            {
                var lines = Enumerable.Range(from, Math.Min(GtaAtOnce, count - from)).Select(slot => GtaText(column, slot)).ToArray(); // chieste insieme
                for (int i = 0; i < lines.Length; i++)
                {
                    GtaRow row = GtaRows.Parse(from + i, await lines[i]);
                    if (row != null) found.Add(row);
                }
            }
            return found;
        }

        /// <summary>Una riga intera, a pezzi: il testo che uno script riceve dal menu ha una lunghezza massima.</summary>
        private async Task<string> GtaText(int column, int slot)
        {
            string all = "";
            for (int from = 0; from < 10 * GtaRows.Chunk; from += GtaRows.Chunk)
            {
                string part = await GtaLine(column, slot, from);
                if (part == null) return null;
                all += part;
                if (part.Length < GtaRows.Chunk) break;
            }
            return all;
        }

        private async Task<string> GtaLine(int column, int slot, int from)
        {
            if (!BeginScaleformMovieMethodOnFrontend("NEXO_LINE")) return null;
            ScaleformMovieMethodAddParamInt(column);
            ScaleformMovieMethodAddParamInt(slot);
            ScaleformMovieMethodAddParamInt(from);
            int answer = EndScaleformMovieMethodReturnValue(), end = GetGameTimer() + GtaAnswerMs;
            while (!IsScaleformMovieMethodReturnValueReady(answer))
            {
                if (GetGameTimer() > end) return null;
                await Delay(0);
            }
            return GetScaleformMovieMethodReturnValueString(answer);
        }

        private static void GtaDo(string method, params int[] args)
        {
            if (!BeginScaleformMovieMethodOnFrontend(method)) return;
            foreach (int a in args) ScaleformMovieMethodAddParamInt(a);
            EndScaleformMovieMethod();
        }

        // ================================================================== menu di GTA in vista
        /// <summary>
        /// Mostra il menu di GTA per una conferma, poi torna al nostro. first = cosa fare appena è visibile (null = premere Applica se c'è da applicare);
        /// done = quando si può tornare da soli, se non c'è più nessuna domanda aperta (null = solo quando lo chiude il giocatore); menu = un altro menu di GTA da aprire.
        /// </summary>
        private async void ShowGta(Action first, Func<bool> done, string menu = null)
        {
            if (_gtaVisible) return;
            int run = ++_gtaRun;
            bool apply = first == null && menu == null && GtaChanged();
            _gtaPage = _gtaSent = null;
            _gtaMine = _gtaVisible = true;
            SetMenu(null);
            try
            {
                if (menu != null)
                {
                    if (IsPauseMenuActive()) SetFrontendActive(false);
                    await GtaClosed();
                    ActivateFrontendMenu((uint)GetHashKey(menu), false, -1);
                    int until = GetGameTimer() + GtaOpenMs;
                    while (!IsPauseMenuActive() && GetGameTimer() < until) await Delay(50);
                    await GtaLine(0, -1, 100); // il contenuto poteva essere rimasto trasparente
                }
                else await GtaLine(0, -1, 100);
                await Delay(50);
                first?.Invoke();
                int start = GetGameTimer(), quiet = start;
                bool opened = false;
                while (run == _gtaRun)
                {
                    int now = GetGameTimer();
                    bool active = IsPauseMenuActive(), asks = IsWarningMessageActive();
                    opened |= active;
                    if (!active && (opened || now - start > GtaOpenMs)) break;
                    // Tre fotogrammi premuto e dodici no: se GTA non lo accetta, resta la sua pagina col suo pulsante.
                    if (apply && !asks && now - start < GtaPressMs && GtaChanged() && GetFrameCount() % 15 < 3) SetControlNormal(2, ControlApply, 1f);
                    if (asks || done == null || !done()) quiet = now;
                    if (now - quiet > GtaQuietMs) break;
                    await Delay(0);
                }
            }
            catch (Exception ex) { CitizenFX.Core.Debug.WriteLine("[ench_nui] menu di GTA: " + ex.Message); }
            if (run != _gtaRun) return;
            CloseGta();
            if (_menu == null && !IsNuiFocused() && !IsEntityDead(PlayerPedId())) SetMenu("pause");
        }
    }
}
