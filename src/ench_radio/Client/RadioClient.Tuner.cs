using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo;

/// <summary>
/// Sintonia (Q tenuto, senza prendere mouse e tastiera: si continua a guidare) e pannello /radio con le preferenze.
/// Q breve accende e spegne. Pad: freccia sinistra (85) tenuta apre, poi sinistra/destra; si chiude da sola.
/// </summary>
public sealed partial class RadioClient
{
    private const int HoldMs = 260;            // sotto, un tocco normale apriva la sintonia per un attimo
    private const int PadHoldMs = 300;
    private const int PadCloseMs = 2500;
    private const int DwellMs = 380;           // girando in fretta non si sintonizza ogni stazione che passa
    private const int ControlVehRadioWheel = 85;
    private const int ScrollUp = 241, ScrollDown = 242;
    private const int Up = 172, Down = 173, Left = 174, Right = 175;

    // Solo con la sintonia aperta: rotellina e frecce non cambiano arma, telefono o fari. Mai 14/15, 21, 25, 34, 35, 38.
    private static readonly int[] TunerControls =
    {
        16, 17, 44, 74, 81, 82, 83, 84, 85, 99, 100, 115, 116, 261, 262, ScrollUp, ScrollDown, Up, Down, Left, Right,
    };

    private sealed record TunerMessage(string Action, bool Open, string Id, int Volume);
    private sealed record PrefsMessage(string Action, bool Open, string Id, RadioPrefs Prefs);

    private bool _tunerOpen;
    private bool _prefsOpen;
    private bool _held;
    private bool _padLatched;
    private bool _padWas;
    private int _heldAt;
    private int _selected = -1;                // -1 = spenta
    private string _sent = string.Empty;
    private int _commitAt;
    private int _lastTuneAt;
    private int _padIdleAt;

    private void InitTuner()
    {
        RegisterCommand("+" + RadioNames.KeyCommand, new Action<int, List<object>, string>((_, _, _) => Press()), false);
        RegisterCommand("-" + RadioNames.KeyCommand, new Action<int, List<object>, string>((_, _, _) => Release()), false);
        RegisterKeyMapping("+" + RadioNames.KeyCommand, L.T("NEXO: radio in macchina (tocca per accendere, tieni per scegliere)"), "keyboard", "Q");
        RegisterCommand(RadioNames.Command, new Action<int, List<object>, string>((_, _, _) => TriggerEvent("ench_nui:client:open", _prefsOpen ? null : "radio")), false);

        On.Event(EventHandlers, "ench_nui:client:mod:radio", a => OnPage(a.Str(0) ?? "", a.Str(1) ?? ""));
        On.Event(EventHandlers, "ench_nui:client:menu", a =>
        {
            bool open = a.Str(0) == "radio";
            if (open == _prefsOpen) return;
            if (open) CloseTuner();
            _prefsOpen = open;
            SendPrefs();
        });
    }

    /// <summary>Richieste della pagina: stazione scelta e preferenze.</summary>
    private void OnPage(string action, string text)
    {
        if (action == "tune")
        {
            if (_vehicle != 0 && _prefsOpen && (text.Length == 0 || IndexOf(text) >= 0)) Tune(text, true);
            else SendPrefs(); // rifiutata: la pagina torna alla stazione vera
        }
        else if (action == "prefs" && RadioJson.Read<RadioPrefs>(text) is { } next)
        {
            next.Last = _prefs.Last;
            _prefs = Clean(next);
            SavePrefs();
        }
    }

    private void SendPrefs()
    {
        string id = _vehicle == 0 ? string.Empty : StationOf(_vehicle, GetGameTimer()) ?? string.Empty;
        Send(new PrefsMessage("prefs", _prefsOpen, id, _prefs));
    }

    private bool CanTune() => _vehicle != 0 && _stations.Count > 0 && !_prefsOpen && !IsNuiFocused() && !IsPauseMenuActive()
        && !IsEntityDead(PlayerPedId()) && Mode() != ModeSport;

