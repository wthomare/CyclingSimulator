using System.Numerics;

namespace CyclingSimulator.Core.Biomechanics;

/// <summary>Positions in metres in the bicycle frame. Start is never translated to satisfy a target.</summary>
public readonly record struct LimbPose(Vector3 Start,Vector3 Joint,Vector3 End)
{
    public float Flexion => MathF.Acos(Math.Clamp(Vector3.Dot(
        Vector3.Normalize(Joint-Start),Vector3.Normalize(End-Joint)),-1,1));
}

public static class LimbSolver
{
    private static Vector3 Unit(Vector3 v,Vector3 fallback) =>
        v.LengthSquared()>1e-12f ? Vector3.Normalize(v) : fallback;

    // Project the hint onto the circle of possible middle joints. At a pole
    // singularity reuse the last plane instead of mirroring the elbow.
    public static LimbPose Solve(Vector3 start,Vector3 target,float proximal,float distal,
        Vector3 hint,Vector3 previous=default,float maxTurn=MathF.PI)
    {
        if(!(proximal>0 && distal>0)) throw new ArgumentOutOfRangeException(nameof(proximal));
        var delta=target-start;
        var axis=Unit(delta,-Vector3.UnitY);
        float reach=Math.Clamp(delta.Length(),MathF.Max(1e-6f,MathF.Abs(proximal-distal)),proximal+distal);
        float axial=(proximal*proximal-distal*distal+reach*reach)/(2*reach);
        float radius=MathF.Sqrt(MathF.Max(0,proximal*proximal-axial*axial));
        var prior=previous-Vector3.Dot(previous,axis)*axis;
        var fallback=Vector3.Cross(axis,MathF.Abs(axis.X)<.8f ? Vector3.UnitX : Vector3.UnitY);
        var normal=Unit(prior,Vector3.Normalize(fallback));
        var plane=Unit(hint-Vector3.Dot(hint,axis)*axis,normal);
        if(prior.LengthSquared()>1e-9f && maxTurn<MathF.PI)
        {
            float angle=MathF.Atan2(Vector3.Dot(axis,Vector3.Cross(normal,plane)),Vector3.Dot(normal,plane));
            plane=Vector3.Transform(normal,Quaternion.CreateFromAxisAngle(axis,Math.Clamp(angle,-maxTurn,maxTurn)));
        }
        return new(start,start+axis*axial+plane*radius,start+axis*reach);
    }

    // Bring a clavicle into reach by rotating it about the sternum. Select the
    // smallest change on the shoulder sphere that allows the elbow to bend.
    public static Vector3 Shoulder(Vector3 sternum,Vector3 shoulder,Vector3 wrist,float reach)
    {
        if(Vector3.DistanceSquared(wrist,shoulder)<=reach*reach) return shoulder;
        return Solve(sternum,wrist,Vector3.Distance(sternum,shoulder),reach,shoulder-sternum).Joint;
    }

    public static float Distance(Vector3 p,Vector3 start,Vector3 end)
    {
        var line=end-start;
        float t=Math.Clamp(Vector3.Dot(p-start,line)/MathF.Max(1e-12f,line.LengthSquared()),0,1);
        return (p-start-t*line).Length();
    }
}
