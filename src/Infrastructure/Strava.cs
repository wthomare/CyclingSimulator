using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace CyclingSimulator.Infrastructure;

public sealed record StravaAccount(string ClientId,string Secret,string Access,string Refresh,long Expires,long Athlete)
{
    public override string ToString() => "Strava";
}

// A personal desktop registration. The secret never goes into the browser URL.
public sealed class Strava(HttpClient client)
{
    private const string Api="https://www.strava.com/api/v3/";
    public static string AuthorizeUrl(string clientId,int port,string state)
    {
        if(!long.TryParse(clientId,NumberStyles.None,CultureInfo.InvariantCulture,out var id) || id<=0)
            throw new InvalidDataException("Identifiant client invalide.");
        string redirect=Uri.EscapeDataString($"http://127.0.0.1:{port}/callback");
        return $"https://www.strava.com/oauth/authorize?client_id={id}&redirect_uri={redirect}&response_type=code&approval_prompt=force&scope=activity%3Awrite&state={Uri.EscapeDataString(state)}";
    }

    public static string? ReadCode(string path,string state)
    {
        if(!path.StartsWith("/callback?",StringComparison.Ordinal) || string.IsNullOrEmpty(state)) return null;
        var query=System.Web.HttpUtility.ParseQueryString(path[10..]);
        if(query["state"]!=state) return null;
        if(query["error"]!=null || query["scope"]?.Split([',',' ']).Contains("activity:write")!=true ||
            query["code"] is not {Length: >0 and <=512} code || code.Contains(','))
            throw new InvalidDataException("Accès Strava refusé. Autorise l’envoi des activités.");
        return code;
    }

    public async Task<StravaAccount> Connect(string id,string secret,Action<string> open,CancellationToken cancel)
    {
        if(string.IsNullOrWhiteSpace(secret)) throw new InvalidDataException("Renseigne ton secret client.");
        string state=Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        using var limit=CancellationTokenSource.CreateLinkedTokenSource(cancel);
        limit.CancelAfter(TimeSpan.FromMinutes(3));
        using var server=new TcpListener(IPAddress.Loopback,0) { ExclusiveAddressUse=true };
        server.Start(4);
        int port=((IPEndPoint)server.LocalEndpoint).Port;
        open(AuthorizeUrl(id,port,state));
        while(true)
        {
            using var peer=await server.AcceptTcpClientAsync(limit.Token).ConfigureAwait(false);
            using var stream=peer.GetStream();
            using var timeout=CancellationTokenSource.CreateLinkedTokenSource(limit.Token);
            timeout.CancelAfter(TimeSpan.FromSeconds(4));
            byte[] data=new byte[16384];
            int length=0;
            string? code=null;
            try
            {
                while(length<data.Length)
                {
                    int n=await stream.ReadAsync(data.AsMemory(length),timeout.Token);
                    if(n==0) break;
                    length+=n;
                    if(data.AsSpan(0,length).IndexOf("\r\n\r\n"u8)<0) continue;
                    var headers=Encoding.ASCII.GetString(data,0,length).Split("\r\n");
                    if(headers[0].Split(' ') is ["GET",var path,"HTTP/1.1"] &&
                       headers.Contains($"Host: 127.0.0.1:{port}",StringComparer.OrdinalIgnoreCase))
                        code=ReadCode(path,state);
                    break;
                }
                string body=code==null ? "Requete ignoree." : "Autorisation recue. Retourne dans CyclingSimulator pour verifier la connexion.";
                string reply="HTTP/1.1 200 OK\r\nContent-Type: text/plain\r\nCache-Control: no-store\r\nReferrer-Policy: no-referrer\r\nConnection: close\r\n\r\n"+body;
                await stream.WriteAsync(Encoding.ASCII.GetBytes(reply),timeout.Token);
            }
            catch(OperationCanceledException) when(!limit.IsCancellationRequested) { }
            catch(IOException) { }
            if(code==null) continue;
            server.Stop();
            return await Exchange(id,secret,code,null,limit.Token);
        }
    }

    public Task<StravaAccount> Refresh(StravaAccount account,CancellationToken cancel)=>
        Exchange(account.ClientId,account.Secret,account.Refresh,account.Athlete,cancel);

