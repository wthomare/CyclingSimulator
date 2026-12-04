using System.Diagnostics;
using CyclingSimulator.Infrastructure;
using Godot;
using Environment = System.Environment;

public partial class Bench : Label
{
    private readonly VirtualTrainer trainer = new(TimeProvider.System);
    private readonly VirtualHeartRateSensor heart = new(TimeProvider.System);
    private readonly CancellationTokenSource stop = new();
    private Task? worker;
    private readonly Stopwatch wall = new();
    private readonly List<double> frames = new(8000);
    private double lastFrame, nextDisplay;
    private bool benchmark, received;
    private long maxWorkerGapTicks;
    private readonly string logPath = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "CyclingSimulator", "logs", $"bench-{Guid.NewGuid():N}.log");

    private void TechnicalLog(string message)
    {
        GD.Print(message);
        try
        {
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(logPath)!);
            System.IO.File.AppendAllText(logPath, message + Environment.NewLine);
        }
        catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException)
        { GD.PushWarning("Journal technique indisponible."); }
    }

    public override void _Ready()
    {
        benchmark = OS.GetCmdlineUserArgs().Contains("--benchmark");
        wall.Start();
        worker = Task.Run(() => Sample(stop.Token));
        using var process = Process.GetCurrentProcess();
        TechnicalLog(FormattableString.Invariant($"BENCH_READY startup_ms={(DateTime.Now - process.StartTime).TotalMilliseconds:F0}"));
    }

    private async Task Sample(CancellationToken token)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(200));
        trainer.Connect();
        try
        {
            trainer.Tick();
            trainer.TryResume();
            trainer.TrySetTarget(CyclingSimulator.Core.TrainerMode.ErgWatts, 100);
            long previous = Stopwatch.GetTimestamp();
            while (await timer.WaitForNextTickAsync(token))
            {
                long stamp = Stopwatch.GetTimestamp();
                long gap = stamp - previous;
                previous = stamp;
                if (gap > Interlocked.Read(ref maxWorkerGapTicks)) Interlocked.Exchange(ref maxWorkerGapTicks, gap);
                trainer.Tick();
                heart.Tick();
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        finally { trainer.Disconnect(); }
    }

    public override void _Process(double delta)
    {
        double seconds = wall.Elapsed.TotalSeconds;
        if (benchmark && lastFrame >= 5) frames.Add((seconds - lastFrame) * 1000);
        lastFrame = seconds;
        if (seconds >= nextDisplay)
        {
            nextDisplay = seconds + 0.5;
            if (!received && heart.Latest is not null && trainer.Latest is not null)
            {
                received = true;
                TechnicalLog("BENCH_SAMPLE virtual");
            }
            Text = $"CyclingSimulator · Banc virtuel\n\n{trainer.State}   {trainer.Latest?.Watts:F0} W   " +
                $"{trainer.Latest?.CadenceRpm:F0} tr/min   {heart.Latest?.Bpm} bpm";
        }
        if (benchmark && seconds >= 65 && frames.Count > 0)
        {
            frames.Sort();
            using var process = Process.GetCurrentProcess();
            var size = GetWindow().Size;
            TechnicalLog(FormattableString.Invariant($"BENCH_RESULT trainer={trainer.State} worker_max_gap_ms={Interlocked.Read(ref maxWorkerGapTicks) * 1000.0 / Stopwatch.Frequency:F2} renderer={RenderingServer.GetCurrentRenderingMethod()} size={size.X}x{size.Y} frames={frames.Count} p95_ms={frames[(int)Math.Ceiling(frames.Count * 0.95) - 1]:F3} working_set_bytes={process.WorkingSet64} rendering_memory_estimate_bytes={RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.VideoMemUsed)}"));
            GetTree().Quit();
        }
    }

    public override void _ExitTree()
    {
        stop.Cancel();
        trainer.Disconnect();
        if (worker is not null) _ = worker.ContinueWith(_ => stop.Dispose(), TaskScheduler.Default);
        else stop.Dispose();
    }
}
