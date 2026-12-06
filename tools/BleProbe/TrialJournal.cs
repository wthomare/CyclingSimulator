using System.Diagnostics;
using System.Threading.Channels;

namespace CyclingSimulator.BleProbe;

internal sealed class TrialJournal : IAsyncDisposable
{
    private readonly Channel<string> entries = Channel.CreateUnbounded<string>(
        new UnboundedChannelOptions { SingleReader = true, AllowSynchronousContinuations = false });
    private readonly Stopwatch elapsed = Stopwatch.StartNew();
    private readonly Task writer;

    internal TrialJournal()
    {
        string directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "CyclingSimulator", "logs");
        Directory.CreateDirectory(directory);
        string file = Path.Combine(directory, $"coupure-{Guid.NewGuid():N}.log");
        var stream = new FileStream(file, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
        Console.WriteLine($"Journal : {file}");
        writer = Write(stream);
    }

    internal void Record(string message) => entries.Writer.TryWrite($"+{elapsed.Elapsed.TotalSeconds:F2} s | {message}");

    private async Task Write(FileStream stream)
    {
        using var output = new StreamWriter(stream) { AutoFlush = true };
        bool canWrite = true;
        await foreach (string entry in entries.Reader.ReadAllAsync())
        {
            Console.WriteLine(entry);
            if (!canWrite) continue;
            try { await output.WriteLineAsync(entry); }
            catch (IOException) { canWrite = false; Console.Error.WriteLine("Journal disque interrompu."); }
        }
    }

    public async ValueTask DisposeAsync()
    {
        entries.Writer.TryComplete();
        await writer;
    }
}
