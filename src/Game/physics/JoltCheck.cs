using Godot;

// Exercised by verify_jolt.gd in the same native runtime as the game.
public partial class JoltCheck : RefCounted
{
    public bool Verify()
    {
        using var road=new JoltRoadMotor();
        using var world=new RiderWorld();
        double v=0;
        for(int i=0;i<30;i++) v=road.Integrate(v,160,80,1d/30);
        if(Math.Abs(v-2)>.0001) return false;
        v=road.Integrate(v,-90,90,.1);
        if(Math.Abs(v-1.9)>.0001) return false;
        // Intentionally drive the bottle vertically into the top tube.
        var target=DrinkMotion.Dock;
        // The side-entry mount is outside the tube. Move inwards below
        // the bar before attempting to lift through the frame.
        target.Origin=new Vector3(0,.64f,-.21f);
        for(int i=0;i<100;i++) world.Advance(target,Vector3.Right,.5f,.2f,1f/120);
        target.Origin+=Vector3.Up*.22f;
        var pose=DrinkMotion.Dock;
        for(int i=0;i<180;i++) pose=world.Advance(target,Vector3.Right,.5f,.2f,1f/120);
        GD.Print($"Jolt v={v} bank={world.Bank} blocked at y={pose.Origin.Y}");
        return Math.Abs(world.Bank-.2f)<.001f && pose.Origin.Y is >.68f and <.77f;
    }
}