    private async Task<StravaAccount> Exchange(string id,string secret,string value,long? athlete,CancellationToken cancel)
    {
        using var form=new FormUrlEncodedContent(new Dictionary<string,string> {
            ["client_id"]=id,["client_secret"]=secret,
            ["grant_type"]=athlete.HasValue ? "refresh_token" : "authorization_code",
            [athlete.HasValue ? "refresh_token" : "code"]=value });
        using var response=await client.PostAsync("https://www.strava.com/oauth/token",form,cancel);
        response.EnsureSuccessStatusCode();
        using var json=JsonDocument.Parse(await response.Content.ReadAsByteArrayAsync(cancel));
        var root=json.RootElement;
        string Read(string key)=>root.GetProperty(key).GetString() is {Length:>0} v ? v : throw new InvalidDataException();
        long owner=athlete ?? root.GetProperty("athlete").GetProperty("id").GetInt64();
        long expiry=root.GetProperty("expires_at").GetInt64();
        if(owner<=0 || expiry<=DateTimeOffset.UtcNow.ToUnixTimeSeconds()) throw new InvalidDataException();
        return new(id,secret,Read("access_token"),Read("refresh_token"),expiry,owner);
    }

    public static string? ActivityUrl(string? id)=>Positive(id) ? "https://www.strava.com/activities/"+id : null;
    private static bool Positive(string? id)=>long.TryParse(id,NumberStyles.None,CultureInfo.InvariantCulture,out var number) && number>0;

    // An accepted file has an upload id. Only poll that id until the activity is created.
    public async Task<UploadResult> Send(Transfer job,string token,CancellationToken cancel)
    {
        bool poll=job.UploadId!=null;
        if(poll && !Positive(job.UploadId)) return new("Réponse à vérifier");
        using var request=new HttpRequestMessage(poll ? HttpMethod.Get : HttpMethod.Post,
            Api+"uploads"+(poll ? "/"+job.UploadId : ""));
        request.Headers.Authorization=new("Bearer",token);
        if(!poll)
        {
            var form=new MultipartFormDataContent();
            request.Content=form;
            form.Add(new ByteArrayContent(job.Fit),"file",job.Id+".fit");
            form.Add(new StringContent(job.Name),"name");
            form.Add(new StringContent("fit"),"data_type");
            form.Add(new StringContent("1"),"trainer");
            form.Add(new StringContent(job.Id),"external_id");
        }
        try
        {
            using var response=await client.SendAsync(request,cancel);
            if(response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden) return new("Autorisation requise");
            if((int)response.StatusCode==429) return new("En attente",RetryAfter:response.Headers.RetryAfter?.Delta ??
                (response.Headers.RetryAfter?.Date-DateTimeOffset.UtcNow) ?? TimeSpan.FromMinutes(15));
            if(!response.IsSuccessStatusCode)
            {
                if((int)response.StatusCode>=500 || response.StatusCode==HttpStatusCode.RequestTimeout)
                    return new(poll ? "En attente" : "Réponse à vérifier");
                return new("Envoi refusé");
            }
            using var json=JsonDocument.Parse(await response.Content.ReadAsByteArrayAsync(cancel));
            var obj=json.RootElement;
            string? Field(string key)=>obj.TryGetProperty(key,out var v) && v.ValueKind is JsonValueKind.Number or JsonValueKind.String ? v.ToString() : null;
            if(obj.TryGetProperty("error",out var error) && error.ValueKind!=JsonValueKind.Null && error.ToString().Length>0)
                return new("Réponse à vérifier");
            string? upload=Field("id_str") ?? Field("id");
            if(poll && upload!=null && upload!=job.UploadId) return new("Réponse à vérifier");
            string? activity=Field("activity_id");
            if(Positive(activity)) return new("Synchronisée",activity);
            if(Positive(upload) && job.Attempts<30)
                return new("En attente",RetryAfter:TimeSpan.FromSeconds(Math.Min(120,5+job.Attempts*5)),UploadId:upload);
            return new("Réponse à vérifier");
        }
        catch(HttpRequestException e) when(e.HttpRequestError is HttpRequestError.NameResolutionError or HttpRequestError.ConnectionError && e.InnerException is SocketException { SocketErrorCode:SocketError.ConnectionRefused or SocketError.NetworkUnreachable or SocketError.HostNotFound })
        { return new("En attente"); }
        catch(Exception e) when(e is OperationCanceledException or HttpRequestException or JsonException or InvalidOperationException)
        { return new(poll ? "En attente" : "Réponse à vérifier"); }
    }
}
