namespace CyclingSimulator.Core;

// Signed travel from the hoods. The hands move in succession, including
// when the road changes direction in the middle of a transfer.
public sealed class HandPlacement
{
    public double Left { get; private set; }
    public double Right { get; private set; }
    public double LeftTail { get; private set; }
    public double RightTail { get; private set; }
    private bool tail;
    private double tailHeld;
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
        // Slide back one hand at a time on shallow descents.
        bool relaxed=next==-1 && grade>(tail ? -4.25 : -3.75) && speed>9;
        tailHeld=relaxed==tail ? 0 : tailHeld+dt;
        if(tailHeld>=.65 || standing || !riding) { tail=relaxed; tailHeld=0; }
        double end=target==-1 && tail && Left==-1 && Right==-1 ? 1 : 0;
        double Slide(double x)=>x+Math.Clamp(end-x,-dt/.42,dt/.42);
        if(LeftTail!=end) {LeftTail=Slide(LeftTail);return;}
        if(RightTail!=end) {RightTail=Slide(RightTail);return;}
        // Never jump directly from tops to drops, even over a sharp crest.
        int stop=target*Left<0 || target*Right<0 ? 0 : target;
        double Move(double v)=>v+Math.Clamp(stop-v,-dt/.58,dt/.58);
        if(Left!=Math.Truncate(Left)) Left=Move(Left);
        else if(Right!=Math.Truncate(Right)) Right=Move(Right);
        else if(Left!=stop) Left=Move(Left);
        else Right=Move(Right);
    }
}
