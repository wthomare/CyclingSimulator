using System.Numerics;
using System.Security.Cryptography;

namespace CyclingSimulator.Core;

public readonly record struct Station(Vector3 Centre, Vector3 Right);
public sealed class Road
{
    private readonly Station[] rows;
    private readonly double[] forward, backward, wideForward, wideBackward, rise;
    public string Name { get; }
    public double Length { get; }
    public double Base { get; }
    public double Datum { get; }
    public double Gain { get; }
    public double PeakGrade { get; }
    public bool IsClimb => Base > 0;
    public int Steps => rows.Length-1;
    public double Spacing { get; }
    public Station this[int index] => rows[index];

    internal Road(BinaryReader file,string name,int link)
        :this(name,link,Read(file)) {}

    private static (Station[],double,double,double) Read(BinaryReader file)
    {
        int n=file.ReadInt32();
        double length=file.ReadDouble(),start=file.ReadDouble(),datum=file.ReadDouble();
        if(n is <100 or >20000 || Math.Abs(2*n-length)>=2 || start<0 || start>=length)
            throw new InvalidDataException("Dimensions de route incorrectes.");
        var stations=new Station[n+1];
        for(int i=0;i<=n;i++)
        {
            float x=file.ReadSingle(),z=file.ReadSingle(),h=file.ReadSingle();
            stations[i]=new(new(x,h,z),new(file.ReadSingle(),0,file.ReadSingle()));
        }
        return (stations,length,start,datum);
    }

    internal Road(string name,int link,(Station[],double,double,double) profile)
    {
        Name=name;
        (rows,Length,Base,Datum)=profile;
        int n=rows.Length-1;
        Spacing=Length/n;
        rise=new double[n+1];
        for(int i=1;i<=n;i++)
        {
            Gain+=Math.Max(0,rows[i].Centre.Y-rows[i-1].Centre.Y);
            rise[i]=Gain;
        }
        // Squared corner speeds. Propagate braking upstream in both directions.
        forward=new double[n+1];
        backward=new double[n+1];
        wideForward=new double[n+1];
        wideBackward=new double[n+1];
        for(int i=0;i<=n;i++)
        {
            PeakGrade=Math.Max(PeakGrade,GradeAt(i*Spacing));
            int a=Math.Max(0,i-2),b=Math.Min(n,i+2);
            double bend=Vector3.Distance(rows[b].Right,rows[a].Right)/((b-a)*Spacing);
            var surface=RoadDynamics.Surface(link,i*Spacing);
            double squared=bend==0 ? double.PositiveInfinity : 3.5/bend;
            forward[i]=backward[i]=squared*RoadDynamics.Grip(surface,false);
            wideForward[i]=wideBackward[i]=squared*RoadDynamics.Grip(surface,true);
        }
        for(int i=n-1;i>=0;i--)
        {
            void Brake(double[] limits,int index,int sign,bool wide)
            {
                double grip=RoadDynamics.Grip(RoadDynamics.Surface(link,index*Spacing),wide);
                limits[index]=Math.Min(limits[index],limits[index+sign]+6*Spacing*grip);
            }
            Brake(forward,i,1,false);
            Brake(backward,n-i,-1,false);
            Brake(wideForward,i,1,true);
            Brake(wideBackward,n-i,-1,true);
        }
    }

    private int Index(double s) => Math.Clamp((int)(s/Spacing),0,Steps-1);
    public Station At(double s)
    {
        int i=Index(s);
        float t=(float)Math.Clamp(s/Spacing-i,0,1);
        return new(Vector3.Lerp(rows[i].Centre,rows[i+1].Centre,t),
            Vector3.Normalize(Vector3.Lerp(rows[i].Right,rows[i+1].Right,t)));
    }
    // Simulation needs only the altitude. Keep the same interpolation as At
    // without building and normalizing the lateral frame at every substep.
    internal double HeightAt(double s)
    {
        int i=Index(s);
        float t=(float)Math.Clamp(s/Spacing-i,0,1);
        return Vector3.Lerp(rows[i].Centre,rows[i+1].Centre,t).Y;
    }
    public double GradeAt(double s)
    {
        int i=Index(s);
        double rise=(rows[i+1].Centre.Y-rows[i].Centre.Y)/Spacing;
        return rise*100/Math.Sqrt(1-rise*rise);
    }
    public double AscentTo(double s)
    {
        int i=Index(s);
        return rise[i]+(rise[i+1]-rise[i])*Math.Clamp(s/Spacing-i,0,1);
    }
    internal double CornerLimit(double s,int sign,bool wide)
    {
        // Braking distance is linear in v². Avoid a speed step at every 2 m station.
        int i=Index(s);
        var limits=wide ? (sign>0 ? wideForward : wideBackward) : (sign>0 ? forward : backward);
        double a=limits[i], b=limits[i+1];
        if(!double.IsFinite(a) || !double.IsFinite(b)) return Math.Sqrt(Math.Min(a,b));
        return Math.Sqrt(a+(b-a)*Math.Clamp(s/Spacing-i,0,1));
    }
}

