using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>Aim Lab: ognuno da solo nella sua istanza. Punteggi e record restano sul PC del giocatore e non danno soldi ne' esperienza.</summary>
    public sealed class AimlabMode : ModeBase
    {
        private readonly Spot _range = new Spot(AimlabNames.RangeX, AimlabNames.RangeY, AimlabNames.RangeZ, AimlabNames.RangeHeading);

        public AimlabMode() : base(AimlabNames.Mode, "Aim Lab", L.T("Allenamento di mira da soli: griglia, riflessi e inseguimento."), AimlabNames.BucketBase, 32, false) { }

        internal override void OnEnter(Member m)
        {
            int bucket = AimlabNames.BucketBase + m.Id;
            SetRoutingBucketEntityLockdownMode(bucket, "strict");
            SetRoutingBucketPopulationEnabled(bucket, false);
            SetPlayerRoutingBucket(m.Id.ToString(), bucket); // all'uscita lo rimette ench_core
            Spawn(m, _range, 0);
            Ui.Announce(P(m), "Aim Lab", L.T("F6 per scegliere un esercizio"), 3000, "enter");
        }

        internal override void OnSpawned(Member m) { }
        internal override void OnKilled(Member victim, Member killer, int weapon) => SpawnLater(victim, () => _range, 1500, 0);
    }
}
