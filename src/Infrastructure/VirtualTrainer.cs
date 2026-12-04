using CyclingSimulator.Core;
using System.Collections.Frozen;

namespace CyclingSimulator.Infrastructure;

// One state owner. The bench worker calls Tick. UI callers only submit requests or read snapshots.
public sealed class VirtualTrainer(TimeProvider clock, bool gradeSupported = true) : ITrainer
{
    private readonly object gate = new();
    private readonly long origin = clock.GetTimestamp();
    private TimeSpan Now => clock.GetElapsedTime(origin);
    private ControlState state;
    private TrainerSample? latest;
    private TimeSpan lastTick;
    private double requested, applied;
    private TrainerMode mode;
    private bool dropPackets, rejectCommands;
    private int cadence = 85;

    public IReadOnlyDictionary<TrainerMode, OperatingRange> Capabilities { get; } =
        new Dictionary<TrainerMode, OperatingRange>
        {
            [TrainerMode.ErgWatts] = new(0, 350, 20),
            [TrainerMode.ResistancePercent] = new(0, 100, 4),
            [TrainerMode.GradePercent] = new(-5, 8, 1)
        }.Where(p => gradeSupported || p.Key != TrainerMode.GradePercent).ToFrozenDictionary();

    public ControlState State { get { lock (gate) return state; } }
    public TrainerSample? Latest { get { lock (gate) return latest; } }
    public double AppliedTarget { get { lock (gate) return applied; } }

    public void Connect()
    {
        lock (gate)
        {
            if (state != ControlState.Disconnected) return;
            Suspend();
            lastTick = Now;
            latest = null;
        }
    }

    public void Disconnect()
    {
        lock (gate)
        {
            Suspend();
            state = ControlState.Disconnected;
            latest = null;
        }
    }

    public void SetConditions(int cadenceRpm = 85, bool dropNotifications = false, bool refuseCommands = false)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(cadenceRpm);
        lock (gate) (cadence, dropPackets, rejectCommands) = (cadenceRpm, dropNotifications, refuseCommands);
    }

    public void Tick()
    {
        lock (gate)
        {
            if (state == ControlState.Disconnected) return;
            var now = Now;
            var elapsed = now - lastTick;
            lastTick = now;
            if (state == ControlState.Active && (!SensorSafety.CanLoad(latest, now) || rejectCommands))
                Suspend();
            // The virtual notification follows the previous applied load by one worker period.
            if (!dropPackets)
            {
                var watts = mode switch
                {
                    TrainerMode.ErgWatts => applied,
                    TrainerMode.GradePercent => 70 + 7 * applied,
                    _ => 40 + 2 * applied
                };
                latest = new(now, cadence == 0 ? 0 : watts, cadence, cadence * 0.32, MeasurementSource.Virtual);
            }
            if (state != ControlState.Active) return;
            if (!SensorSafety.CanLoad(latest, now)) { Suspend(); return; }
            applied = SensorSafety.Approach(applied, requested, Capabilities[mode], elapsed);
        }
    }

    public bool TryResume()
    {
        lock (gate)
        {
            if (state != ControlState.Suspended || rejectCommands || !SensorSafety.CanLoad(latest, Now)) return false;
            lastTick = Now;
            state = ControlState.Active;
            return true;
        }
    }

    public bool TrySetTarget(TrainerMode nextMode, double value)
    {
        lock (gate)
        {
            if (state != ControlState.Active) return false;
            if (rejectCommands || !SensorSafety.CanLoad(latest, Now)) { Suspend(); return false; }
            if (!double.IsFinite(value) || !Capabilities.TryGetValue(nextMode, out var range)) return false;
            if (mode != nextMode) applied = 0;
            mode = nextMode;
            requested = Math.Clamp(value, range.Minimum, range.Maximum);
            return true;
        }
    }

    public void Pause()
    {
        lock (gate) if (state != ControlState.Disconnected) Suspend();
    }

    private void Suspend()
    {
        state = ControlState.Suspended;
        mode = TrainerMode.ErgWatts;
        requested = applied = 0;
    }
}

public sealed class VirtualHeartRateSensor(TimeProvider clock) : IHeartRateSensor
{
    private readonly long origin = clock.GetTimestamp();
    private HeartRateSample? latest;
    public HeartRateSample? Latest => Volatile.Read(ref latest);

    public void Tick(bool connected = true, bool dropNotification = false)
    {
        if (!connected) { Volatile.Write(ref latest, null); return; }
        if (dropNotification) return;
        var now = clock.GetElapsedTime(origin);
        Volatile.Write(ref latest, new(now, 110 + (int)(now.TotalSeconds % 11), MeasurementSource.Virtual));
    }
}