public sealed record Itinerary(string Name,string Detail,int[] Links)
{
    public double Length => Links.Sum(i=>RoadBook.Roads[i].Length-RoadBook.Roads[i].Base);
    public double Gain => Links.Sum(i=>RoadBook.Roads[i].Gain);
}

public static class RoadBook
{
    private static readonly string[] Names=["Lagune","Plateau","Balcon","Estuaire",
        "Corniche","Trois bosses","La Crête","Les Dunes","Alpe d’Huez","Mont Ventoux","Tourmalet","Galibier",
        "Le Détroit","La Digue","Les Salines","Les Prés","L’Orée","Les Vallons",
        "La Selle","Les Lacets","Cinq Cols","Le Seuil","La Brèche","Les Balcons",
        "Le Lagon","Les Douze","Les Géants","Les Falaises"];
    public static readonly IReadOnlyList<Road> Roads=Read();
    public static readonly IReadOnlyList<Itinerary> Routes = [
        new("Grand anneau","Les quatre rives · roulant",[0,1,2,3]),
        new("Corniche","Montée régulière puis retour par les rives",[4,1,2,3]),
        new("Ressacs","Trois efforts courts sur le plateau",[0,5,2,3]),
        new("Ligne de crête","Un mur sur le versant sud",[0,1,6,3]),
        new("Double vague","Relances et descentes autour des dunes",[4,1,2,7]),
        new("Haute tension","Les quatre variantes intérieures",[4,5,6,7]),
        new(Names[8],"Bourg-d’Oisans · D211",[8]),
        new(Names[9],"Bédoin · D974",[9]),
        new(Names[10],"Luz-Saint-Sauveur · D918",[10]),
        new(Names[11],"Col du Lautaret · D902",[11]),
        new(Names[14],"Plat intégral · endurance",[14]),
        new(Names[17],"Huit ondulations · relances",[17]),
        new(Names[20],"Cinq montées de 1,8 à 2,3 km",[20]),
        new(Names[23],"Approche plate et bosses longues",[23]),
        new("Tour des piémonts","Les quatre liaisons · sans grand col",[12,13,15,16,18,19,21,22]),
        new(Names[24],"Montée douce · 25 km de plat en altitude",[24]),
        new(Names[25],"Douze bosses en succession",[25]),
        new(Names[26],"Double ascension · deux longues descentes",[26]),
        new(Names[27],"Quatre côtes et un final plongeant",[27]),
        new("La Grande Traversée","Les quatre boucles extérieures et les piémonts",[24,13,15,25,16,18,26,19,21,27,22,12]),
        new("Néopolis · Verrières","Atrium des halles et tunnels",[UrbanRoads.East]),
        new("Néopolis · Haubans","Viaduc et quais suspendus",[UrbanRoads.West]),
        new("Néopolis · Double huit","Verrières puis Haubans",[UrbanRoads.East,UrbanRoads.West]),
        new("Néopolis · Canopée","Ascension urbaine et jardins suspendus",[UrbanRoads.Skyline])
    ];

    private static IReadOnlyList<Road> Read()
    {
        var roads=new List<Road>(Names.Length);
        Load("atlas-v2","CS05","775141B7BC1EF15EE84B3F3E219AB8D4123FEBE9ECF1DC5A3670F1E6F2815AC1",24);
        Load("atlas-v3","CS15","B48E681DD2115BE415CFF0A465FFD21006A5246FB0FF2A27545DB1ACC7D0BB67",Names.Length);
        roads.AddRange(UrbanRoads.Build(roads[0][0].Centre));
        return roads.AsReadOnly();

        void Load(string resource,string magic,string hash,int end)
        {
            using var stream=typeof(RoadBook).Assembly.GetManifestResourceStream(resource)!;
            if(Convert.ToHexString(SHA256.HashData(stream))!=hash)
            throw new InvalidDataException("Pack de routes endommagé.");
            stream.Position=0;
            using var reader=new BinaryReader(stream);
            if(new string(reader.ReadChars(4))!=magic) throw new InvalidDataException("Version de routes inconnue.");
            while(roads.Count<end) roads.Add(new Road(reader,Names[roads.Count],roads.Count));
            if(stream.Position!=stream.Length) throw new InvalidDataException("Taille de pack incorrecte.");
        }
    }
}

