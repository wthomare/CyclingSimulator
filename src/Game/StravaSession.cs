using CyclingSimulator.Infrastructure;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Text.Json;
using Windows.Security.Cryptography.DataProtection;
using IO=System.IO;

internal sealed class StravaSession
{
    private readonly Strava api=new(TrainingPanel.Http);
    private readonly SemaphoreSlim mutex=new(1,1);
    private StravaAccount? active;
    internal long Athlete=>Volatile.Read(ref active)?.Athlete ?? 0;
    private static string Path=>IO.Path.Combine(TrainingPanel.Folder,"strava-user.bin");

    internal async Task Load(CancellationToken cancel)
    {
        if(!IO.File.Exists(Path)) return;
        byte[] file=await IO.File.ReadAllBytesAsync(Path,cancel);
        var plain=await new DataProtectionProvider().UnprotectAsync(file.AsBuffer()).AsTask(cancel);
        var account=JsonSerializer.Deserialize<StravaAccount>(plain.ToArray()) ?? throw new InvalidDataException();
        Volatile.Write(ref active,account);
    }

    private async Task Save(StravaAccount account)
    {
        var encrypted=await new DataProtectionProvider("LOCAL=user")
            .ProtectAsync(JsonSerializer.SerializeToUtf8Bytes(account).AsBuffer()).AsTask();
        IO.Directory.CreateDirectory(TrainingPanel.Folder);
        string temporary=Path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try
        {
            await IO.File.WriteAllBytesAsync(temporary,encrypted.ToArray());
            IO.File.Move(temporary,Path,true);
            Volatile.Write(ref active,account);
        }
        finally { if(IO.File.Exists(temporary)) IO.File.Delete(temporary); }
    }

    internal async Task Connect(string id,string secret,Action<string> open,CancellationToken cancel)
    {
        var account=await api.Connect(id,secret,open,cancel);
        await mutex.WaitAsync(cancel);
        try { await Save(account); }
        finally { mutex.Release(); }
    }

    internal async Task Forget(CancellationToken cancel)
    {
        await mutex.WaitAsync(cancel);
        try
        {
            IO.File.Delete(Path);
            Volatile.Write(ref active,null);
        }
        finally { mutex.Release(); }
    }

    internal async Task<UploadResult> Send(Transfer job,long owner,CancellationToken cancel)
    {
        await mutex.WaitAsync(cancel);
        try
        {
            if(active is not {} account || account.Athlete!=owner) return new("Autorisation requise");
            if(account.Expires<=DateTimeOffset.UtcNow.ToUnixTimeSeconds()+300)
            {
                try
                {
                    account=await api.Refresh(account,cancel);
                    await Save(account);
                }
                catch(HttpRequestException e) when(e.StatusCode==null || (int)e.StatusCode>=500 || (int)e.StatusCode==429)
                { return new("En attente"); }
                catch(Exception) { return new("Autorisation requise"); }
            }
            return await api.Send(job,account.Access,cancel);
        }
        catch(Exception) { return new("Réponse à vérifier"); }
        finally { mutex.Release(); }
    }
}
