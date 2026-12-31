using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>
    /// Lavori dell'RP. Le regole stanno in Logic/Jobs.cs e nel file config/lavori.cfg;
    /// qui ci sono solo giocatori, posizioni, auto e pagamenti. Il client segnala "fatto", il server controlla dove si trova e quanto ci ha messo.
    /// </summary>
    public sealed class JobsServer : BaseScript
    {
        private const float BaseDistance = 12f, StepDistance = 40f, CenterDistance = 15f, MaxSpeed = 75f; // metri al secondo
        private const int ReviveDistance = 6;

        private sealed class Worker
        {
            public int Id, Vehicle, Seconds, StepId;
            public string Mode;
            public Job Job;
            public Shift Shift;
            public long StepStart;
            public Place StepFrom;
        }

        private readonly Dictionary<int, Worker> _on = new Dictionary<int, Worker>();
        private readonly Dictionary<string, long> _revived = new Dictionary<string, long>();
        private readonly Dictionary<string, long> _healed = new Dictionary<string, long>();
        private readonly Dictionary<int, long> _lastSos = new Dictionary<int, long>();
        private readonly Dictionary<int, long> _lastSwitch = new Dictionary<int, long>();
        private readonly Random _rng = new Random();
        private readonly JobBook _book;
        private readonly RpcHost _rpc;
        private int _ticks, _stepId;

        public JobsServer()
        {
            _book = JobBook.Parse(LoadResourceFile(GetCurrentResourceName(), "config/lavori.cfg"));
            foreach (string e in _book.Errors) Log(L.T("lavori.cfg: {0}", e));
            Log(L.T("lavori pronti: {0}", string.Join(", ", _book.Jobs.Values.Select(j => j.Label))));
            GlobalState.Set(Ev.GlobalJobs, string.Join(";", _book.Centers.Select(c => "*|" + L.T("Centro impiego") + "|407|2|" + c + "|0")
                .Concat(_book.Jobs.Values.Select(j => j.Id + "|" + Clean(j.Label) + "|" + j.Blip + "|" + j.Color + "|" + j.Base + "|" + (j.Revives ? "1" : "0")))), true);
            // Ruoli per i permessi (M1.3): aperto/invito, ultimo grado e nomi dei gradi.
            GlobalState.Set(Ev.GlobalJobRoles, JobRoles.Pack(_book.Jobs.Values.Select(j => new JobRole
            {
                Id = j.Id, Label = Clean(j.Label), Open = j.Open, Boss = j.Boss, Grades = j.Grades.Select(g => Clean(g.Name)).ToArray(),
                Cash = j.Cash, CashGrade = j.CashGrade, Salary = j.Salary, WageSeconds = j.WageSeconds, Police = j.Powers == "police",
            })), true);

            _rpc = new RpcHost(EventHandlers, (name, args) => TriggerEvent(name, args), id => Players[id]);
            _rpc.Add("jobs:list", 300, (id, s, n) => List(id));
            _rpc.Add("jobs:take", 1000, (id, s, n) => { NeedFree(id); Take(id, s); return List(id); });
            _rpc.Add("jobs:quit", 1000, (id, s, n) => { NeedFree(id); Need(id); End(id, null); Assign(id, "", 0, 0); return List(id); });
            _rpc.Add("jobs:duty", 1500, (id, s, n) => { NeedFree(id); Toggle(id); return List(id); });
            _rpc.Add("jobs:stash", 500, (id, s, n) => { NeedFree(id); OpenStash(id); return "{}"; });
            _rpc.Add("jobs:staff", 500, (id, s, n) => { NeedFree(id); return Staff(id, s, n); });
            // Comando "lavoro" dal pannello admin: il permesso si ricontrolla qui, perché il nome è pubblico come gli altri.
            _rpc.Add("jobs:admin", 500, (id, s, n) =>
            {
                if (!Perms.Has(id, AdminPerms.Economy)) throw new RpcHost.UserError(L.T("Non hai i permessi"));
                return Json.Obj("output", SetJob(id, s.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Cast<object>().ToList()));
            });
            _rpc.Add("ems:call", 15000, (id, s, n) => { Sos(id); return "{}"; });
            _rpc.Add("ems:heal", 1500, (id, s, n) => { Heal(id, (int)n); return "{}"; });

            OnServer.Net(EventHandlers, "ench_jobs:server:duty", (p, id, a) => Safe(id, () => Toggle(id)));
            OnServer.Net(EventHandlers, "ench_jobs:server:done", (p, id, a) => Safe(id, () => Done(id, a.Int(0))));
            OnServer.Net(EventHandlers, "ench_jobs:server:revive", (p, id, a) => Safe(id, () => Revive(id, a.Int(0))));
            OnServer.Net(EventHandlers, "playerDropped", (p, id, a) => { End(id, null); _lastSwitch.Remove(id); });
            OnServer.Local(EventHandlers, Ev.LLeave, a => End(a.Int(0), null));
            OnServer.Local(EventHandlers, Ev.LJail, a => End(a.Int(0), L.T("Sei stato arrestato")));
            OnServer.Local(EventHandlers, Ev.LKilled, a => { if (Ev.IsRp(a.Str(3))) CallMedics(a.Int(0), a.Str(3)); });
            OnServer.Local(EventHandlers, Ev.LSOS, a => { int id = a.Int(0); if (Srv.Online(id)) Safe(id, () => Sos(id)); });
            On.Event(EventHandlers, "nexo:jobChanged", a =>
            {
                // Un altro script puo' aver cambiato lavoro: conta sempre lo stato scritto da ench_core, non gli argomenti.
                foreach (var w in _on.Values.Where(w => JobId(w.Id) != w.Job.Id).ToArray()) End(w.Id, L.T("Il tuo turno è finito"));
            });
            On.Event(EventHandlers, "onResourceStop", a =>
            {
                if (a.Str(0) != GetCurrentResourceName() || GetResourceState(a.Str(0)) == "started") return;
                foreach (int id in _on.Keys.ToArray()) End(id, null);
            });

            Cmd.Add("lavoro|setjob", new Action<int, List<object>, string>((src, args, raw) => On.Try("lavoro", () => Command(src, args))), true);
            Tick += SecondTick;
        }

        // ================================================================== stato
        private static object Bag(int id, string key) => GetStateBagValue("player:" + id, key);
        private static string JobId(int id) => Bag(id, Ev.BagJob) as string ?? "";
        private static int GradeOf(int id) => (int)Conv.Long(Bag(id, Ev.BagGrade));
        private static string ModeOf(int id) => Bag(id, Ev.BagMode) as string ?? "";
        private static Place Here(int id) { var v = Srv.Position(id); return new Place { X = v.X, Y = v.Y, Z = v.Z }; }
        private static string Clean(string s) => s.Replace("|", " ").Replace(";", " ").Replace("~", " ");
        private static void Log(string m) => Debug.WriteLine("[ench_jobs] " + m);

        private Job Need(int id)
        {
            var j = _book.Get(JobId(id));
            if (j == null) throw new RpcHost.UserError(L.T("Non hai un lavoro"));
            return j;
        }

        private static void NeedRp(int id) { if (!Ev.IsRp(ModeOf(id))) throw new RpcHost.UserError(L.T("I lavori ci sono solo nel Full RP e nel Semi RP")); }
        private static void NeedFree(int id) { if (GetStateBagValue("player:" + id, Ev.BagJail) as object is bool jailed && jailed) throw new RpcHost.UserError(L.T("Sei in cella")); }

        /// <summary>Per gli eventi: un "no" diventa una notifica.</summary>
        private void Safe(int id, Action run)
        {
            try { run(); }
            catch (RpcHost.UserError e) { Ui.Notify(Players[id], "warn", e.Message); }
        }

        private void Assign(int id, string job, int grade, int done) => TriggerEvent(Ev.LJob, Token.Get(), id, job, grade, done);

        private string List(int id)
        {
            var mine = _book.Get(JobId(id));
            int grade = GradeOf(id);
            float k = _book.MultiplierOf(ModeOf(id));
            return Json.Obj("rp", Ev.IsRp(ModeOf(id)), "near", NearCenter(id), "duty", _on.ContainsKey(id), "job", mine == null ? null : mine.Id, "grade", grade,
                "done", Conv.Long(Bag(id, Ev.BagJobDone)), "stash", mine != null && mine.StashSlots > 0 && grade >= mine.StashGrade, "boss", mine != null && !mine.Open && grade == mine.Boss,
                "jobs", Json.Arr(_book.Jobs.Values.Select(j => Json.Obj("id", j.Id, "label", j.Label, "desc", j.Desc, "open", j.Open, "kind", j.Kind.ToString().ToLowerInvariant(),
                    "pay", j.Pay(j.PayStop, 0, k), "km", j.Pay(j.PayKm, 0, k), "end", j.Pay(j.PayEnd, 0, k), "workers", _on.Values.Count(w => w.Job == j),
                    "every", j.WageSeconds, "cassa", j.Cash, "cashGrade", j.CashGrade, "salary", j.Salary,
                    "grades", Json.Arr(j.Grades.Select(g => Json.Obj("name", g.Name, "wage", (int)(g.Wage * k), "bonus", g.Bonus, "needs", g.Needs)))))));
        }

        private bool NearCenter(int id) => _book.Centers.Any(c => c.Distance(Here(id)) <= CenterDistance);

        // ================================================================== assunzioni
        private void Take(int id, string job)
        {
            NeedRp(id);
            var j = _book.Get(job);
            if (j == null) throw new RpcHost.UserError(L.T("Lavoro sconosciuto"));
            if (JobId(id) == j.Id) throw new RpcHost.UserError(L.T("Lavori già qui"));
            if (!j.Open) throw new RpcHost.UserError(L.T("Qui assume solo il {0}", j.At(j.Boss).Name));
            if (!NearCenter(id)) throw new RpcHost.UserError(L.T("Vai al centro impiego: è segnato sulla mappa"));
            End(id, null);
            Assign(id, j.Id, 0, 0);
            Ui.Notify(Players[id], "ok", L.T("Assunto: {0}. Vai in sede per iniziare il turno", j.Label));
        }

        /// <summary>Deposito comune dei colleghi: si apre dal menu dei lavori, in sede.</summary>
        private void OpenStash(int id)
        {
            NeedRp(id);
            var j = Need(id);
            if (j.StashSlots == 0) throw new RpcHost.UserError(L.T("Questo lavoro non ha un deposito"));
            if (GradeOf(id) < j.StashGrade) throw new RpcHost.UserError(L.T("Lo apre solo chi è almeno {0}", j.At(j.StashGrade).Name));
            if (j.Base.Distance(Here(id)) > BaseDistance) throw new RpcHost.UserError(L.T("Il deposito è in sede: è segnata sulla mappa"));
            TriggerEvent(Ev.LStash, Token.Get(), id, "job:" + j.Id, L.T("Deposito {0}", j.Label), j.StashSlots, j.StashKg * 1000);
        }

        /// <summary>Il capo assume, promuove o licenzia chi gli sta vicino. s = hire | up | fire, n = id del giocatore.</summary>
        private string Staff(int id, string action, int target)
        {
            NeedRp(id);
            var j = Need(id);
            if (j.Open || GradeOf(id) != j.Boss) throw new RpcHost.UserError(L.T("Può farlo solo il capo"));
            if (target == id || !Srv.Online(target) || ModeOf(target) != ModeOf(id) || Here(target).Distance(Here(id)) > 10f) throw new RpcHost.UserError(L.T("Il giocatore deve essere vicino a te"));
            bool ours = JobId(target) == j.Id;
            int grade = GradeOf(target);
            if (action == "hire")
            {
                if (JobId(target) != "") throw new RpcHost.UserError(L.T("Ha già un lavoro: prima deve licenziarsi"));
                Assign(target, j.Id, 0, 0);
                Ui.Notify(Players[target], "ok", L.T("Sei stato assunto: {0}", j.Label));
            }
            else if (action == "up")
            {
                if (!ours || grade >= j.Boss) throw new RpcHost.UserError(L.T("Non si può promuovere"));
                Assign(target, j.Id, grade + 1, (int)Conv.Long(Bag(target, Ev.BagJobDone)));
                Ui.Announce(Players[target], j.At(grade + 1).Name, L.T("Promozione: {0}", j.Label), 4000, "level");
            }
            else if (action == "fire")
            {
                if (!ours || grade >= j.Boss) throw new RpcHost.UserError(L.T("Non si può licenziare"));
                End(target, null);
                Assign(target, "", 0, 0);
                Ui.Notify(Players[target], "warn", L.T("Sei stato licenziato"));
            }
            else throw new RpcHost.UserError(L.T("Richiesta sconosciuta"));
            Audit.Log(id, "lavoro:staff", action + " #" + target + " (" + j.Id + ")");
            return "{}";
        }

        private void Command(int src, List<object> args)
        {
            string m;
            try { m = SetJob(src, args); }
            catch (RpcHost.UserError e) { m = e.Message; }
            Log(m);
            if (src > 0) Ui.Notify(Players[src], "info", m);
        }

        private string SetJob(int src, List<object> args)
        {
            int grade = 0;
            string name = args.Count > 1 ? args[1].ToString().ToLowerInvariant() : "";
            if (args.Count < 2 || !int.TryParse(args[0].ToString(), out int id) || !Srv.Online(id) || (args.Count > 2 && !int.TryParse(args[2].ToString(), out grade)))
            throw new RpcHost.UserError(L.T("Uso: lavoro <id> <{0}|nessuno> [grado, da 0]", string.Join("|", _book.Jobs.Keys)));
            var j = _book.Get(name);
            if (j == null && name != "nessuno" && name != "none") throw new RpcHost.UserError(L.T("Lavoro sconosciuto: {0}", name));
            if (j != null && (grade < 0 || grade > j.Boss)) throw new RpcHost.UserError(L.T("Gradi di {0}: da 0 a {1}", j.Label, j.Boss));
            End(id, null);
            Assign(id, j == null ? "" : j.Id, grade, 0);
            if (JobId(id) != (j == null ? "" : j.Id)) throw new RpcHost.UserError(L.T("{0} non ha ancora scelto il personaggio", Srv.NameOf(id)));
            string detail = Srv.NameOf(id) + " -> " + (j == null ? L.T("nessun lavoro") : L.T("{0} grado {1}", j.Id, grade));
            if (src > 0) Audit.Log(src, "comando:lavoro", detail); else Audit.Log("console", "comando:lavoro", detail);
            return Srv.NameOf(id) + ": " + (j == null ? L.T("nessun lavoro") : j.Label + ", " + j.At(grade).Name);
        }

        // ================================================================== turno
        private void Toggle(int id)
        {
            NeedRp(id);
            var j = Need(id);
            if (_on.ContainsKey(id)) { End(id, L.T("Turno finito")); return; }
            long now = GetGameTimer();
            if (_lastSwitch.TryGetValue(id, out long last) && now - last < 5000) throw new RpcHost.UserError(L.T("Aspetta qualche secondo"));
            if (j.Base.Distance(Here(id)) > BaseDistance) throw new RpcHost.UserError(L.T("Il turno si inizia in sede: è segnata sulla mappa"));
            _lastSwitch[id] = now;
            var w = new Worker { Id = id, Job = j, Mode = ModeOf(id), Shift = new Shift(j, _rng) };
            _on[id] = w;
            Players[id].State.Set(Ev.BagDuty, true, true);
            if (j.ServiceWeapons.Length > 0 || j.ServiceArmor > 0) Players[id].TriggerEvent(Ev.CLoadout, j.ServiceWeapons, j.ServiceArmor);
            if (j.Car.Length > 0) w.Vehicle = Garage.Give(Players[id], j.Car, new Spot(j.CarSpot.X, j.CarSpot.Y, j.CarSpot.Z, j.CarSpot.H), veh => _on.TryGetValue(id, out var x) && x == w && w.Vehicle == veh);
            Ui.Announce(Players[id], j.Label, L.T("Turno iniziato: {0}", j.At(GradeOf(id)).Name), 3000, "enter");
            Give(w);
        }

        private void End(int id, string why)
        {
            if (!_on.TryGetValue(id, out var w)) return;
            _on.Remove(id);
            Garage.Delete(w.Vehicle);
            if (!Srv.Online(id)) return;
            if (w.Job.ServiceWeapons.Length > 0)
                foreach (string token in w.Job.ServiceWeapons.Split(','))
                {
                    var wp = token.Split(':');
                    if (wp.Length == 2) Players[id].TriggerEvent(Ev.CWeapon, wp[0], -1);
                }
            _lastSos.Remove(id);
            Players[id].State.Set(Ev.BagDuty, false, true);
            Players[id].TriggerEvent("ench_jobs:client:step", 0);
            Ui.ClearMatch(Players[id]);
            if (why != null) Ui.Notify(Players[id], "info", why);
        }

        /// <summary>Prossimo compito: lo manda al client e mostra il riquadro in alto a sinistra.</summary>
        private void Give(Worker w)
        {
            var me = Here(w.Id);
            var step = w.Shift.Next(me);
            w.StepId = ++_stepId;
            w.StepStart = GetGameTimer();
            w.StepFrom = me;
            if (step == null) { Ui.Push(Players[w.Id], Json.Obj("action", "match", "match", new Json.Raw(Json.Obj("title", w.Job.Label, "sub", L.T("In turno"), "seconds", -1, "rows", new Json.Raw("[]"))))); return; }
            string text = step.Kind == StepKind.BackToBase ? L.T("Torna in sede: giro completato")
                : step.Kind == StepKind.Pickup ? L.T("Vai a prendere il cliente")
                : step.Kind == StepKind.Dropoff ? L.T("Porta il cliente a destinazione")
                : step.Of > 0 ? L.T("{0} {1} di {2}", w.Job.TaskLabel, step.Number, step.Of) : w.Job.TaskLabel;
            Players[w.Id].TriggerEvent("ench_jobs:client:step", w.StepId, (int)step.Kind, step.At.X, step.At.Y, step.At.Z, text, w.Job.ActionSeconds, w.Job.Scenario, w.Job.Scene, w.Job.Color);
            Ui.Push(Players[w.Id], Json.Obj("action", "match", "match", new Json.Raw(Json.Obj("title", w.Job.Label, "sub", text, "seconds", -1, "rows", new Json.Raw("[]")))));
        }

        private void Done(int id, int stepId)
        {
            if (!_on.TryGetValue(id, out var w) || w.StepId != stepId || w.Shift.Now == null) return;
            var step = w.Shift.Now;
            var me = Here(id);
            // Posizione e tempo li misura il server: un client modificato non puo' completare compiti da lontano o all'istante.
            bool byCar = step.Kind == StepKind.Pickup || step.Kind == StepKind.Dropoff;
            float road = Math.Max(0f, w.StepFrom.Distance(step.At) - StepDistance);
            float least = road / MaxSpeed + (step.Kind == StepKind.Stop || step.Kind == StepKind.Call ? w.Job.ActionSeconds : 0) - 1f;
            if (GetEntityHealth(GetPlayerPed(id.ToString())) <= 100) return;
            if (step.At.Distance(me) > StepDistance || (GetGameTimer() - w.StepStart) / 1000f < least) throw new RpcHost.UserError(L.T("Non sei ancora arrivato"));
            if (byCar && w.Vehicle != 0 && GetVehiclePedIsIn(GetPlayerPed(id.ToString()), false) != w.Vehicle) throw new RpcHost.UserError(L.T("Usa l'auto di servizio"));

            int grade = GradeOf(id);
            int pay = w.Job.Pay(step.Pay, grade, _book.MultiplierOf(w.Mode));
            TriggerEvent(Ev.LWage, Token.Get(), id, pay, step.Kind == StepKind.BackToBase ? L.T("Giro completato") : w.Job.TaskLabel == L.T("Compito") ? w.Job.Label : w.Job.TaskLabel);
            if (step.Counts) Count(w, grade);
            Give(w);
        }

        private void Count(Worker w, int grade)
        {
            int done = (int)Conv.Long(Bag(w.Id, Ev.BagJobDone)) + 1, now = w.Job.Promote(grade, done);
            Assign(w.Id, w.Job.Id, now, done);
            TriggerEvent(Ev.LXp, Token.Get(), w.Id, 15, w.Job.Label, false, 0);
            if (now > grade) Ui.Announce(Players[w.Id], w.Job.At(now).Name, L.T("Promozione: {0}", w.Job.Label), 4000, "level");
        }

        // ================================================================== medici
        private void CallMedics(int victim, string mode)
        {
            var v = Here(victim);
            foreach (var w in _on.Values.Where(w => w.Job.Revives && w.Mode == mode && w.Id != victim))
            {
                Players[w.Id].TriggerEvent("ench_jobs:client:call", v.X, v.Y, v.Z);
                Ui.Notify(Players[w.Id], "warn", L.T("Giocatore a terra: posizione segnata sulla mappa"));
            }
        }

        private void Revive(int id, int target)
        {
            if (!_on.TryGetValue(id, out var w) || !w.Job.Revives || target == id || !Srv.Online(target)) return;
            if (ModeOf(target) != w.Mode || Here(target).Distance(Here(id)) > ReviveDistance || GetEntityHealth(GetPlayerPed(target.ToString())) > 100) throw new RpcHost.UserError(L.T("Non puoi soccorrerlo"));
            TriggerEvent(Ev.LRevive, Token.Get(), target);
            TriggerEvent("nexo:playerRevived", target, id);
            // Lo stesso paziente paga una volta ogni 10 minuti: niente morti finte per fare soldi.
            string key = id + ">" + target;
            long now = GetGameTimer();
            if (_revived.TryGetValue(key, out long last) && now - last < 600000) return;
            _revived[key] = now;
            int grade = GradeOf(id);
            TriggerEvent(Ev.LWage, Token.Get(), id, w.Job.Pay(w.Job.PayStop * 2, grade, _book.MultiplierOf(w.Mode)), L.T("Soccorso"));
            Count(w, grade);
        }

        /// <summary>Chiamata di soccorso (/soccorso o ems:call): avvisa e segna sulla mappa i medici in turno.</summary>
        private void Sos(int id)
        {
            string mode = ModeOf(id);
            if (!Ev.IsRp(mode)) throw new RpcHost.UserError(L.T("Il soccorso è solo nel Full RP e nel Semi RP"));
            long now = GetGameTimer();
            if (_lastSos.TryGetValue(id, out long last) && now - last < 30000) throw new RpcHost.UserError(L.T("Hai già chiamato i soccorsi da poco"));
            var medics = _on.Values.Where(w => w.Job.Revives && w.Mode == mode && w.Id != id).ToList();
            if (medics.Count == 0) throw new RpcHost.UserError(L.T("Nessun medico in turno"));
            _lastSos[id] = now;
            var at = Here(id);
            foreach (var w in medics)
            {
                Players[w.Id].TriggerEvent("ench_jobs:client:call", at.X, at.Y, at.Z);
                Ui.Notify(Players[w.Id], "warn", L.T("Chiamata di soccorso: posizione segnata sulla mappa"));
            }
            Ui.Notify(Players[id], "ok", L.T("Soccorso chiamato: {0}{1}", medics.Count, (medics.Count == 1 ? L.T(" medico avvisato") : L.T(" medici avvisati"))));
        }

        /// <summary>Guarigione di un ferito vivo vicino (ems:heal): paga una volta ogni 5 minuti per coppia medico-paziente.</summary>
        private void Heal(int id, int target)
        {
            if (!_on.TryGetValue(id, out var w) || !w.Job.Revives || target == id || !Srv.Online(target)) throw new RpcHost.UserError(L.T("Non puoi curarlo"));
            if (ModeOf(target) != w.Mode || Here(target).Distance(Here(id)) > ReviveDistance) throw new RpcHost.UserError(L.T("Non puoi curarlo"));
            int hp = GetEntityHealth(GetPlayerPed(target.ToString()));
            if (hp <= 100) throw new RpcHost.UserError(L.T("È a terra: usa rianima"));
            if (hp >= 200) throw new RpcHost.UserError(L.T("Non ha bisogno di cure"));
            string key = id + ">" + target;
            long now = GetGameTimer();
            bool fresh = !_healed.TryGetValue(key, out long last) || now - last >= 300000;
            if (fresh) _healed[key] = now;
            Players[target].TriggerEvent(Ev.CHeal);
            Ui.Notify(Players[id], "ok", L.T("Hai curato {0}", Srv.NameOf(target)));
            if (fresh) TriggerEvent(Ev.LWage, Token.Get(), id, w.Job.Pay(w.Job.PayStop, GradeOf(id), _book.MultiplierOf(w.Mode)), L.T("Cura"));
        }

        // ================================================================== ogni secondo
        private async Task SecondTick()
        {
            await Delay(1000);
            On.Try("secondo", () =>
            {
                if (_ticks++ % 5 == 0) _rpc.Announce();
                foreach (var w in _on.Values.ToArray())
                {
                    if (!Srv.Online(w.Id) || ModeOf(w.Id) != w.Mode) { End(w.Id, null); continue; }
                    w.Seconds++;
                    if (!w.Job.Salary || w.Seconds % Math.Max(60, w.Job.WageSeconds) != 0) continue;
                    TriggerEvent(Ev.LWage, Token.Get(), w.Id, (int)(w.Job.At(GradeOf(w.Id)).Wage * _book.MultiplierOf(w.Mode)), L.T("Stipendio"));
                }
            });
        }
    }
}
