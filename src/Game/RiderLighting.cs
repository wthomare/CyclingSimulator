using CyclingSimulator.Core;
using Godot;

internal partial class RiderLighting : Node3D
{
    internal const uint SubjectLayer = 2;
    private readonly SpotLight3D portal = new();
    private readonly SpotLight3D key = new();
    // Keep a fixed key bearing through bends.
    private static readonly Vector3 SunOffset = new(3.0f, 3.9f, -1.86f);
    private double[] portalAngles = [];

    public void Configure(Node3D gates)
    {
        portalAngles = gates.GetChildren().OfType<Node3D>()
            .Select(gate => Math.Atan2(gate.Position.X, gate.Position.Z)).ToArray();

        // A single short-range shadow map grounds both tyres on the road.
        key.Name = "Sunlight";
        key.LightColor = new("#a3ddff");
        key.LightEnergy = 3.1f;
        key.SpotRange = 8;
        key.SpotAngle = 32;
        key.ShadowCasterMask = SubjectLayer;
        key.SpotAttenuation = .95f;
        key.LightCullMask = 3;
        key.ShadowEnabled = true;
        key.ShadowBias = .018f;
        key.ShadowNormalBias = .5f;
        AddChild(key);

        var edge = new SpotLight3D {
            Name = "CoolEdge", Position = new(1.4f, 1.8f, .95f), LightColor = new("#48c7ef"),
            LightEnergy = 2.45f, SpotRange = 5, SpotAngle = 53, LightCullMask = SubjectLayer
        };
        Aim(edge, new(0, .85f, 0));
        AddChild(edge);
        var back=new SpotLight3D {
            Name="AmberRim",Position=new(-1.6f,1.9f,-1.3f),LightColor=new("#ff9160"),
            LightEnergy=4.2f,SpotRange=4,SpotAngle=52,LightCullMask=SubjectLayer
        };
        Aim(back,new(0,.96f,0));
        AddChild(back);

        portal.Name = "PortalReflection";
        portal.LightColor = new("#8de8ff");
        portal.SpotRange = 7;
        portal.SpotAngle = 55;
        portal.LightCullMask = SubjectLayer;
        AddChild(portal);
        Travel(0);
    }

    // One dynamic map for the bike and rider only. The road receives it without
    // drawing the entire surrounding route into the light's depth pass.
    public void Shadows(int quality)
    {
        key.ShadowEnabled=quality>0;
        key.ShadowBlur=quality==2 ? 1.15f : .76f;
        key.SpotAngle=quality==2 ? 36 : 32;
    }
    internal void Daylight(float day,float storm)
    {
        key.LightColor=new Color("#d2e7ff").Lerp(new Color("#fff1da"),day*(1-.38f*storm));
    }

    public void Tint(Color colour) => portal.LightColor=colour.Lerp(Colors.White,.36f);

    private static void Aim(SpotLight3D light, Vector3 target) =>
        light.Basis = Basis.LookingAt(target - light.Position, Vector3.Up);

    public void Travel(double metres,double? nearby=null)
    {
        key.Position = GlobalBasis.Inverse() * SunOffset;
        double angle = metres / CircuitPosition.Radius;
        double weightedDistance = 0;
        float weightSum = 0, unlit = 1;
        for (int i=0;i<(nearby.HasValue ? 1 : portalAngles.Length);i++)
        {
            double ahead = nearby ?? Math.IEEERemainder(portalAngles[i] - angle, Math.Tau) * CircuitPosition.Radius;
            if (Math.Abs(ahead) >= 6) continue;
            float weight = 1 - Mathf.SmoothStep(0, 6, (float)Math.Abs(ahead));
            weightedDistance += ahead * weight;
            weightSum += weight;
            unlit *= 1 - weight;
        }
        // Soft overlapping pools. The highlight travels from the visor to the rear pockets.
        float influence = 1 - unlit;
        // The same shadow map follows the shifting key under each lit rib.
        key.Position=key.Position.Lerp(new Vector3(-1.6f,4.4f,1.2f),influence*.69f);
        Aim(key,new(0,.5f,0));
        key.LightEnergy=3.1f+influence*2.2f;
        portal.LightEnergy = 7.5f * influence;
        portal.Visible = influence > .002f;
        if (portal.Visible)
        {
            float distance = (float)(weightedDistance / weightSum);
            portal.Position = new(-.75f, 2.9f, -distance * .55f);
            Aim(portal, new(0, .85f, 0));
        }
    }
}
