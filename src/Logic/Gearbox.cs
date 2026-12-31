using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Nexo
{
    /// <summary>Valori del cambio di una moto (ench_mirage/data/mirage.txt). Velocita' in km/h.</summary>
    internal sealed class GearSetup
    {
        public const string SGear = "ench_mirage:server:gear", Bag = "nexo_marcia", CHud = "ench_nui:client:gear";
        public const int HudOff = -2, HudNeutral = -1;
        /// <summary>Evento locale: il cruscotto della moto e' a schermo, il tachimetro in basso a destra si toglie.</summary>
        public const string CDash = "ench_nui:client:cruscotto";

        public string Model = "motomirage";
        /// <summary>Nome della sezione del file: e' anche quello con cui il giocatore sceglie la moto.</summary>
        public string Id = "mirage";
        public string Name = "Mirage", Desc = "";
        /// <summary>Solo per la scheda del menu.</summary>
        public int Horses, Weight;
        /// <summary>fInitialDriveMaxFlatVel della moto in handling.meta: da qui il gioco ricava la velocita' di ogni rapporto.</summary>
        public float FlatVel = 236;
        public float[] Speeds = { 125, 168, 208, 244, 278, 314 };
        public float Top = 300, Push = 2.2f, KickForce = 6, KickTorque = 1.6f, WheelieMax = 52;
        public bool NeedClutch = true, Bars = true;
        /// <summary>Scelta del giocatore: marce a mano ma frizione che lavora da sola (AutoClutch). Vince su NeedClutch.</summary>
        public bool NoClutch;
        /// <summary>Auto: sotto la folle c'e' la retromarcia (marcia -1).</summary>
        public bool HasReverse;
        /// <summary>Carico massimo (m/s2) che la gomma rimanda al motore: di piu' slitta. Alto = le ruote pattinano invece della frizione.</summary>
        public float Tyre = 13;
        /// <summary>fInitialDriveForce di handling.meta: serve a sapere quanto spinge il gioco con moltiplicatore 1.</summary>
        public float Force = 0.55f;
        /// <summary>Frenata massima dalla levetta del controller, m/s2 (auto).</summary>
        public float Stop = 11;
        /// <summary>Moto: frenata massima della ruota davanti e di quella dietro, m/s2.</summary>
        public float Front = 10.5f, Rear = 4.5f;
        /// <summary>Danno al motore (su 1000) a ogni marcia grattata senza frizione.</summary>
        public float Grind = 5;
        /// <summary>Giri al minuto da mostrare al minimo e al limitatore.</summary>
        public float IdleRpm = 1300, MaxRpm = 15000;

        /// <summary>
        /// Giri al minuto dai giri di Gearbox (0..1). Sopra il 30% sono proporzionali alla velocita' della ruota, come in una moto vera;
        /// sotto si scende al minimo dichiarato, perche' nella simulazione il minimo sta un po' piu' in alto.
        /// </summary>
        public int Tacho(float engine)
        {
            const float Low = 0.3f;
            if (engine <= 0) return 0;
            if (engine >= Low) return (int)(engine * MaxRpm);
            if (engine <= Gearbox.Idle) return (int)(engine / Gearbox.Idle * IdleRpm);
            return (int)(IdleRpm + (engine - Gearbox.Idle) / (Low - Gearbox.Idle) * (Low * MaxRpm - IdleRpm));
        }

        /// <summary>Lo stesso dai giri di GTA (0,2 al minimo, 1 al limitatore): cambio automatico.</summary>
        public int TachoGame(float rpm) => (int)(IdleRpm + Clamp((rpm - 0.2f) / 0.8f, 0, 1) * (MaxRpm - IdleRpm));

        public int Gears => Speeds.Length;
        /// <summary>Rapporto da dare al gioco: velocita' al limitatore = 1,2 x FlatVel / rapporto.</summary>
        public float Ratio(int gear) => 1.2f * FlatVel / Speeds[Math.Max(1, Math.Min(Gears, gear)) - 1];

        /// <summary>Quanto la marcia moltiplica la coppia rispetto all'ultima: la prima tira forte, l'ultima poco.</summary>
        public float Pull(int gear) => Speeds[Gears - 1] / Speeds[Math.Max(1, Math.Min(Gears, gear)) - 1];
        /// <summary>Accelerazione (m/s2) che il gioco da' con moltiplicatore 1 e il rapporto dell'ultima marcia.</summary>
        public float Base => Force * Ratio(Gears) * 9.81f;

        /// <summary>Auto (ench_drift/data/cambio.txt, sezione [auto]). Marce e forza le da' poi Fit, diverse per ogni modello.</summary>
        public static GearSetup Car(string text)
            => Parse(text, "auto", new GearSetup { HasReverse = true, KickForce = 0, KickTorque = 1, Top = 400, IdleRpm = 850, MaxRpm = 7500, Stop = 10, Tyre = 24 });

        /// <summary>Marce vere di un'auto: rapporti e forza letti dal gioco. Falso se i valori non hanno senso (allora resta l'automatico).</summary>
        public bool Fit(float flatKmh, float[] ratios, float force)
        {
            if (ratios == null || ratios.Length < 2 || flatKmh < 40 || flatKmh > 600 || force <= 0) return false;
            for (int i = 0; i < ratios.Length; i++) if (ratios[i] <= 0.05f || i > 0 && ratios[i] >= ratios[i - 1]) return false;
            FlatVel = flatKmh;
            Force = Clamp(force, 0.05f, 3);
            Speeds = ratios.Select(r => 1.2f * flatKmh / r).ToArray();
            return true;
        }

        /// <summary>Tutte le moto del file, nell'ordine in cui sono scritte. Quello che una sezione non dice lo prende dalla prima.</summary>
        public static List<GearSetup> All(string text)
        {
            var list = new List<GearSetup>();
            foreach (var section in Ini.Parse(text).Sections)
            {
                if (section.Str("modello").Length == 0 || list.Any(x => x.Id == section.Name)) continue;
                var start = list.Count == 0 ? new GearSetup() : Parse(text, list[0].Id, new GearSetup());
                start.Id = start.Name = section.Name;
                start.Desc = "";
                start.Horses = start.Weight = 0;
                list.Add(Parse(text, section.Name, start));
            }
            if (list.Count == 0) list.Add(new GearSetup());
            return list;
        }

        public static GearSetup Parse(string text, string section = "mirage", GearSetup start = null)
        {
            GearSetup s = start ?? new GearSetup();
            Ini.Section m = Ini.Parse(text).Sections.FirstOrDefault(x => x.Name == section);
            if (m == null) return s;
            s.Model = m.Str("modello", s.Model);
            s.Name = m.Str("nome", s.Name);
            s.Desc = m.Str("descrizione", s.Desc);
            s.Horses = m.Int("cavalli", s.Horses);
            s.Weight = m.Int("peso", s.Weight);
            s.FlatVel = Clamp(m.Num("flatvel", s.FlatVel), 50, 500);
            s.Top = Clamp(m.Num("velocita_massima", s.Top), 80, 400);
            s.Push = Clamp(m.Num("spinta_in_alto", s.Push), 1, 4);
            s.KickForce = Clamp(m.Num("impennata_frizione", s.KickForce), 0, 20);
            s.KickTorque = Clamp(m.Num("strappo_frizione", s.KickTorque), 0, 4);
            s.WheelieMax = Clamp(m.Num("impennata_gradi", s.WheelieMax), 10, 80);
            if (m.Str("frizione_obbligatoria", "").Length > 0) s.NeedClutch = m.Yes("frizione_obbligatoria");
            if (m.Str("indicatori", "").Length > 0) s.Bars = m.Yes("indicatori");
            s.Stop = Clamp(m.Num("frenata_massima", s.Stop), 2, 20);
            s.Front = Clamp(m.Num("freno_davanti", s.Front), 1, 14);
            s.Rear = Clamp(m.Num("freno_dietro", s.Rear), 1, 9);
            s.Tyre = Clamp(m.Num("presa_gomme", s.Tyre), 5, 80);
            s.Grind = Clamp(m.Num("grattata_danno", s.Grind), 0, 100);
            s.IdleRpm = Clamp(m.Num("giri_minimo", s.IdleRpm), 500, 3000);
            s.MaxRpm = Clamp(m.Num("giri_limitatore", s.MaxRpm), 5000, 20000);
            s.Force = Clamp(m.Num("forza_motore", s.Force), 0.05f, 3);
            var list = m.Str("marce").Split(',').Select(x => float.TryParse(x.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? v : 0).ToArray();
            bool rising = list.Length >= 2 && list.Length <= 8 && list[0] >= 30;
            for (int i = 1; i < list.Length && rising; i++) rising = list[i] > list[i - 1];
            if (rising) s.Speeds = list;
            return s;
        }

        internal static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;
    }

    /// <summary>
    /// Motore, frizione e cambio: solo conti, nessuna chiamata al gioco. Marcia 0 = folle. Giri: 0 = fermo, 1 = limitatore.
    /// Il motore ha giri suoi; la frizione passa coppia tra motore e ruota finche' i due girano uguale. Se la ruota lo trascina sotto
    /// il minimo il motore si spegne. Il client chiama Step ogni fotogramma e applica Power, Push, Rpm e Lift.
    /// </summary>
    internal sealed class Gearbox
    {
        public const float Idle = 0.13f, StallAt = 0.055f, Inertia = 0.3f, CrankTime = 0.6f, ClutchIn = 0.5f;
        private const float Shown = 0.2f; // giri che GTA mostra e suona al minimo
        private readonly GearSetup _s;
        private float _engine = Idle, _cut, _boost = 1, _lastSpeed, _accel, _crank;
        private bool _limit;

        public Gearbox(GearSetup s) { _s = s; }

        public int Gear { get; private set; }
        /// <summary>Moltiplicatore della coppia del gioco. 0 = ruota staccata dal motore.</summary>
        public float Power { get; private set; } = 1;
        /// <summary>Spinta da aggiungere nel verso della marcia, m/s2: freno motore (negativa) o trascinamento al minimo senza gas.</summary>
        public float Push { get; private set; }
        /// <summary>Giri da imporre al motore (0..1), o -1 quando li decide il gioco.</summary>
        public float Rpm { get; private set; } = -1;
        /// <summary>Spinta verso l'alto sulla ruota davanti, in m/s2.</summary>
        public float Lift { get; private set; }
        /// <summary>Motore spento: si riaccende con frizione tirata (o in folle) e gas, oppure a spinta in corsa.</summary>
        public bool Stalled { get; private set; }
        /// <summary>Giri veri della simulazione: 0 = fermo, Idle = minimo, 1 = limitatore. In accensione il motorino lo fa girare piano.</summary>
        public float Engine => Stalled ? (Cranking ? 0.03f : 0) : _engine;
        public bool Cranking => Stalled && _crank > 0;

        /// <summary>Salendo in moto: folle da fermi, altrimenti la marcia giusta per la velocita' che ha gia'.</summary>
        public void Reset(float kmh)
        {
            Gear = kmh < 8 ? 0 : 1;
            while (Gear > 0 && Gear < _s.Gears && kmh > _s.Speeds[Gear - 1] * 0.9f) Gear++;
            _engine = Gear == 0 ? Idle : Math.Max(Idle, kmh / _s.Speeds[Gear - 1]);
            _cut = _crank = 0; _boost = 1; _accel = 0; _lastSpeed = kmh; _limit = false;
            Power = 1; Push = 0; Rpm = -1; Lift = 0; Stalled = false;
        }

        /// <summary>Cambia di una marcia. Falso se non si puo': fine corsa, frizione da tirare, o fuorigiri in scalata.</summary>
        public bool Shift(int step, float clutch, float kmh)
        {
            int to = Gear + (step > 0 ? 1 : -1);
            bool open = clutch >= ClutchIn;
            if (to < (_s.HasReverse ? -1 : 0) || to > _s.Gears) return false;
            if (_s.NeedClutch && !_s.NoClutch && !open) return false;
            if (to <= 0 && kmh > 8) return false;                                   // folle solo quasi da fermi
            if (step < 0 && to > 0 && kmh > _s.Speeds[to - 1] * 1.08f) return false; // il motore andrebbe fuori giri
            Gear = to;
            if (!open && to > 0) _cut = 0.07f; // cambiata rapida senza frizione: solo un attimo di vuoto
            return true;
        }

        /// <summary>Coppia a gas pieno: poca in basso, massima a tre quarti, in calo verso il limitatore.</summary>
        public static float Torque(float rpm)
        {
            if (rpm < 0.4f) return 0.6f + 0.2f * GearSetup.Clamp((rpm - 0.1f) / 0.3f, 0, 1);
            if (rpm < 0.75f) return 0.8f + 0.2f * (rpm - 0.4f) / 0.35f;
            return Math.Max(0.8f, 1 - 0.6f * (rpm - 0.75f));
        }

        /// <summary>Quanto la frizione attacca (0..1) con la leva tirata cosi' (0..1): stacca a quattro quinti della corsa e attacca piano.</summary>
        public static float Grip(float lever)
        {
            float x = GearSetup.Clamp((0.8f - lever) / 0.72f, 0, 1);
            return x * x * (3 - 2 * x);
        }

        /// <param name="kmh">Velocita' in avanti; in retromarcia 0.</param>
        /// <param name="clutch">Leva della frizione: 0 lasciata, 1 tirata.</param>
        public void Step(float dt, float kmh, float throttle, float clutch, bool braking, float pitch, bool grounded)
        {
            if (dt <= 0) return;
            if (!_s.HasReverse && _lastSpeed - kmh > 60 && kmh < 5) Reset(kmh); // rimessa in pista di colpo: si riparte in folle a motore acceso
            Lift = 0;
            float grip = Gear == 0 ? 0 : Grip(clutch), wheel = Gear == 0 ? 0 : kmh / _s.Speeds[Math.Max(1, Gear) - 1], pull = Gear == 0 ? 0 : _s.Pull(Gear); // la retro ha il rapporto della prima
            // Piu' di cosi' la gomma slitta: al motore non puo' tornare un carico piu' grande, altrimenti in prima morirebbe anche a gas pieno.
            float cap = Gear == 0 ? 0 : Math.Min(1 + 0.75f * _s.KickTorque, _s.Tyre / (_s.Base * pull)) * grip;
            float torque = Stalled ? Dead(dt, throttle, clutch, wheel, grip, cap) : Run(dt, throttle, wheel, cap, grounded);
            if (Stalled) { _engine = 0; }
            Rpm = Stalled ? (Cranking ? 0.1f : 0) : GearSetup.Clamp(Shown + (_engine - Idle) * (1 - Shown) / (1 - Idle), 0.12f, 1);

            if (Gear > 0 && _s.Speeds[Gear - 1] >= _s.Top * 0.8f) torque *= torque > 0 ? Assist(dt, kmh, throttle, braking, grounded, _s.Speeds[Gear - 1]) : 1;
            else { Track(dt, kmh); _boost += GearSetup.Clamp(1 - _boost, -2 * dt, 2 * dt); }
            if (_cut > 0) { _cut -= dt; torque = 0; }
            float slip = _engine - wheel;
            if (torque > 1.05f && slip > 0.15f && throttle > 0.4f && grounded) // frizione lasciata di colpo coi giri alti
                Lift = _s.KickForce * Math.Min(1, slip / 0.6f) * GearSetup.Clamp(1 - pitch / 35, 0, 1) * GearSetup.Clamp((170 - kmh) / 60, 0, 1);

            torque *= pull * (torque > 0 ? Balance(pitch) : 1);
            // Il gioco spinge gas x Power: si divide per il gas, che e' gia' dentro la coppia. A gas chiuso non spinge affatto e tocca a Push.
            bool byGame = Gear > 0 && torque > 0 && throttle >= 0.1f; // in retro il gioco andrebbe avanti: tutta la spinta passa da Push
            Power = byGame ? Math.Min(14, torque / throttle) : 0;
            Push = byGame || !grounded ? 0 : GearSetup.Clamp(torque * _s.Base, -7, Gear < 0 ? 5 : 100);
            if (Push < 0 && kmh < 2) Push = 0;
        }

        /// <summary>Motore acceso: ritorna la coppia che arriva alla ruota (1 = coppia massima del motore).</summary>
        private float Run(float dt, float throttle, float wheel, float cap, bool grounded)
        {
            const int Parts = 4;
            float h = dt / Parts, sum = 0;
            for (int i = 0; i < Parts; i++)
            {
                if (_engine > 1) _limit = true; else if (_engine < 0.975f) _limit = false;
                float shut = (float)Math.Pow(1 - GearSetup.Clamp(throttle, 0, 1), 1.5); // con poco gas a vuoto i giri salgono lo stesso
                float own = _limit ? 0 : throttle * Torque(_engine);
                own += GearSetup.Clamp((Idle - _engine) * 14, 0, 0.55f) * shut;                                        // il minimo si regge da solo, ma con poca forza
                own -= (0.12f + 0.28f * _engine) * (_limit ? 1 : shut) * GearSetup.Clamp((_engine - Idle) / 0.1f, 0, 1); // freno motore
                own -= 6 * Math.Max(0, _engine - 1);                                                                  // fuorigiri: trattiene forte
                float pass = GearSetup.Clamp(Inertia * (_engine - wheel) / h + own, -cap, cap);
                _engine = Math.Max(0, _engine + (own - pass) / Inertia * h);
                if (cap <= 0) _engine = Math.Min(_engine, 1.01f);
                sum += pass;
                if (_engine < StallAt) { Stalled = true; _crank = 0; return 0; }
            }
            return sum / Parts;
        }

        /// <summary>Motore spento: accensione con il gas a frizione tirata, o a spinta se la ruota gira abbastanza.</summary>
        private float Dead(float dt, float throttle, float clutch, float wheel, float grip, float cap)
        {
            if (Gear == 0 || clutch > 0.8f)
            {
                _crank = throttle > 0.3f ? _crank + dt : 0;
                if (_crank < CrankTime) return 0;
                Start(Idle);
                return 0;
            }
            _crank = 0;
            if (grip > 0.3f && wheel > 0.15f) { Start(wheel); return 0; }
            return wheel > 0.01f ? -Math.Min(cap, 0.4f) : 0;
        }

        private void Start(float rpm) { Stalled = false; _crank = 0; _engine = rpm; _limit = false; }

        /// <summary>Cambio automatico: lavora il gioco, qui restano solo la velocita' massima e il limite dell'impennata.</summary>
        public void Auto(float dt, float kmh, float throttle, bool braking, float pitch, bool grounded)
        {
            if (dt <= 0) return;
            Rpm = -1; Lift = Push = 0; _cut = 0; Stalled = false;
            Power = Assist(dt, kmh, throttle, braking, grounded, _s.Speeds[_s.Gears - 1]) * Balance(pitch);
        }

        /// <summary>Oltre l'angolo massimo il gas si chiude da solo, cosi' la moto non si ribalta all'indietro.</summary>
        private float Balance(float pitch) => GearSetup.Clamp(1 - (pitch - _s.WheelieMax) / 12, 0.1f, 1);

        private void Track(float dt, float kmh)
        {
            _accel += ((kmh - _lastSpeed) / 3.6f / dt - _accel) * Math.Min(1, dt * 6);
            _lastSpeed = kmh;
        }

        /// <summary>
        /// Sopra i 2/3 della velocita' massima misura l'accelerazione vera e corregge la spinta, cosi' la moto arriva alla velocita'
        /// scelta e li' si ferma, qualunque sia la resistenza dell'aria calcolata dal gioco. Sotto non tocca niente.
        /// </summary>
        private float Assist(float dt, float kmh, float throttle, bool braking, bool grounded, float gearTop)
        {
            Track(dt, kmh);
            if (kmh < _s.Top * 0.66f || throttle < 0.9f || braking || !grounded || kmh > gearTop * 0.985f && gearTop < _s.Top)
            {
                _boost += GearSetup.Clamp(1 - _boost, -2 * dt, 2 * dt);
                return Math.Min(_boost, kmh > _s.Top ? 0.2f : _s.Push);
            }
            float want = Math.Min(3.2f, (_s.Top + 1 - kmh) / 3.6f * 0.45f);
            _boost = GearSetup.Clamp(_boost + (want - _accel) * 0.9f * dt, 0.05f, _s.Push);
            return _boost;
        }
    }

    /// <summary>
    /// Levetta destra del controller come pedali: giù = freno, su = freno a mano, con la pressione vera.
    /// Se la levetta parte di lato resta della telecamera finche' non torna al centro.
    /// </summary>
    internal sealed class StickPedals
    {
        private int _use; // 0 = al centro, 1 = pedali, 2 = telecamera

        public float Brake { get; private set; }
        public float HandBrake { get; private set; }
        /// <summary>La levetta e' dei pedali: la telecamera non deve seguirla.</summary>
        public bool Pedals => _use == 1;

        /// <param name="y">Positivo verso il basso.</param>
        public void Step(float x, float y)
        {
            float ax = Math.Abs(x), ay = Math.Abs(y);
            if (Math.Max(ax, ay) < 0.18f) _use = 0;
            else if (_use == 0 && Math.Max(ax, ay) > 0.24f) _use = ay >= ax ? 1 : 2;
            Brake = _use == 1 ? GearSetup.Clamp((y - 0.2f) / 0.72f, 0, 1) : 0;
            HandBrake = _use == 1 ? GearSetup.Clamp((-y - 0.3f) / 0.65f, 0, 1) : 0;
        }

        public void Release() { _use = 0; Brake = HandBrake = 0; }
    }
}
