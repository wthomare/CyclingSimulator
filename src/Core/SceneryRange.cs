namespace CyclingSimulator.Core;

// Distances in world metres. Keep the 1.5 geometry budget in fallback mode.
// Labels retain their short, independent range to avoid overlapping on hairpins.
public readonly record struct SceneryRange(int Tier, bool Structures)
{
    public static SceneryRange For(int level,bool automatic,int step) =>
        automatic ? new(2-Math.Clamp(step,0,2),true)
                  : new(Math.Clamp(level,0,2),level>0);

    public float Factor => 1f + .5f*Tier;
    public float Far => 1700*Factor;
    public float FogDensity => .00043f/Factor;
    public float Road => 1450*Factor;
    public float Portal => 730*Factor;
    public float Cascade => Tier==0 ? 300 : 720*Factor;
    public float Landmark => Tier==0 ? 320 : 850*Factor;
    public float Helix => 340*Factor;
}
