namespace CyclingSimulator.Infrastructure;

// One UI owner. Cancellation skips queued connections, never the previous
// teardown. An unconfirmed FTMS stop latches across manual reconnects.
public sealed class SensorLinks
{
    private Task<bool> barrier=Task.FromResult(true);
    private CancellationTokenSource? active;
    private BluetoothFeed? feed;
    private Task followers=Task.CompletedTask;
    public bool ConnectedOrPending=>active!=null;
    public Task<bool> Completion=>barrier;

    public void Connect(BluetoothFeed input,Func<CancellationToken,Task> follow,Action<string> report)
    {
        if(active!=null) throw new InvalidOperationException("Liaison déjà ouverte.");
        var previous=barrier;
        feed=input;
        active=new();
        var token=active.Token;
        followers=Task.Run(async ()=>
        {
            if(!previous.IsCompleted) report("Fermeture de la liaison précédente…");
            bool ready=await previous.ConfigureAwait(false);
            if(token.IsCancellationRequested) return;
            if(!ready)
            {
                report("Arrêt non confirmé. Vérifie le trainer avant de relancer le jeu.");
                return;
            }
            try { await follow(token).ConfigureAwait(false); }
            catch(OperationCanceledException) when(token.IsCancellationRequested) { }
            catch(Exception) { report("Connexion interrompue. Vérifie les capteurs."); throw; }
        });
    }

    public Task<bool> Disconnect()
    {
        if(active is not {} old) return barrier;
        var retired=feed!.Retire();
        var previous=barrier;
        var pending=followers;
        active=null;
        feed=null;
        old.Cancel();
        return barrier=Drain();

        async Task<bool> Drain()
        {
            bool safe=await previous.ConfigureAwait(false);
            try
            {
                await Task.WhenAll(pending,retired).ConfigureAwait(false);
                return safe && await retired.ConfigureAwait(false);
            }
            catch(Exception) { return false; }
            finally { old.Dispose(); }
        }
    }
}
