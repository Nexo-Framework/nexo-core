using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo;

/// <summary>Il portiere dell'allenamento: un personaggio solo tuo, si mette sulla traiettoria e si tuffa sui tiri.</summary>
internal sealed class KeeperBot
{
    private const string Model = "a_m_y_runner_01";
    private const double Detect = 12, MinSpeed = 8, DiveSpeed = 5.5, DiveUp = 2.2, Reach = 1.5;
    private const int DiveEvery = 2500, SaveEvery = 600;
    private int _ped, _diveAt, _saveAt, _stepAt;

    public void Remove()
    {
        if (_ped != 0 && DoesEntityExist(_ped)) DeleteEntity(ref _ped);
        _ped = 0;
    }

    public void Update(int now, int ball, Pitch pitch)
    {
        if (_ped == 0 || !DoesEntityExist(_ped)) { Create(pitch); return; }
        if (ball == 0) return;
        Vector3 b = GetEntityCoords(ball, true), v = GetEntityVelocity(ball), me = GetEntityCoords(_ped, true);
        Mark at = Pitch.Local(b.X, b.Y, b.Z), mine = Pitch.Local(me.X, me.Y, me.Z);
        double toGoal = v.X * Pitch.DX + v.Y * Pitch.DY, across = v.X * Pitch.VX + v.Y * Pitch.VY, left = pitch.HalfL - at.S;
        bool shot = toGoal > MinSpeed && left > 0 && left < Detect;

        if (shot && now >= _diveAt)
        {
            double aim = at.T + across * (left / toGoal) - mine.T; // dove passera' rispetto a me
            _diveAt = now + DiveEvery;
            if (Math.Abs(aim) > 0.7 && Math.Abs(at.T + across * (left / toGoal)) < pitch.GoalHalf + 1)
            {
                double side = Math.Sign(aim) * DiveSpeed;
                SetPedToRagdoll(_ped, 700, 900, 0, true, true, false);
                SetEntityVelocity(_ped, (float)(Pitch.VX * side), (float)(Pitch.VY * side), (float)DiveUp);
            }
        }
        else if (!shot && now >= _stepAt && !IsPedRagdoll(_ped))
        {
            // Copre lo specchio: un passo verso il lato del pallone, sempre sulla linea.
            _stepAt = now + 700;
            double t = Math.Max(-pitch.GoalHalf * 0.6, Math.Min(pitch.GoalHalf * 0.6, at.T * 0.3));
            Pitch.World(pitch.HalfL - 0.8, t, out float x, out float y);
            if (Math.Abs(mine.T - t) > 0.4 || Math.Abs(mine.S - (pitch.HalfL - 0.8)) > 0.8) TaskGoStraightToCoord(_ped, x, y, (float)Pitch.GroundZ, 2f, 3000, Pitch.HeadingBlue, 0.1f);
            else SetPedDesiredHeading(_ped, Pitch.HeadingBlue);
        }

        if (now < _saveAt || toGoal < 2 || Vector3.Distance(b, me) > Reach || !NetworkHasControlOfEntity(ball)) return;
        _saveAt = now + SaveEvery;
        SetEntityVelocity(ball, (float)(-Pitch.DX * 9 + Pitch.VX * across * 0.4), (float)(-Pitch.DY * 9 + Pitch.VY * across * 0.4), 3f);
    }

    private void Create(Pitch pitch)
    {
        uint hash = unchecked((uint)GetHashKey(Model));
        if (!HasModelLoaded(hash)) { RequestModel(hash); return; }
        Pitch.World(pitch.HalfL - 0.8, 0, out float x, out float y);
        _ped = CreatePed(4, hash, x, y, (float)Pitch.GroundZ, Pitch.HeadingBlue, false, false);
        SetModelAsNoLongerNeeded(hash);
        SetBlockingOfNonTemporaryEvents(_ped, true);
        SetEntityInvincible(_ped, true);
        SetPedCanRagdollFromPlayerImpact(_ped, false);
    }
}
