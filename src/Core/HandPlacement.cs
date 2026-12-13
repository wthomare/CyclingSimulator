namespace CyclingSimulator.Core;

// Signed travel from the hoods. The hands move in succession, including
// when the road changes direction in the middle of a transfer.
public sealed class HandPlacement
{
    public double Left { get; private set; }
    public double Right { get; private set; }
    private int candidate, target;
    private double held;

    public void Advance(double grade,double speed,bool riding,bool standing,double delta)
    {
        double dt=Math.Clamp(delta,0,.1);
        int next=!riding || standing || speed<.5 ? 0 :
            grade>=2 || (candidate==1 && grade>1) ? 1 :
            grade<=-2 || (candidate==-1 && grade< -1) ? -1 : 0;
        if(next!=candidate) {candidate=next;held=0;}
        held+=dt;
        if(held>=.65 || standing || !riding) target=next;
        // Never jump directly from tops to drops, even over a sharp crest.
        int stop=target*Left<0 || target*Right<0 ? 0 : target;
        double Move(double v)=>v+Math.Clamp(stop-v,-dt/.58,dt/.58);
        if(Left!=Math.Truncate(Left)) Left=Move(Left);
        else if(Right!=Math.Truncate(Right)) Right=Move(Right);
        else if(Left!=stop) Left=Move(Left);
        else Right=Move(Right);
    }
}
