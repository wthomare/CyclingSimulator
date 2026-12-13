using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace CyclingSimulator.Infrastructure;

public sealed partial class TredictReadProbe
{
    // Only the fixed API paths may receive the token. Never follow a supplied URL directly.
    private static string? Next(JsonElement list)
    {
        if(!list.TryGetProperty("_links",out var links) || !links.TryGetProperty("next",out var next)
            || next.ValueKind==JsonValueKind.Null) return null;
        if(!Uri.TryCreate(next.GetProperty("href").GetString(),UriKind.Absolute,out var uri) ||
           uri.GetLeftPart(UriPartial.Path)!=new Uri(Api,"activityList").AbsoluteUri ||
           uri.Query.Length is 0 or >512 || uri.Fragment.Length!=0 ||
           uri.Query[1..].Split('&').Any(pair=>pair.Split('=')[0] is not ("pageSize" or "startDate")))
            throw new InvalidDataException();
        return "activityList"+uri.Query;
    }

    private static ImportedRide Decode(string id,JsonElement data)
    {
        static double? Number(JsonElement e,string key)=>e.TryGetProperty(key,out var v) &&
            v.ValueKind==JsonValueKind.Number && v.TryGetDouble(out double n) && n>=0 && double.IsFinite(n) ? n : null;
        if(data.GetProperty("_id").GetString()!=id || data.GetProperty("sportType").GetString()!="cycling")
            throw new InvalidDataException();
        var summary=data.GetProperty("summary");
        double duration=Number(summary,"duration") ?? throw new InvalidDataException();
        if(duration>int.MaxValue) throw new InvalidDataException();
        int seconds=(int)Math.Round(duration);
        string credit="Tredict";
        if(data.TryGetProperty("attribution",out var brand) && brand.GetString() is {Length:>0} label)
            credit+=" · "+label;
        double?[] watts=[];
        int?[] bpm=[];
        if(data.TryGetProperty("seriesSampled",out var series) && series.ValueKind==JsonValueKind.Object &&
            Number(series,"sampleSize")==1 && Number(series,"endOffset") is 0 or null &&
            Number(summary,"durationTotal") is double elapsed && elapsed==duration &&
            !summary.TryGetProperty("originalDuration",out _) && series.TryGetProperty("data",out var samples))
        {
            double?[] Series(string name)
            {
                if(!samples.TryGetProperty(name,out var values) || values.ValueKind!=JsonValueKind.Array ||
                    values.GetArrayLength()!=seconds) return [];
                return values.EnumerateArray().Select(v=>v.ValueKind==JsonValueKind.Number &&
                    v.TryGetDouble(out var value) && value is >=0 and <=3000 ? (double?)value : null).ToArray();
            }
            watts=Series("power");
            bpm=Series("heartrate").Select(v=>v is >0 and <=255 ? (int?)v : null).ToArray();
        }
        return new(id,data.GetProperty("date").GetDateTimeOffset(),credit,seconds,Number(summary,"distance"),
            summary.TryGetProperty("altitude",out var height) && height.ValueKind==JsonValueKind.Object ?
                Number(height,"ascent") : null,watts,bpm);
    }

    public async Task<(int Added,int Skipped)> ImportHistory(string token,string folder,CancellationToken cancel,
        IProgress<int>? progress=null)
    {
        var known=RideStore.Uploaded(folder);
        string cache=Directory.CreateDirectory(Path.Combine(folder,"imports")).FullName;
        int added=0,skipped=0;
        var pages=new HashSet<string>();
        async Task<JsonDocument> Fetch(string path)
        {
            await Task.Delay(250,cancel);
            using var timeout=CancellationTokenSource.CreateLinkedTokenSource(cancel);
            timeout.CancelAfter(TimeSpan.FromSeconds(30));
            using var response=await Get(path,token,timeout.Token);
            return JsonDocument.Parse(await ReadBounded(response.Content,timeout.Token));
        }
        for(string? path="activityList?pageSize=50";path!=null;)
        {
            if(!pages.Add(path)) throw new InvalidDataException();
            using var page=await Fetch(path);
            path=Next(page.RootElement);
            foreach(var item in page.RootElement.GetProperty("_embedded").GetProperty("activityList").EnumerateArray())
            {
                cancel.ThrowIfCancellationRequested();
                if(item.GetProperty("sportType").GetString()!="cycling") continue;
                string id=item.GetProperty("id").GetString() ?? "";
                if(id.Length is 0 or >200 || !id.All(c=>char.IsAsciiLetterOrDigit(c) || c is '-' or '_'))
                    throw new InvalidDataException();
                string name=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(id)));
                string file=Path.Combine(cache,name+".json");
                if(!known.Add(id) || File.Exists(file)) continue;
                ImportedRide activity;
                try
                {
                    using var detail=await Fetch("activity/"+id);
                    activity=Decode(id,detail.RootElement);
                }
                catch(Exception e) when(e is InvalidDataException or JsonException or KeyNotFoundException or
                    FormatException or HttpRequestException {StatusCode:System.Net.HttpStatusCode.NotFound})
                { skipped++; continue; }
                string temporary=file+"."+Guid.NewGuid().ToString("N")+".tmp";
                try
                {
                    await File.WriteAllBytesAsync(temporary,JsonSerializer.SerializeToUtf8Bytes(activity),cancel);
                    File.Move(temporary,file);
                }
                finally { if(File.Exists(temporary)) File.Delete(temporary); }
                added++;
                progress?.Report(added);
            }
        }
        return (added,skipped);
    }
}
