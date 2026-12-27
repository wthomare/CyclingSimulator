using CyclingSimulator.Core;
using Godot;

internal partial class Neopolis
{
    // Keep the original canal's random stream independent of the northern district.
    private void NorthernSkyline()
    {
        var random=new Random(9483);
        var lanesNorth=new List<Vector2>();
        foreach(var road in RoadBook.Roads)
            for(int i=0;i<=road.Steps;i+=3)
            {
                var p=road[i].Centre;
                if(p.Z is >-1290 and <300 && Math.Abs(p.X)<930)
                    lanesNorth.Add(new(p.X,p.Z));
            }
        var silhouettes=new List<Piece>[6];
        for(int i=0;i<6;i++) silhouettes[i]=[];
        for(int column=-12;column<=12;column++)
        for(int row=-18;row<=2;row++)
        {
            Vector2 point=new(column*62+random.Next(-8,9),row*62+random.Next(-9,10));
            if(point.LengthSquared()>1250*1250 || random.Next(6)==0) continue;
            float width=.65f+random.NextSingle()*.45f;
            float margin=37+width*20;
            if(lanesNorth.Any(p=>p.DistanceSquaredTo(point)<margin*margin)) continue;
            int family=random.Next(6);
            float height=.43f+random.NextSingle()*.77f;
            if((column+row)%5==0) height+=.52f;
            if(point.Y< -800) height*=.72f;
            var basis=Basis.Identity.Rotated(Vector3.Up,.21f*random.NextSingle()).ScaledLocal(new(width,height,width));
            silhouettes[family].Add(new(new(basis,new(point.X,0,point.Y)),
                new(random.NextSingle(),random.NextSingle(),random.NextSingle())));
        }
        for(int i=0;i<6;i++)
        {
            var mesh=GD.Load<ArrayMesh>($"res://neopolis/spire{i}.obj");
            foreach(var group in silhouettes[i].GroupBy(x=>(int)Math.Floor(x.Pose.Origin.X/420)))
            {
                var tower=Batch(mesh,glass,group.ToList());
                tower.VisibilityRangeEnd=975;
                AddChild(tower);
            }
        }
    }
}
