using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;

namespace CyclingSimulator.Infrastructure;

public sealed record TredictProbeResult(int CyclingCount, WorkoutFitSummary? Workout)
{
    public bool FitHeaderVerified => Workout is not null;
}

public sealed partial class TredictReadProbe(HttpClient client)
{
    private static readonly Uri Api = new("https://www.tredict.com/api/oauth/v2/");

    public async Task<TredictProbeResult> CheckAsync(string token, DateTimeOffset from, DateTimeOffset until,
        CancellationToken cancellation)
    {
        var calendar = await Calendar(token, from, until, cancellation);
        if (calendar.Length == 0) return new(0, null);
        return new(calendar.Length, WorkoutFit.Inspect(await Download(token, calendar[0].Id, cancellation), cancellation));
    }

    public sealed record Entry(string Id, DateTimeOffset Date, string Name, string? Revision = null,string? ExecutedId=null);

    public async Task<Entry[]> Calendar(string token, DateTimeOffset from, DateTimeOffset until, CancellationToken cancellation)
    {
        if (string.IsNullOrWhiteSpace(token) || until <= from) throw new ArgumentException("Paramètres du calendrier.");
        string Utc(DateTimeOffset t) => Uri.EscapeDataString(t.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", System.Globalization.CultureInfo.InvariantCulture));
        using var list = await Get($"plannedTrainingList?sportType=cycling&startDate={Utc(from)}&endDate={Utc(until)}", token, cancellation);
        using var json = JsonDocument.Parse(await ReadBounded(list.Content, cancellation));
        return json.RootElement.GetProperty("_embedded").GetProperty("plannedWorkoutList").EnumerateArray()
            .Where(item => item.GetProperty("sportType").GetString() == "cycling")
            .Select(item => new Entry(item.GetProperty("id").GetString() ?? "", item.GetProperty("date").GetDateTimeOffset(),
                item.TryGetProperty("title", out var title) ? title.GetString() ?? "Cyclisme" : "Cyclisme",
                item.TryGetProperty("updatedAt", out var revision) ? revision.GetString() : null,
                item.TryGetProperty("executedTrainingId",out var done) ? done.GetString() : null)).OrderBy(e => e.Date).ToArray();
    }

    public async Task<byte[]> Download(string token, string id, CancellationToken cancellation)
    {
        if (id.Length is 0 or > 200 || !id.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_'))
            throw new InvalidDataException("Identifiant de séance non pris en charge.");
        using var fit = await Get($"plannedTraining/file/fit/{Uri.EscapeDataString(id)}", token, cancellation);
        return await ReadBounded(fit.Content, cancellation);
    }

    private static async Task<byte[]> ReadBounded(HttpContent content, CancellationToken token)
    {
        if (content.Headers.ContentLength > WorkoutFit.MaximumBytes) throw TooLarge();
        using var stream = await content.ReadAsStreamAsync(token);
        using var copy = new MemoryStream();
        byte[] buffer = new byte[16384];
        int n;
        while ((n = await stream.ReadAsync(buffer, token)) > 0)
        {
            if (copy.Length + n > WorkoutFit.MaximumBytes) throw TooLarge();
            copy.Write(buffer, 0, n);
        }
        return copy.ToArray();
        static InvalidDataException TooLarge() => new("Réponse supérieure à la limite du banc (4 Mio).");
    }

    private async Task<HttpResponseMessage> Get(string path, string token, CancellationToken cancellation)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(Api, path));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.Accept.ParseAdd("application/json");
        var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellation);
        if (response.IsSuccessStatusCode) return response;
        HttpStatusCode status = response.StatusCode;
        response.Dispose();
        throw new HttpRequestException("Diagnostic Tredict refusé ou indisponible.", null, status);
    }
}
