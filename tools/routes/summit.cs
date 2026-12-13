#:property PublishAot=false
#:property JsonSerializerIsReflectionEnabledByDefault=true
#:project ../../src/Infrastructure/CyclingSimulator.Infrastructure.csproj
using CyclingSimulator.Core;
using CyclingSimulator.Infrastructure;

// Create only a new disposable save. Godot will exercise the normal resume path.
string folder=Environment.GetEnvironmentVariable("CYCLINGSIMULATOR_DATA_DIR")??"";
if(!File.Exists(Path.Combine(folder,"isolated-ui-test")) || Directory.GetFileSystemEntries(folder).Length!=1)
    throw new InvalidOperationException("Expected an empty, isolated test directory with its marker.");
int route=args.Length==0 ? 9 : int.Parse(args[0]);
if(route is <6 or >9) throw new ArgumentOutOfRangeException(nameof(route));
var p=Navigation.Start(route);
var road=p.Way().Road;
double metres=p.Remaining()-14;
using var store=new RideStore(folder);
store.SaveProfile(new(175,70,"male",230,55,180));
store.Start(DateTimeOffset.UtcNow,MeasurementSource.Virtual,initial:new(metres,0,road.AscentTo(road.Length-14),p.Travel(metres)));
