using System.Text.Json;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo;

/// <summary>Editor Visuali (F10): riceve i valori mentre si spostano i cursori, li mostra solo a chi li tocca e li salva per tutti.</summary>
public sealed partial class CameraClient
{
    private Visuals? _saved; // quelli veri, da rimettere quando si chiude l'editor senza salvare

    private void Apply(Visuals v)
    {
        _saved = v;
        Use(v);
    }

    private void Use(Visuals v)
    {
        _visuals = v;
        _weaponAdmin.Clear();
        foreach (var w in v.Weapons) _weaponAdmin[unchecked((uint)GetHashKey(w.Key))] = w.Value.ToSight();
    }

    /// <summary>open = manda i valori; try = "sezione|arma|json" da provare; end = lascia perdere; save = come try, ma per tutti.</summary>
    private void OnEditor(string action, string text)
    {
        if (action == "open") PushEditor();
        else if (action == "end") EndTry();
        else if (action == "save") TriggerServerEvent(CameraNames.SSave, text);
        else if (action == "try")
        {
            string[] p = text.Split(new[] { '|' }, 3);
            if (p.Length != 3) return;
            Visuals? tried = (_saved ?? _visuals).With(text);
            if (tried == null) return;
            Use(tried);
            _tryTop = p[0] == "top";
            _tryWeapon = p[0] == "weapon" && Visuals.WeaponName(p[1]) ? unchecked((uint)GetHashKey(p[1])) : 0;
        }
    }

    private void EndTry()
    {
        _tryTop = false;
        _tryWeapon = 0;
        if (_saved != null && _visuals != _saved) Use(_saved);
    }

    private void PushEditor()
        => TriggerEvent(Ev.CPush, Json.Obj("action", "visuals", "config", new Json.Raw((_saved ?? _visuals).Write()), "sights", _sightsText,
            "weapon", unchecked((uint)GetSelectedPedWeapon(PlayerPedId())).ToString(), "first", _on));
}
