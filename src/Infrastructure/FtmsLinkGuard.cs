using CyclingSimulator.Core;

namespace CyclingSimulator.Infrastructure;

public enum FtmsInterruption { LinkLost, StaleCadence, LowCadence, MachineStopped }

// One instance per explicitly confirmed trial. Reconnecting never clears the latch.
public sealed class FtmsLinkGuard(Action<string> report)
{
    private readonly object gate = new();
    private TrainerSample? last;
    private FtmsInterruption? cause;
    private bool radioLoss;
    public FtmsInterruption? Cause { get { lock (gate) return cause; } }
    public bool RadioLossObserved { get { lock (gate) return radioLoss; } }

    public void Observe(TrainerSample sample)
    {
        lock (gate) if (cause is null) last = sample;
    }

    public bool Fresh(TimeSpan now)
    {
        lock (gate) return cause is null && SensorSafety.CanLoad(last, now);
    }

    public bool Interrupt(FtmsInterruption reason)
    {
        lock (gate)
        {
            if (reason == FtmsInterruption.LinkLost && !radioLoss)
            {
                radioLoss = true;
                report("Déconnexion Bluetooth signalée.");
            }
            if (cause.HasValue) return false;
            cause = reason;
            string description = reason switch
            {
                FtmsInterruption.LinkLost => "liaison perdue",
                FtmsInterruption.StaleCadence => "cadence périmée",
                FtmsInterruption.LowCadence => "cadence hors limites",
                _ => "arrêt machine ou perte de contrôle"
            };
            report($"Consignes suspendues ({description}).");
            report(last is null ? "Dernière mesure : aucune." :
                FormattableString.Invariant($"Dernière mesure à +{last.ReceivedAt.TotalSeconds:F2} s : {last.Watts} W, {last.CadenceRpm} tr/min, {last.SpeedKph} km/h."));
            return true;
        }
    }

    // Only the synchronous enqueue of the WinRT write runs under the lock. Never await inside.
    public T BeginWrite<T>(bool stop, Func<T> enqueue)
    {
        lock (gate)
        {
            if (!stop && cause.HasValue) throw new OperationCanceledException("Consignes suspendues.");
            return enqueue();
        }
    }
}
