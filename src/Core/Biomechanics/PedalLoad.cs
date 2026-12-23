namespace CyclingSimulator.Core.Biomechanics;

/// <summary>Visual proxy, not a sensor measurement. Mean effective crank torque
/// at steady cadence, with a smooth exchange around the two dead centres.</summary>
public readonly record struct PedalLoad(float TorqueNm,float LeftShare,float RightShare,float Intensity)
{
    public const float CrankLength=.1725f;
    public static PedalLoad Estimate(float watts,float radiansPerSecond,float massKg,
        float phase,float standing,float contact)
    {
        if(!float.IsFinite(watts) || !float.IsFinite(radiansPerSecond) || !float.IsFinite(phase) ||
           !float.IsFinite(massKg) || massKg<=0 || watts<=0 || radiansPerSecond<=0 || contact<=0)
            return new(0,.5f,.5f,0);
        // Fade into the first stroke. Avoid a singularity during starts and coasting.
        float engagement=Math.Clamp(contact,0,1)*Math.Clamp(radiansPerSecond/3,0,1);
        float torque=Math.Clamp(watts,0,3000)/MathF.Max(3,radiansPerSecond)*engagement;
        float relative=torque/(massKg*9.81f*CrankLength);
        float push=MathF.Sin(phase-.17f);
        float right=.5f+.5f*push*MathF.Abs(push);
        float intensity=Math.Clamp(relative*(2.85f+.35f*Math.Clamp(standing,0,1)),0,1);
        return new(torque,1-right,right,intensity);
    }
}