// Atlas v2 retains all v1 link IDs and exit indices. Nodes 0–3 are pass bases,
// 4–7 summits, 8–11 valley hubs. Each valley adds two connectors and a closed loop.
public readonly record struct Way(int Link,int Sign)
{
    public Road Road => RoadBook.Roads[Link];
    public bool Loop => Link!=UrbanRoads.Access && (Link>=24 || Link>=12 && Link%3==2);
    public int Sector => Link>=UrbanRoads.Access ? 0 : Link<12 ? Link%4 : Link>=24 ? Link-24 : (Link-12)/3;
    public int End => Link switch {
        UrbanRoads.Access => Sign>0 ? UrbanRoads.Plaza : 0,
        UrbanRoads.East or UrbanRoads.West or UrbanRoads.Skyline => UrbanRoads.Plaza,
        <8 => (Sector+(Sign>0 ? 1 : 0))%4,
        <12 => Sign>0 ? 4+Sector : Sector,
        _ when Loop => 8+Sector,
        _ when Link%3==0 => Sign>0 ? 8+Sector : Sector,
        _ => Sign>0 ? (Sector+1)%4 : 8+Sector
    };
    public double Entry => Sign>0 ? 0 : Road.Length;
    public Way Reverse => new(Link,-Sign);
    public override string ToString() => Road.Name;
}

