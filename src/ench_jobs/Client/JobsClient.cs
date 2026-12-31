using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>
    /// Lavori dal lato del giocatore: icone sulla mappa, cerchi, tasto E, persone e auto di scena.
    /// Le scene sono solo locali (le vede chi lavora) e spariscono a compito finito.
    /// </summary>
    public sealed class JobsClient : BaseScript
    {
        private const int ControlUse = 38; // E
        private const int Stop = 0, BackToBase = 1, Pickup = 2, Dropoff = 3, Call = 4; // stesso ordine di StepKind

        private sealed class Spot { public string Job, Label; public Vector3 At; public bool Revives; }

        private readonly List<Spot> _spots = new List<Spot>();
        private readonly List<int> _blips = new List<int>();
        private readonly string _bag;
        private bool _on, _busy;
        private Spot _near;
        private int _downed;

        // compito in corso
        private int _step, _kind, _seconds, _blip, _ped, _car;
        private Vector3 _at, _where;
        private string _text, _scenario, _scene;
        private bool _placed;
        private string _pressed = ""; // punto di Nexo Target appena usato

        public JobsClient()
        {
            _bag = "player:" + GetPlayerServerId(PlayerId());
            On.Event(EventHandlers, Ev.CMode, a => Set(Ev.IsRp(a.Str(0))));
            Target.Init(EventHandlers, id => _pressed = id);
            On.Event(EventHandlers, "ench_jobs:client:step", a =>
            {
                bool ride = _kind == Pickup && a.Int(1) == Dropoff; // il cliente resta a bordo
                Clear(!ride);
                _step = a.Int(0);
                if (_step == 0) return;
                _kind = a.Int(1);
                _at = _where = new Vector3(a.Float(2), a.Float(3), a.Float(4));
                _text = a.Str(5) ?? "";
                _seconds = a.Int(6);
                _scenario = a.Str(7) ?? "";
                _scene = a.Str(8) ?? "";
                _placed = false;
                _blip = Blip(_at, 1, 5, _text, false);
                SetBlipRoute(_blip, true);
            });
            On.Event(EventHandlers, "ench_jobs:client:call", a => CallBlip(new Vector3(a.Float(0), a.Float(1), a.Float(2))));
            On.Event(EventHandlers, "onClientResourceStop", a => { if (a.Str(0) == GetCurrentResourceName()) Set(false); });
            // Risorsa riavviata mentre si e' gia' in citta'.
            Set(Ev.IsRp(GetStateBagValue(_bag, Ev.BagMode) as object as string));
        }

        // M4.7: il lavoro di polizia (police) e il medico (ambulance) restano raggiungibili dagli script compat;
        // i poteri di arresto/multa sono nel telefono NEXO (app Polizia), non nei menu di script esterni.
        private void Set(bool on)
        {
            if (on == _on) return;
            _on = on;
            _near = null;
            _step = 0;
            _busy = false;
            _pressed = "";
            Target.Clear();
            Clear(true);
            foreach (int b in _blips) { int blip = b; RemoveBlip(ref blip); }
            _blips.Clear();
            _spots.Clear();
            if (!on) { Tick -= Look; Tick -= Frame; return; }

            foreach (string t in (GetStateBagValue("global", Ev.GlobalJobs) as object as string ?? "").Split(';'))
            {
                var p = t.Split('|');
                if (p.Length != 6) continue;
                var v = p[4].Split(',');
                var c = CultureInfo.InvariantCulture;
                var at = new Vector3(float.Parse(v[0], c), float.Parse(v[1], c), float.Parse(v[2], c));
                _spots.Add(new Spot { Job = p[0], Label = p[1], At = at, Revives = p[5] == "1" });
                _blips.Add(Blip(at, int.Parse(p[2], c), int.Parse(p[3], c), p[1], true));
            }
            Tick += Look;
            Tick += Frame;
        }

        private static int Blip(Vector3 at, int sprite, int color, string label, bool shortRange)
        {
            int blip = AddBlipForCoord(at.X, at.Y, at.Z);
            SetBlipSprite(blip, sprite);
            SetBlipColour(blip, color);
            SetBlipScale(blip, 0.8f);
            SetBlipAsShortRange(blip, shortRange);
            BeginTextCommandSetBlipName("STRING");
            AddTextComponentSubstringPlayerName(label);
            EndTextCommandSetBlipName(blip);
            return blip;
        }

        private async void CallBlip(Vector3 at)
        {
            int blip = Blip(at, 153, 1, L.T("Giocatore a terra"), false);
            SetBlipFlashes(blip, true);
            await Delay(60000);
            RemoveBlip(ref blip);
        }

        private void Clear(bool people)
        {
            if (_blip != 0) { int b = _blip; _blip = 0; RemoveBlip(ref b); }
            if (_car != 0) { int c = _car; _car = 0; DeleteEntity(ref c); }
            if (people && _ped != 0) { int p = _ped; _ped = 0; DeleteEntity(ref p); }
        }

        // ================================================================== due volte al secondo: cosa c'e' vicino
        private async Task Look()
        {
            await Delay(500);
            Vector3 me = GetEntityCoords(PlayerPedId(), true);
            Spot near = null;
            foreach (var s in _spots) if (Vector3.Distance(me, s.At) < 20f) near = s;
            _near = near;

            if (_step != 0 && !_placed && Flat(me, _at) < 90f)
            {
                _placed = true;
                await Place(_step);
            }
            _downed = Medic() ? Downed(me) : 0;
        }

        private static float Flat(Vector3 a, Vector3 b) => (float)Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));

        /// <summary>I punti del file sono indicativi: qui si cerca un posto vero li' vicino e si prepara la scena.</summary>
        private async Task Place(int step)
        {
            if (_kind == BackToBase) return;
            var spot = _at;
            float heading = 0f;
            if (_kind == Call && _scene == "auto")
            {
                if (GetClosestVehicleNodeWithHeading(_at.X, _at.Y, _at.Z, ref spot, ref heading, 1, 3f, 0) && Flat(spot, _at) < 30f) _where = spot; else spot = _at;
            }
            else if (_kind != Stop)
            {
                if (GetSafeCoordForPed(_at.X, _at.Y, _at.Z, true, ref spot, 16) && Flat(spot, _at) < 30f) _where = spot; else spot = _at;
            }
            float ground = 0f;
            if (GetGroundZFor_3dCoord(_where.X, _where.Y, _where.Z + 2f, ref ground, false)) _where = new Vector3(_where.X, _where.Y, ground + 1f);

            if (_kind == Call && _scene == "auto")
            {
                uint model = await Load("blista");
                if (model == 0 || step != _step) return;
                _car = CreateVehicle(model, _where.X, _where.Y, _where.Z, heading, false, false);
                SetVehicleOnGroundProperly(_car);
                SetVehicleDoorOpen(_car, 4, false, true);
                SetVehicleDoorsLocked(_car, 2);
                SetVehicleIndicatorLights(_car, 0, true);
                SetVehicleIndicatorLights(_car, 1, true);
                SetModelAsNoLongerNeeded(model);
                // Ci si mette davanti al cofano.
                _where = GetOffsetFromEntityInWorldCoords(_car, 0f, 2.8f, 0f);
            }
            else if ((_kind == Call && _scene == "ferito") || _kind == Pickup)
            {
                uint model = await Load(GetGameTimer() % 2 == 0 ? "a_m_y_business_01" : "a_f_y_business_01");
                if (model == 0 || step != _step) return;
                _ped = CreatePed(4, model, _where.X, _where.Y, _where.Z - 1f, 0f, false, false);
                SetBlockingOfNonTemporaryEvents(_ped, true);
                SetEntityInvincible(_ped, true);
                SetModelAsNoLongerNeeded(model);
                if (_kind == Pickup) TaskStartScenarioInPlace(_ped, "WORLD_HUMAN_STAND_MOBILE", 0, true);
                else
                {
                    RequestAnimDict("dead");
                    for (int i = 0; i < 40 && !HasAnimDictLoaded("dead"); i++) await Delay(50);
                    if (_ped != 0) TaskPlayAnim(_ped, "dead", "dead_a", 8f, 8f, -1, 1, 0f, false, false, false);
                }
            }
        }

        private static async Task<uint> Load(string name)
        {
            uint model = (uint)GetHashKey(name);
            RequestModel(model);
            for (int i = 0; i < 100 && !HasModelLoaded(model); i++) await Delay(50);
            return HasModelLoaded(model) ? model : 0;
        }

        // ================================================================== disegno: costa solo quando si e' vicini
        private async Task Frame()
        {
            int ped = PlayerPedId();
            Vector3 me = GetEntityCoords(ped, true);
            bool step = _step != 0 && Flat(me, _where) < 60f;
            if (_near == null && !step && _downed == 0) { Target.Clear(); await Delay(250); return; }
            if (_busy) { Target.Clear(); return; }
            bool walking = !IsPedInAnyVehicle(ped, false);
            if (_near == null) Target.Remove("sede");
            if (_downed == 0) Target.Remove("ferito");
            if (!step) { Target.Remove("compito"); Target.Remove("fermo"); }

            if (_near != null)
            {
                Circle(_near.At, 1.4f, 52, 211, 153);
                float far = Vector3.Distance(me, _near.At);
                if (far > 8f) Target.Remove("sede");
                else if (Target.Ready || (walking && far < 2.2f))
                {
                    string mine = GetStateBagValue(_bag, Ev.BagJob) as object as string ?? "";
                    bool duty = GetStateBagValue(_bag, Ev.BagDuty) as object is bool b && b;
                    if (_near.Job == "*") { if (Press("sede", _near.At, L.T("Centro impiego"), L.T("Apri"))) TriggerEvent("ench_nui:client:open", "jobs"); }
                    else if (_near.Job != mine) Tell("sede", _near.At, L.T("Sede: {0}. Per lavorare qui vai al centro impiego", _near.Label), 2.2f);
                    else if (Press("sede", _near.At, duty ? L.T("Finisci il turno") : L.T("Inizia il turno"), _near.Label)) TriggerServerEvent("ench_jobs:server:duty");
                    if (walking && far < 2.2f) return;
                }
            }
            if (_downed != 0 && walking)
            {
                if (Press("ferito", GetEntityCoords(GetPlayerPed(_downed), true), L.T("Soccorri"), "")) await Rescue(ped);
                return;
            }
            if (!step) return;

            if (_kind == Pickup || _kind == Dropoff)
            {
                Circle(_where, 5f, 250, 204, 21);
                if (walking || Flat(me, _where) > 9f) { Target.Remove("fermo"); return; }
                if (GetEntitySpeed(GetVehiclePedIsIn(ped, false)) > 1.5f) { Tell("fermo", _where, L.T("Fermati"), 9f); return; }
                if (_kind == Pickup) await Board(ped); else await GetOff();
                return;
            }
            Circle(_where, _kind == BackToBase ? 3f : 1.2f, 250, 204, 21);
            float reach = Flat(me, _where);
            if (_kind == BackToBase) { if (reach <= 8f) { _busy = true; Finish(); } return; }
            if (reach > (Target.Ready ? 8f : 2f)) { Target.Remove("compito"); return; }
            if (!walking) { if (reach <= 2f) Tell("compito", _where, L.T("Scendi dall'auto"), 2f); else Target.Remove("compito"); return; }
            if (Press("compito", _where, _text, "", 2f)) await Work(ped);
        }

        private static void Circle(Vector3 v, float size, int r, int g, int b)
            => DrawMarker(1, v.X, v.Y, v.Z - 1f, 0f, 0f, 0f, 0f, 0f, 0f, size, size, 0.5f, r, g, b, 130, false, false, 2, false, null, null, false);

        private static void Help(string text)
        {
            BeginTextCommandDisplayHelp("STRING");
            AddTextComponentSubstringPlayerName(text);
            EndTextCommandDisplayHelp(0, false, true, -1);
        }

        /// <summary>Punto con il tasto: vero nel fotogramma in cui viene usato.</summary>
        private bool Press(string id, Vector3 at, string text, string sub, float use = 2.2f)
        {
            if (Target.Ready)
            {
                Target.Set(id, at, text, sub, use: use);
                if (_pressed != id) return false;
                _pressed = "";
                return true;
            }
            Help("~INPUT_CONTEXT~ " + text);
            return IsControlJustPressed(0, ControlUse);
        }

        /// <summary>Solo un avviso, senza tasto; vale anche in macchina.</summary>
        private static void Tell(string id, Vector3 at, string text, float use)
        {
            if (Target.Ready) Target.Set(id, at, text, color: "#facc15", use: use, see: Math.Max(7f, use), aim: 1f, key: false, car: true);
            else Help(text);
        }

        // ================================================================== azioni
        /// <summary>Il server risponde con il compito seguente; se rifiuta, dopo un attimo si puo' riprovare.</summary>
        private async void Finish()
        {
            TriggerServerEvent("ench_jobs:server:done", _step);
            await Delay(1500);
            _busy = false;
        }

        private async Task Work(int ped)
        {
            int step = _step;
            _busy = true;
            if (_scenario.Length > 0) TaskStartScenarioInPlace(ped, _scenario, 0, true);
            int end = GetGameTimer() + _seconds * 1000 + 300;
            while (GetGameTimer() < end && step == _step && !IsEntityDead(ped))
            {
                await Delay(100);
                if (Flat(GetEntityCoords(ped, true), _where) > 4f) break;
            }
            ClearPedTasks(ped);
            if (step != _step || GetGameTimer() < end || IsEntityDead(ped)) { _busy = false; return; }
            Finish();
        }

        private async Task Board(int ped)
        {
            int step = _step, car = GetVehiclePedIsIn(ped, false);
            _busy = true;
            if (_ped != 0)
            {
                ClearPedTasks(_ped);
                TaskEnterVehicle(_ped, car, 8000, 2, 1.5f, 1, 0); // dietro a destra
                for (int i = 0; i < 80 && !IsPedInVehicle(_ped, car, false) && step == _step; i++) await Delay(100);
                if (step != _step) { _busy = false; return; }
                if (!IsPedInVehicle(_ped, car, false)) SetPedIntoVehicle(_ped, car, 2);
            }
            Finish();
        }

        private async Task GetOff()
        {
            _busy = true;
            if (_ped != 0)
            {
                int p = _ped;
                _ped = 0;
                TaskLeaveAnyVehicle(p, 0, 0);
                await Delay(2500);
                TaskWanderStandard(p, 10f, 10);
                RemoveLater(p);
            }
            Finish();
        }

        private static async void RemoveLater(int ped)
        {
            await Delay(12000);
            DeleteEntity(ref ped);
        }

        // ================================================================== medici
        private bool Medic()
        {
            if (!(GetStateBagValue(_bag, Ev.BagDuty) as object is bool b && b)) return false;
            string mine = GetStateBagValue(_bag, Ev.BagJob) as object as string;
            foreach (var s in _spots) if (s.Job == mine) return s.Revives;
            return false;
        }

        private static int Downed(Vector3 me)
        {
            if (!(GetActivePlayers() as object is System.Collections.IEnumerable players)) return 0;
            foreach (object o in players)
            {
                int player = (int)Conv.Long(o), ped = GetPlayerPed(player);
                if (player != PlayerId() && ped != 0 && IsEntityDead(ped) && Vector3.Distance(GetEntityCoords(ped, true), me) < 2.5f) return player;
            }
            return 0;
        }

        private async Task Rescue(int ped)
        {
            int target = GetPlayerServerId(_downed);
            _busy = true;
            TaskStartScenarioInPlace(ped, "CODE_HUMAN_MEDIC_TEND_TO_DEAD", 0, true);
            await Delay(5000);
            ClearPedTasks(ped);
            if (!IsEntityDead(ped)) TriggerServerEvent("ench_jobs:server:revive", target);
            _busy = false;
        }
    }
}
