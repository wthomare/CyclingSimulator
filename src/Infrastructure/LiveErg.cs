using System.Buffers.Binary;

namespace CyclingSimulator.Infrastructure;

public sealed record ErgLimits(int Minimum, int Maximum, int Increment)
{
    public bool SupportsGrade { get; init; }
    public static ErgLimits? Read(byte[] features, byte[] range)
    {
        if (FtmsBench.FromFeatures(false, features, range) is null) return null;
        int min = BinaryPrimitives.ReadInt16LittleEndian(range);
        int step = BinaryPrimitives.ReadUInt16LittleEndian(range.AsSpan(4));
        int max = Math.Min(350, (int)BinaryPrimitives.ReadInt16LittleEndian(range.AsSpan(2)));
        return new(min, min + ((max - min) / step) * step, step) {
            SupportsGrade = FtmsBench.FromFeatures(true, features, []) is not null };
    }

    public int Quantize(int watts) => Minimum + (Math.Clamp(watts, Minimum, Maximum) - Minimum) / Increment * Increment;
    public int Next(int previous, int goal)
    {
        int slew = (5 / Increment) * Increment;
        return previous + Math.Clamp(Quantize(goal) - previous, -slew, slew);
    }
}

public sealed record ErgFeedback(ErgLimits? Limits, bool Busy, int? Applied, string Message, bool Grade = false, bool Relieving = false,
    int? Goal=null);
public delegate Task RunErg(BluetoothFeed feed, ErgLimits limits, CancellationToken token);

public static class LiveErg
{
    // Each send completes only after a matching, successful FTMS indication.
    public static async Task Run(ErgLimits limits, Func<int> requested, Action<int> applied,
        Func<byte[], CancellationToken, Task> send, Func<CancellationToken, Task> interval, CancellationToken token, bool grade = false)
    {
        static byte[] Power(int watts) => [5, (byte)(watts & 255), (byte)(watts >> 8)];
        byte[] Command(int n) => grade ? [0x11, 0, 0, (byte)(n & 255), (byte)(n >> 8), 35, 0] : Power(n);
        if (grade && !limits.SupportsGrade) throw new InvalidOperationException("Pente FTMS indisponible.");
        await send([0], token);
        try
        {
            int current = grade ? 0 : limits.Minimum;
            await send(Command(current), token);
            applied(current);
            await send([7], token);
            while (true)
            {
                await interval(token);
                token.ThrowIfCancellationRequested();
                int next = grade ? current + Math.Clamp(Math.Clamp(requested(), -200, 200) - current,-10,10) : limits.Next(current, requested());
                if (next == current) continue;
                await send(Command(next), token);
                current = next;
                applied(current);
            }
        }
        finally
        {
            try { await send([8,1], CancellationToken.None); }
            catch (Exception ex) { throw new StopUnconfirmedException(ex); }
        }
    }
}

public sealed class StopUnconfirmedException(Exception inner) : IOException("Arrêt non confirmé. Cesse de pédaler et vérifie le trainer.", inner);