// Older checkpoints omit Stops. The implicit struct constructor would leave it null.
[method: System.Text.Json.Serialization.JsonConstructor]
public readonly record struct Navigation(int Route,int Link,double Offset,int Sign=1,int Choice=-1,int Orbit=1,int? Goal=null,string Stops="")
{
    public Way Way() => new(Link,Sign);
    public static Navigation Start(int route)
    {
        int link=RoadBook.Routes[route].Links[0];
        return link>=8 ? new(route,link,RoadBook.Roads[link].Base) : new(route,3,RoadBook.Roads[3].Length-130);
    }
    public double Remaining() => Sign>0 ? Way().Road.Length-Offset : Offset;
    public double Grade() => Sign*Way().Road.GradeAt(Offset);
    public double Height() => Way().Road.HeightAt(Offset);
    public bool Summit() => Way().Road.IsClimb && Sign>0;
    public int Options() => Way().End switch {
        UrbanRoads.Plaza => 4,
        0 when Link!=UrbanRoads.Access => Way().Road.IsClimb ? 7 : 5,
        >=8 => Way().Loop ? 4 : 3,
        _ => Summit() ? 1 : Way().Road.IsClimb ? 6 : 4
    };

    private static Way Connector(int node,int sign) =>
        sign>0 ? new(12+3*node,1) : new(13+3*((node+3)%4),-1);

    public Way Exit(int index)
    {
        if(index<0 || index>=Options()) throw new ArgumentOutOfRangeException(nameof(index));
        if(Summit()) return Way().Reverse;
        int node=Way().End;
        if(node==UrbanRoads.Plaza) return index switch {
            0 => new(UrbanRoads.East,Orbit),
            1 => new(UrbanRoads.West,Orbit),
            2 => new(UrbanRoads.Access,-1),
            _ => new(UrbanRoads.Skyline,Orbit)
        };
        if(node==0 && Link!=UrbanRoads.Access && index==Options()-1) return new(UrbanRoads.Access,1);
        if(node>=8)
        {
            int first=12+3*(node-8);
            // Append the outer circuit after all existing choices. Old
            // checkpoints may already contain an exit index at this hub.
            if(index==Options()-1) return new(24+node-8,Orbit);
            if(index==1) return new(first+2,Orbit);
            int sign=index==0 ? Orbit : -Orbit;
            return sign>0 ? new(first+1,1) : new(first,-1);
        }
        if(!Way().Road.IsClimb)
        {
            if(index==2) return new(8+node,1);
            if(index==3) return Connector(node,Orbit);
        }
        if(index>=4) return Connector(node,index==4 ? Orbit : -Orbit);
        int direction=index>=2 ? -Orbit : Orbit;
        int sector=direction>0 ? node : (node+3)%4;
        return new(sector+4*(index%2),direction);
    }

    public int Default()
    {
        if(Summit()) return 0;
        var way=Way();
        int node=way.End;
        var links=RoadBook.Routes[Route].Links;
        if(node==UrbanRoads.Plaza)
        {
            if(Goal!=null) return 2;
            if(Link==UrbanRoads.Access) return 0;
            if(Link==UrbanRoads.Skyline) return 3;
            if(links.Length==2 && links[0]==UrbanRoads.East) return Link==UrbanRoads.East ? 1 : 0;
            return Link==UrbanRoads.West ? 1 : 0;
        }
        if(node>=8)
        {
            if(!way.Loop) return Goal==null && links.Length==12 ? Options()-1 : 0;
            if(Goal is int target)
            {
                int clockwise=(target-8-way.Sector+4)%4;
                return (clockwise is 1 or 2 ? 1 : -1)==Orbit ? 0 : 2;
            }
            return links.Length==1 && links[0]==Link ? Link>=24 ? Options()-1 : 1 : 0;
        }
        if(Goal is int goal)
        {
            if(way.Road.IsClimb)
                return (node+Orbit+4)%4==goal-8 || (node+2)%4==goal-8 ? 4 : 5;
            return node==goal-8 ? 2 : 3;
        }
        if(links.Length is 8 or 12) return way.Road.IsClimb ? 4 : 3;
        return links.Length==4 && links[Exit(0).Link]>=4 ? 1 : 0;
    }
    public Way Next() => Exit(Choice<0 ? Default() : Choice);
    public Navigation Turn() => this with { Sign=-Sign,Orbit=Way().Road.IsClimb ? Orbit : -Sign,Choice=-1,Goal=null,Stops="" };
    public Navigation GuideTo(int? target) =>
        target is null || (target is >=8 and <12 && target!=Link) ? this with { Goal=target,Choice=-1,Stops="" } : this;
    // Each digit identifies one of the four immutable pass links (8..11).
    public Navigation AppendPass(int link)
    {
        if(link is <8 or >11 || link==Goal || Stops.Contains((char)('0'+link-8)) || link==Link) return this;
        return Goal is null ? GuideTo(link) : this with {Stops=Stops+(char)('0'+link-8)};
    }
    public Navigation UndoPass() => Stops.Length==0 ? GuideTo(null) : this with {Stops=Stops[..^1]};
    public Navigation Select(int choice)
    {
        if(choice<0 || choice>=Options() || Summit() || Remaining()>250) return this;
        return (choice==Default() ? this : GuideTo(null)) with { Choice=choice };
    }
    public Navigation Travel(double distance)
    {
        if(!double.IsFinite(distance) || distance<0) throw new ArgumentOutOfRangeException(nameof(distance));
        var cursor=this;
        while(distance>=cursor.Remaining())
        {
            distance-=cursor.Remaining();
            var next=cursor.Next();
            bool reached=next.Link==cursor.Goal;
            int? pending=reached ? (cursor.Stops.Length>0 ? 8+cursor.Stops[0]-'0' : null) : cursor.Goal;
            cursor=new(Route,next.Link,next.Entry,next.Sign,-1,next.Road.IsClimb ? cursor.Orbit : next.Sign,
                pending,reached && pending!=null ? cursor.Stops[1..] : cursor.Stops);
        }
        return cursor with { Offset=cursor.Offset+distance*cursor.Sign };
    }

    public double DistanceToSummit()
    {
        if(Goal is null) return 0;
        var p=this;
        double total=0;
        for(int i=0;i<12;i++)
        {
            double length=p.Remaining();
            total+=length;
            if(p.Link==Goal && p.Sign>0) return total;
            p=p.Travel(length);
        }
        throw new InvalidOperationException("Itinéraire vers le col introuvable.");
    }

    public double Limit(BikeKit kit=BikeKit.Road)
    {
        bool wide=kit==BikeKit.Gravel;
        double limit=Way().Road.CornerLimit(Offset,Sign,wide);
        if(Remaining()>200) return limit;
        var next=Next();
        double exitSpeed=Summit() ? 0 : next.Road.IsClimb || Way().Road.IsClimb ? 4 : 7;
        exitSpeed=Math.Min(exitSpeed,next.Road.CornerLimit(next.Entry,next.Sign,wide));
        return Math.Min(limit,Math.Sqrt(exitSpeed*exitSpeed+6*Remaining()));
    }
}
