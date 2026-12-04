using CyclingSimulator.Infrastructure;
using System.Net;
using Xunit;

namespace CyclingSimulator.Tests;
public class ProtocolTests
{
    [Fact]
    public void DecodesHrsCyclingPowerAndTruncation()
    {
        Assert.Equal(135, BluetoothTelemetry.HeartRate([0,135]));
        Assert.Equal(300, BluetoothTelemetry.HeartRate([1,44,1]));
        Assert.Null(BluetoothTelemetry.HeartRate([1,44]));
        Assert.Equal(-10, BluetoothTelemetry.CyclingPower([0,0,246,255]));
        Assert.Null(BluetoothTelemetry.CyclingPower([0,0,0]));
    }

    [Fact]
    public void IndoorBikeFlagsMoveFieldsAndPreserveUnknowns()
    {
        Assert.Equal(new BikeMeasurement(25, 82.5, 200), BluetoothTelemetry.IndoorBike([0x54,0,196,9,165,0,5,0,0,200,0]));
        Assert.Equal(new BikeMeasurement(null, null, 0), BluetoothTelemetry.IndoorBike([0x41,0,0,0]));
        Assert.Null(BluetoothTelemetry.IndoorBike([0x44,0,196,9,165,0]));
    }

    private sealed class Handler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage req, CancellationToken ct) =>
            Task.FromResult(respond(req));
    }

    [Fact]
    public async Task UsesCalendarFixtureAndReadsOnlyFitHeader()
    {
        int count = 0;
        using var client = new HttpClient(new Handler(req =>
        {
            Assert.Equal(HttpMethod.Get, req.Method);
            Assert.Equal("www.tredict.com", req.RequestUri!.Host);
            Assert.Equal("Bearer", req.Headers.Authorization!.Scheme);
            Assert.DoesNotContain("dummy", req.RequestUri.ToString());
            if (++count == 1)
            {
                Assert.Contains("plannedTrainingList?sportType=cycling", req.RequestUri.PathAndQuery);
                return new(HttpStatusCode.OK) { Content = new StringContent(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "fixtures/planned-cycling.json"))) };
            }
            Assert.EndsWith("/plannedTraining/file/fit/bench-cycle-01", req.RequestUri.AbsolutePath);
            return new(HttpStatusCode.OK) { Content = new ByteArrayContent([14, 32, 0, 0, 0, 0, 0, 0, 46, 70, 73, 84]) };
        }));
        Assert.Equal(new TredictProbeResult(1,true), await Check(client));
        Assert.Equal(2, count);
    }

    [Theory]
    [InlineData(401)]
    [InlineData(403)]
    [InlineData(429)]
    [InlineData(503)]
    public async Task RefusalsDoNotEchoRemoteContentOrRetry(int status)
    {
        int calls = 0;
        using var client = new HttpClient(new Handler(_ => { calls++; return new((HttpStatusCode)status) { Content = new StringContent("private") }; }));
        var ex = await Assert.ThrowsAsync<HttpRequestException>(() => Check(client));
        Assert.Equal((HttpStatusCode)status, ex.StatusCode);
        Assert.DoesNotContain("private", ex.Message);
        Assert.Equal(1, calls);
    }

    private static Task<TredictProbeResult> Check(HttpClient client) => new TredictReadProbe(client)
        .CheckAsync("dummy", DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch.AddDays(7), default);
}
