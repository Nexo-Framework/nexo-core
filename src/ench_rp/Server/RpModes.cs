using System;
using System.Collections.Generic;
using System.Linq;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>Città condivisa da Full RP e Semi RP: stessi luoghi, regole diverse. Prezzi degli oggetti in ench_core/Items.cs.</summary>
    public abstract class RpMode : ModeBase
    {
        private const int PayEverySeconds = 600;
        private Spot _arrival, _hospital;
        private readonly Dictionary<int, int> _time = new Dictionary<int, int>();

        protected RpMode(string id, string label, string desc, int bucket) : base(id, label, desc, bucket, 32, false)
        {
            var shops = new List<string>();
            var deposits = new List<string>();
            var cloth = new List<string>();
            var armories = new List<string>();
            foreach (var p in ReadData("data/citta.txt"))
            {
                if (p.Length < 2 || !Spot.TryParse(p[1], out var s)) { Log(L.T("riga non valida in citta.txt: {0}", string.Join("|", p))); continue; }
                p[0] = L.Word(p[0]);
                if (p[0] == "arrivo") _arrival = s;
                else if (p[0] == "ospedale") _hospital = s;
                else if (p[0] == "negozio") shops.Add(p[1]);
                else if (p[0] == "deposito") deposits.Add(p[1]);
                else if (p[0] == "abbigliamento") cloth.Add(p[1]);
                else if (p[0] == "armeria") armories.Add(p[1]);
            }
            if (_arrival == null || _hospital == null) throw new InvalidOperationException(L.T("data/citta.txt: servono arrivo e ospedale"));
            GlobalState.Set(Ev.GlobalShops, string.Join(";", shops), true); // lo legge anche ench_core per controllare la distanza
            GlobalState.Set(Ev.GlobalDeposits, string.Join(";", deposits), true);
            GlobalState.Set(Ev.GlobalCloth, string.Join(";", cloth), true);
            GlobalState.Set(Ev.GlobalArmories, string.Join(";", armories), true);
            OnServer.Local(EventHandlers, Ev.LRevive, a =>
            {
                if (!Members.TryGetValue(a.Int(0), out var m) || m.Alive || m.Tag <= 0) return;
                m.Tag = -m.Tag; // il risveglio in ospedale gia' in arrivo non vale piu'
                var v = Srv.Position(m.Id);
                Spawn(m, new Spot(v.X, v.Y, v.Z, 0f), 3000);
            });
            OnServer.Local(EventHandlers, Ev.LRented, a => { if (a.Str(1) == id && Members.TryGetValue(a.Int(0), out var m)) Rent(m); });
        }

        protected abstract string Car { get; }
        protected abstract int WaitSeconds { get; }
        protected abstract int Salary { get; }
        protected abstract void Cost(int id);

        internal override void OnEnter(Member m)
        {
            _time[m.Id] = 0;
            Spawn(m, m.Saved ?? _arrival, 5000);
            Ui.Announce(P(m), Title, L.T("Bentornato in città"), 3500, "enter");
        }

        protected abstract string Title { get; }

        internal override void OnSpawned(Member m) { }

        internal override void OnKilled(Member victim, Member killer, int weapon)
        {
            if (GetConvarInt("ench_rp_death", 1) == 0) return; // ci pensa uno script medico di altri
            Ui.Announce(P(victim), L.T("Sei a terra"), L.T("I soccorsi arrivano tra {0} secondi", WaitSeconds), WaitSeconds * 1000 - 500);
            victim.Tag = Math.Abs(victim.Tag) + 1;
            Hospital(victim, victim.Tag);
        }

        /// <summary>Il conto si paga solo se nessun medico arriva in tempo.</summary>
        private async void Hospital(Member m, int death)
        {
            await Delay(WaitSeconds * 1000);
            On.Try("ospedale", () =>
            {
                if (!Members.TryGetValue(m.Id, out var now) || now != m || m.Alive || m.Tag != death) return;
                m.Tag = -m.Tag;
                Cost(m.Id);
                Spawn(m, _hospital, 5000);
            });
        }

        internal override void OnLeave(Member m)
        {
            _time.Remove(m.Id);
            if (!m.Alive && m.Tag > 0) Cost(m.Id); // uscire mentre si e' a terra non fa risparmiare
        }

        protected override void OnSecond()
        {
            foreach (var m in Members.Values.ToArray())
            {
                if (!m.Alive || !_time.ContainsKey(m.Id) || ++_time[m.Id] % PayEverySeconds != 0) continue;
                // Chi e' in turno prende la paga del suo lavoro (ench_jobs), gli altri un piccolo sussidio.
                if (!(GetStateBagValue("player:" + m.Id, Ev.BagDuty) as object is bool duty && duty)) Pay(m, Salary, L.T("Sussidio"));
                Xp(m, 50, L.T("Tempo in città"));
            }
        }

        private void Rent(Member m)
        {
            var v = Srv.Position(m.Id);
            GiveVehicle(m, Car, new Spot(v.X + 2.5f, v.Y + 2.5f, v.Z, GetEntityHeading(GetPlayerPed(m.Id.ToString()))));
        }
    }

    public sealed class FullRpMode : RpMode
    {
        public FullRpMode() : base(Ev.RpFull, "Full RP", L.T("Vivi il tuo personaggio: regole severe, armi rare, morire costa caro."), 0) { }
        protected override string Title => "Full RP";
        protected override string Car => "asea";
        protected override int WaitSeconds => 30;
        protected override int Salary => 10;
        protected override void Cost(int id) => TriggerEvent(Ev.LDeathCost, Token.Get(), id, 50, 100, true);
    }

    public sealed class SemiRpMode : RpMode
    {
        public SemiRpMode() : base(Ev.RpSemi, "Semi RP", L.T("La stessa città, più libera: armi facili da trovare e si torna subito in gioco."), 610) { }
        protected override string Title => "Semi RP";
        protected override string Car => "sultan";
        protected override int WaitSeconds => 5;
        protected override int Salary => 10;
        protected override void Cost(int id) => TriggerEvent(Ev.LDeathCost, Token.Get(), id, 0, 25, false);
    }
}
