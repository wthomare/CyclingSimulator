using CyclingSimulator.Infrastructure;
using Xunit;

namespace CyclingSimulator.Tests;

public class FtmsSequenceTests
{
    private static readonly FtmsBench Plan = new([5,0,0], [5,1,0], [5,2,0]);

    [Theory]
    [InlineData("complete", "00 050000 07 050100 050200 050000 0801")]
    [InlineData("busy", "00")]
    [InlineData("timeout", "00 050000 07 050100 0801")]
    [InlineData("stale", "00 050000 07 0801")]
    [InlineData("cancel", "00 050000 07 0801")]
    [InlineData("unconfirmed", "00 050000 07 050100 050200 050000 0801")]
    public async Task SingleWriterStopsWithoutReplayingLoads(string scenario, string order)
    {
        using var cts = new CancellationTokenSource();
        var trace = new List<string>();
        bool fresh = true;
        Task Send(byte[] packet, CancellationToken token)
        {
            string hex = Convert.ToHexString(packet);
            trace.Add(hex);
            if (hex == "0801") Assert.False(token.CanBeCanceled);
            if ((hex == "00" && scenario == "busy") || (hex == "0801" && scenario == "unconfirmed"))
                throw new IOException();
            if (hex == "050100" && scenario == "timeout") throw new TimeoutException();
            return Task.CompletedTask;
        }
        Task Dwell(CancellationToken token)
        {
            if (scenario == "stale") fresh = false;
            if (scenario == "cancel") cts.Cancel();
            return Task.CompletedTask;
        }
        var error = await Record.ExceptionAsync(() => FtmsSequence.RunAsync(Plan, Send, () => fresh, Dwell, cts.Token));
        if (scenario == "complete") Assert.Null(error);
        else Assert.NotNull(error);
        if (scenario == "unconfirmed") Assert.Contains("NON confirmé", error!.Message);
        Assert.Equal(order, string.Join(" ", trace));
    }
}
