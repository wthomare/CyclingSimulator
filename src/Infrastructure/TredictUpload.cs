using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;

namespace CyclingSimulator.Infrastructure;

public sealed record UploadResult(string State, string? RemoteId = null, TimeSpan? RetryAfter = null,string? UploadId=null);
public sealed class TredictUpload(HttpClient client)
{
    public async Task<UploadResult> Send(Transfer job, string token, CancellationToken ct)
    {
        using var form = new MultipartFormDataContent();
        form.Add(new ByteArrayContent(job.Fit),"file",job.Id + ".fit");
        form.Add(new StringContent(job.Name),"name");
        if (job.Rpe is {} rpe) form.Add(new StringContent($"Ressenti : {rpe}/10"),"notes");
        using var req = new HttpRequestMessage(HttpMethod.Post,"https://www.tredict.com/api/oauth/v2/activity/upload") { Content = form };
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer",token);
        req.Headers.Accept.ParseAdd("application/json");
        try
        {
            using var response = await client.SendAsync(req,ct);
            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden) return new("Autorisation requise");
            if(job.Attempts>=3 && ((int)response.StatusCode>=500 || (int)response.StatusCode==408)) return new("Réponse à vérifier");
            if ((int)response.StatusCode >= 500 || (int)response.StatusCode is 429 or 408)
                return new("En attente", RetryAfter: response.Headers.RetryAfter?.Delta ??
                    (response.Headers.RetryAfter?.Date - DateTimeOffset.UtcNow));
            if (!response.IsSuccessStatusCode) return new("Envoi refusé");
            using var json = JsonDocument.Parse(await response.Content.ReadAsByteArrayAsync(ct));
            var root = json.RootElement;
            if (root.ValueKind!=JsonValueKind.Object) return new("Réponse à vérifier");
            bool exists = root.TryGetProperty("error",out var error) && error.ValueKind==JsonValueKind.String && error.GetString() == "FILE_EXISTS";
            if (!exists && root.TryGetProperty("error",out _)) return new("Fichier refusé");
            if (root.TryGetProperty(exists ? "meta" : "success",out var items) && items.ValueKind == JsonValueKind.Array &&
                items.GetArrayLength() == 1 && items[0].ValueKind==JsonValueKind.Object && items[0].TryGetProperty("trainingId",out var id) &&
                id.ValueKind==JsonValueKind.String && id.GetString() is { Length: > 0 } remote)
                return new("Synchronisée",remote);
            return new("Réponse à vérifier");
        }
        catch (Exception e) when(e is JsonException or InvalidOperationException) { return new("Réponse à vérifier"); }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException) { return job.Attempts<3 ? new("En attente") : new("Réponse à vérifier"); }
    }
}
