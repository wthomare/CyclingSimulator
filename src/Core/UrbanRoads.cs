using System.Numerics;

namespace CyclingSimulator.Core;

public static class UrbanRoads
{
    public const int Access=28, East=29, West=30, Skyline=31, Plaza=12;
    public const int Foot=80, Summit=1830, Rise=150;

    internal static IEnumerable<Road> Build(Vector3 gate)
    {
        Vector2 start=new(gate.X,gate.Z), plaza=new(0,900);
        yield return Trace("Néopolis",Access,[start,plaza],gate.Y,_=>0);
        yield return Trace("Verrières",East,[plaza,new(137,900),new(250,859),new(301,720),
            new(510,591),new(560,435),new(710,315),new(708,40),new(570,-90),new(300,-120),
            new(180,10),new(170,225),new(288,410),new(170,605),new(80,755),plaza],
            gate.Y,s=>Ramp(s,40,248,110,-5)+Ramp(s,1100,1440,160,8));
        yield return Trace("Haubans",West,[plaza,new(-105,748),new(-208,620),new(-120,330),
            new(-160,0),new(-325,-150),new(-675,-90),new(-790,120),new(-675,388),
            new(-430,490),new(-362,700),new(-230,855),new(-110,900),plaza],
            gate.Y,s=>Ramp(s,210,680,200,11)+Ramp(s,1420,1730,140,6));
        yield return Trace("Canopée",Skyline,[plaza,new(-25,800),new(-61,620),new(-42,355),
            new(-52,100),new(-41,-120),new(-166,-263),new(-410,-349),new(-485,-523),
            new(-367,-688),new(-148,-767),new(130,-793),new(351,-692),new(453,-522),
            new(397,-352),new(190,-282),new(90,-110),new(65,130),new(101,344),
            new(60,555),new(23,800),plaza],gate.Y,SkylineHeight,mirror:true);
    }

    // Integrate a trapezoidal grade profile with level approaches at both ends.
    private static double SkylineHeight(double metres)
    {
        const double shoulder=140, run=Summit-Foot;
        double s=Math.Clamp(metres-Foot,0,run);
        double slope=Rise/(run-shoulder);
        if(s<shoulder) return slope*s*s/(2*shoulder);
        if(s>run-shoulder) return Rise-slope*(run-s)*(run-s)/(2*shoulder);
        return slope*(s-shoulder/2);
    }

    private static double Ramp(double s,double start,double descent,double run,double height)
    {
        double phase=Math.Clamp(Math.Min(s-start,descent+run-s)/run,0,1);
        return height*(1-Math.Cos(Math.PI*phase))/2;
    }

    // Sample a Catmull-Rom centreline by arc length. Separate end tangents
    // leave room for independent approaches to the central plaza.
    private static Road Trace(string name,int link,Vector2[] points,float level,Func<double,double> altitude,bool mirror=false)
    {
        var path=new List<Vector2>{points[0]};
        var distances=new List<double>{0};
        for(int i=0;i<points.Length-1;i++)
        {
            var b=points[i];
            var c=points[i+1];
            var a=i>0 ? points[i-1] : 2*b-c;
            var d=i+2<points.Length ? points[i+2] : 2*c-b;
            for(int j=1;j<=256;j++)
            {
                float t=j/256f;
                var p=b+.5f*t*(c-a+t*(2*a-5*b+4*c-d+t*(3*(b-c)+d-a)));
                distances.Add(distances[^1]+Vector2.Distance(path[^1],p));
                path.Add(p);
            }
        }
        double length=distances[^1];
        int n=(int)Math.Ceiling(length/1.99);
        var rows=new Station[n+1];
        int k=1;
        for(int i=0;i<=n;i++)
        {
            double s=length*i/n;
            while(k<path.Count-1 && distances[k]<s) k++;
            var p=Vector2.Lerp(path[k-1],path[k],(float)((s-distances[k-1])/(distances[k]-distances[k-1])));
            rows[i]=new(new(p.X,level+(float)altitude(mirror ? Math.Min(s,length-s) : s),p.Y),default);
        }
        for(int i=0;i<=n;i++)
        {
            var tangent=rows[Math.Min(i+1,n)].Centre-rows[Math.Max(i-1,0)].Centre;
            rows[i]=rows[i] with {Right=Vector3.Normalize(new(-tangent.Z,0,tangent.X))};
        }
        return new(name,link,(rows,length,0,0));
    }
}