    private void Press()
    {
        if (_tunerOpen || !CanTune()) return;
        _held = true;
        _heldAt = GetGameTimer();
    }

    private void Release()
    {
        if (!_held) return;
        _held = false;
        if (_tunerOpen) CloseTuner();
        else Toggle();
    }

    private void Toggle()
    {
        if (!CanTune()) return;
        string current = StationOf(_vehicle, GetGameTimer()) ?? string.Empty;
        if (current.Length > 0) { Tune(string.Empty, false); return; }
        Tune(_prefs.Last.Length > 0 ? _prefs.Last : _stations[0].Id, true);
    }

    private void OpenTuner(bool pad, int now)
    {
        _tunerOpen = true;
        _padLatched = pad;
        _padIdleAt = now + PadCloseMs;
        _sent = StationOf(_vehicle, now) ?? string.Empty;
        _selected = IndexOf(_sent);
        _commitAt = 0;
        SendTuner();
    }

    private void CloseTuner()
    {
        if (!_tunerOpen) return;
        if (_commitAt != 0) Commit(GetGameTimer(), true);
        _tunerOpen = false;
        _padLatched = false;
        _held = false;
        SendTuner();
    }

    private string SelectedId => _selected < 0 ? string.Empty : _stations[_selected].Id;

    private void SendTuner() => Send(new TunerMessage("tuner", _tunerOpen, SelectedId, _prefs.Volume));

    private void Commit(int now, bool force)
    {
        if (!force && now - _lastTuneAt < RadioNames.ClientTuneMs) return;
        _commitAt = 0;
        if (SelectedId == _sent) return;
        _sent = SelectedId;
        _lastTuneAt = now;
        Tune(_sent, true);
    }

    private void TickTuner(int now)
    {
        if (_vehicle == 0)
        {
            _held = false;
            _padWas = false;
            if (_tunerOpen) CloseTuner();
            return;
        }

        bool pad = !IsUsingKeyboard(0);
        bool padDown = pad && (IsDisabledControlPressed(0, ControlVehRadioWheel) || IsControlPressed(0, ControlVehRadioWheel));
        if (!_tunerOpen)
        {
            if (padDown && !_padWas) Press();
            else if (pad && !padDown && _padWas) Release();
            _padWas = padDown;
            if (_held && now - _heldAt >= (pad ? PadHoldMs : HoldMs))
            {
                if (CanTune()) OpenTuner(pad, now);
                _held = _tunerOpen && !pad;
            }
            if (!_tunerOpen) return;
        }
        _padWas = padDown;

        if (IsNuiFocused() || IsPauseMenuActive() || IsEntityDead(PlayerPedId())) { CloseTuner(); return; }
        for (int i = 0; i < TunerControls.Length; i++) DisableControlAction(0, TunerControls[i], true);

        int step = Hit(Right) || Hit(ScrollDown) ? 1 : Hit(Left) || Hit(ScrollUp) ? -1 : 0;
        if (step != 0)
        {
            int next = Math.Clamp(_selected + step, -1, _stations.Count - 1);
            _padIdleAt = now + PadCloseMs;
            if (next != _selected)
            {
                _selected = next;
                _commitAt = now + DwellMs;
                SendTuner();
            }
        }
        // Col pad su e giu' restano al telefono e alla ruota ENCH: il volume si regola da /radio.
        int volume = pad ? 0 : Hit(Up) ? 5 : Hit(Down) ? -5 : 0;
        if (volume != 0)
        {
            _prefs.Volume = Math.Clamp(_prefs.Volume + volume, 0, 100);
            SavePrefs();
            SendTuner();
        }
        if (_commitAt != 0 && now >= _commitAt) Commit(now, false);
        if (_padLatched && now >= _padIdleAt) CloseTuner();
    }

    private static bool Hit(int control) => IsDisabledControlJustPressed(0, control);
}
