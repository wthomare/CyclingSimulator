using System.Buffers.Binary;
using CyclingSimulator.Core;
using CyclingSimulator.Infrastructure;
using Microsoft.Data.Sqlite;
using Xunit;

namespace CyclingSimulator.Tests;

public sealed class LiveRideTests
{
    [Theory]
    [InlineData(-1,80)]
    [InlineData(3001,80)]
    [InlineData(200,double.NaN)]
    [InlineData(200,32767.5)]
    public async Task CorruptFieldDisarmsWithoutWaitingForStaleTimeout(int watts,double cadence)
    {
        var feed=new BluetoothFeed(new Clock());
        var started=new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
        feed.OfferErg(new(0,350,1),(_,_,ct)=>{
            started.TrySetResult(ct);
            return Task.Delay(Timeout.Infinite,ct);
        });
        feed.Recording(true);
        feed.Bike(new(20,80,200));
        Assert.True(feed.EnableErg(100));
        var token=await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
        feed.Bike(new(null,null,0));
        Assert.False(token.IsCancellationRequested);
        Assert.Equal(80,feed.Read().Trainer!.CadenceRpm);
        feed.Bike(new(double.NaN,cadence,watts));
        Assert.True(token.IsCancellationRequested);
        var sample=feed.Read().Trainer!;
        Assert.Null(sample.SpeedKph);
        Assert.True(sample.Watts==null || sample.CadenceRpm==null);
        await feed.StandDown();
        feed.Bike(new(20,80,200));
        Assert.False(feed.Erg.Busy);
    }

    [Fact]
    public async Task InvalidGradeStopsWithoutForwardingANumericFallback()
    {
        var feed=new BluetoothFeed(new Clock());
        feed.OfferErg(new(0,350,1){SupportsGrade=true},(_,_,ct)=>Task.Delay(Timeout.Infinite,ct));
        feed.Recording(true);
        feed.Bike(new(20,80,200));
        Assert.True(feed.EnableErg(0,true));
        feed.SetGrade(1);
        feed.Applied(10);
        Assert.Equal(100,feed.Erg.Goal);
        Assert.Equal(10,feed.Erg.Applied);
        feed.SetGrade(double.NaN);
        Assert.Null(feed.Erg.Goal);
        Assert.Equal(100,feed.Requested);
        await feed.StandDown();
        Assert.Contains("pente indisponible",feed.Erg.Message);
    }

    [Fact]
    public async Task FreeRideRequiresAnExplicitGradeRequestAndTrainerSupport()
    {
        string folder=Directory.CreateTempSubdirectory("grade-control-").FullName;
        var clock=new Clock();
        var feed=new BluetoothFeed(clock);
        try
        {
            using var store=new RideStore(folder);
            var ride=new RideSession(store,clock,MeasurementSource.Bluetooth);
            ride.Select(MeasurementSource.Bluetooth,feed);
            feed.OfferErg(new(0,350,1),(_,_,ct)=>Task.Delay(Timeout.Infinite,ct));
            feed.Bike(new(19,77,100));
            ride.Resume();
            ride.StartGrade();
            Assert.False(feed.Erg.Busy);
            feed.OfferErg(new(0,350,1){SupportsGrade=true},(_,_,ct)=>Task.Delay(Timeout.Infinite,ct));
            ride.Tick();
            Assert.False(feed.Erg.Busy);
            feed.Bike(new(19,49,100));
            ride.StartGrade();
            Assert.False(feed.Erg.Busy);
            feed.Bike(new(19,77,100));
            ride.StartGrade();
            Assert.True(feed.Erg.Grade);
            Assert.Null(feed.Erg.Applied);
            feed.Applied(55);
            Assert.Equal(55,ride.View.Erg?.Applied);
            Assert.Equal(.55,RoadDynamics.TrainerGrade(2.2,RoadDynamics.DefaultDifficulty),6);
            ride.Pause();
            await ride.StandDown();
            Assert.Null(feed.Erg.Applied);
        }
        finally { await feed.StandDown(); Directory.Delete(folder,true); }
    }

    [Fact]
    public async Task GradeFactorIsLockedWhileArmedAndNeverChangesRoutePhysics()
    {
        string folder=Directory.CreateTempSubdirectory("grade-factor-").FullName;
        var clock=new Clock();
        var feed=new BluetoothFeed(clock);
        try
        {
            using var store=new RideStore(folder);
            var ride=new RideSession(store,clock,MeasurementSource.Bluetooth);
            ride.Select(MeasurementSource.Bluetooth,feed);
            ride.SelectRoute(9);
            var expected=new CircuitPosition(Path:Navigation.Start(9));
            feed.OfferErg(new(0,350,1){SupportsGrade=true},(_,_,ct)=>Task.Delay(Timeout.Infinite,ct));
            feed.Bike(new(19,80,200));
            ride.Resume();
            Assert.False(feed.Erg.Busy);
            ride.StartGrade(0);
            Assert.False(feed.Erg.Busy);
            ride.StartGrade(20);
            Assert.True(feed.Erg.Grade);
            ride.StartGrade(100);
            bool nonzero=false;
            for(int i=0;i<60;i++)
            {
                clock.Step(1000);
                feed.Bike(new(19,80,200));
                ride.Tick();
                expected=expected.Advance(200,75,175);
                Assert.Equal(expected.Metres,ride.View.Circuit.Metres,6);
                Assert.Equal((int)Math.Round(RoadDynamics.TrainerGrade(expected.Slope(),20)*100),feed.Requested);
                nonzero|=feed.Requested!=0;
            }
            Assert.True(nonzero);
            ride.Pause();
            await ride.StandDown();
            ride.Resume();
            Assert.False(feed.Erg.Busy);
        }
        finally { await feed.StandDown(); Directory.Delete(folder,true); }
    }

    [Fact]
    public async Task LowCadenceUnloadsErgUntilRecoveryAndNeverRearmsAfterStop()
    {
        var feed=new BluetoothFeed(new Clock());
        var limits=new ErgLimits(0,350,2);
        feed.OfferErg(limits,(_,_,ct)=>Task.Delay(Timeout.Infinite,ct));
        feed.Recording(true);
        feed.Bike(new(19,80,150));
        Assert.True(feed.EnableErg(200));
        feed.Applied(150);
        feed.Bike(new(19,58,150));
        Assert.True(feed.Erg.Relieving);
        Assert.Equal(146,limits.Next(150,feed.Requested));
        feed.Applied(146);
        feed.Bike(new(19,62,140));
        Assert.Equal(142,limits.Next(146,feed.Requested));
        feed.Bike(new(19,65,140));
        Assert.False(feed.Erg.Relieving);
        Assert.Equal(150,limits.Next(146,feed.Requested));
        feed.Bike(new(19,49,100));
        Assert.True(SpinWait.SpinUntil(()=>!feed.Erg.Busy,2000));
        feed.Bike(new(19,85,180));
        Assert.False(feed.Erg.Busy);
        await feed.StandDown();
    }
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ReconnectWaitsForPreviousControlAndSkipsCancelledGenerations(bool confirmed)
    {
        var clock=new Clock();
        var links=new SensorLinks();
        var first=new BluetoothFeed(clock);
        var started=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var result=new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        first.OfferErg(new(0,350,1),async (_,_,token)=>{
            started.SetResult();
            try { await Task.Delay(Timeout.Infinite,token); }
            finally
            {
                await release.Task;
                if(!confirmed) throw new StopUnconfirmedException(new IOException());
            }
        });
        links.Connect(first,ct=>Task.Delay(Timeout.Infinite,ct),_=>{});
        first.Recording(true);
        first.Bike(new(20,80,200));
        Assert.True(first.EnableErg(190));
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
        var stopped=links.Disconnect();
        int obsolete=0;
        links.Connect(new(clock),_=>{ Interlocked.Increment(ref obsolete);return Task.CompletedTask; },_=>{});
        var skipped=links.Disconnect();
        links.Connect(new(clock),_=>{ result.TrySetResult(true);return Task.CompletedTask; },
            message=>{ if(message.Contains("non confirmé")) result.TrySetResult(false); });
        Assert.False(stopped.IsCompleted);
        Assert.False(result.Task.IsCompleted);
        release.SetResult();
        Assert.Equal(confirmed,await result.Task.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.Equal(confirmed,await skipped);
        Assert.Equal(0,obsolete);
        first.Recording(true);
        Assert.False(first.EnableErg(120));
        Assert.Equal(confirmed,await links.Disconnect());
    }

    private sealed class Clock : TimeProvider
    {
        private long ticks;
        public override long TimestampFrequency => 1000;
        public override long GetTimestamp() => ticks;
        public override DateTimeOffset GetUtcNow() => DateTimeOffset.UnixEpoch.AddMilliseconds(ticks);
        public void Step(int ms) => ticks += ms;
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task FreshCadenceCannotMaskExpiredPower(bool grade)
    {
        var clock=new Clock();
        var feed=new BluetoothFeed(clock);
        feed.OfferErg(new(0,350,1){SupportsGrade=true},(_,_,ct)=>Task.Delay(Timeout.Infinite,ct));
        feed.Recording(true);
        feed.Bike(new(19,80,150));
        Assert.True(feed.EnableErg(100,grade));
        for(int i=0;i<6;i++) { clock.Step(700); feed.Recording(true); feed.Bike(new(19,80,null)); }
        await feed.StandDown().WaitAsync(TimeSpan.FromSeconds(2));
        feed.Recording(true);
        Assert.False(feed.EnableErg(100,grade));
        feed.Bike(new(19,80,150));
        Assert.False(feed.Erg.Busy);
    }

    [Fact]
    public async Task TwentyMinuteProtocolReleasesErgBeforeFreeBlockAndNeverEditsFtp()
    {
        string folder=Directory.CreateTempSubdirectory("ftp-").FullName;
        try
        {
            var clock=new Clock();
            var feed=new BluetoothFeed(clock);
            feed.OfferErg(new(0,350,1){SupportsGrade=true},(_,_,ct)=>Task.Delay(Timeout.Infinite,ct));
            using var store=new RideStore(folder);
            var rider=new AthleteProfile(175,70,"male",210,50,180);
            store.SaveProfile(rider);
            var ride=new RideSession(store,clock,MeasurementSource.Bluetooth);
            ride.Select(MeasurementSource.Bluetooth,feed);
            feed.Bike(new(19,80,150));
            ride.Choose(Fitness.Protocol(210,FtpTest.Twenty));
            ride.Resume();
            ride.Intensity(1);
            Assert.Equal(100,ride.View.Training.Intensity);
            ride.StartGrade();
            Assert.False(feed.Erg.Busy);
            ride.StartErg(300);
            Assert.True(feed.Erg.Busy);
            for(int i=1;i<=1800;i++)
            {
                clock.Step(1000);
                feed.Bike(new(19,80,i>600 ? 240 : 120));
                ride.Tick();
                if(i==570)
                {
                    Assert.False(ride.View.WorkoutErg);
                    Assert.True(SpinWait.SpinUntil(()=>!feed.Erg.Busy,2000));
                    ride.StartErg(300);
                    Assert.False(feed.Erg.Busy);
                }
            }
            ride.Finish();
            await feed.StandDown();
            Assert.Equal(228,Assert.Single(RideStore.Performance(folder,rider,default)).Results.Proposal);
            Assert.Equal(rider,store.LoadProfile());
        }
        finally { Directory.Delete(folder,true); }
    }

    [Fact]
    public void RealSessionKeepsMissingFieldsAndStopsOnLostTrainer()
    {
        string folder = Directory.CreateTempSubdirectory("live-ride-").FullName;
        try
        {
            var clock = new Clock();
            var feed = new BluetoothFeed(clock);
            using var store = new RideStore(folder);
            var ride = new RideSession(store, clock, MeasurementSource.Bluetooth);
            ride.Select(MeasurementSource.Bluetooth, feed);
            ride.Resume();
            Assert.False(ride.View.Riding);
            feed.Bike(new(18, 75, 120));
            feed.Heart(130);
            ride.Resume();
            clock.Step(1000); ride.Tick();
            Assert.Equal(1, ride.View.Seconds);
            feed.Disconnected(true);
            clock.Step(1200); feed.Bike(new(null, null, 0)); ride.Tick();
            Assert.Null(ride.View.Bpm);
            Assert.Null(ride.View.Trainer!.SpeedKph);
            Assert.False(ride.View.Riding); // radio notification gap > 2 seconds, even across a delayed worker
            ride.Resume();
            clock.Step(1000); feed.Bike(new(null, null, 0)); ride.Tick();
            feed.Disconnected(false); feed.Bike(new(20, 70, 90)); ride.Tick();
            Assert.False(ride.View.Riding);
            var reopened = new RideSession(store, clock, MeasurementSource.Virtual);
            Assert.Equal(MeasurementSource.Bluetooth, reopened.View.Source);
            reopened.Select(MeasurementSource.Virtual, null);
            Assert.Equal(MeasurementSource.Bluetooth, reopened.View.Source);
            reopened.Finish();
            var summary = Assert.Single(store.Recent());
            Assert.Equal(2, summary.Seconds);
            Assert.Equal(60, summary.AverageWatts);
            Assert.Equal(130, summary.AverageBpm);
            Assert.Equal(18 / 3600d, summary.DistanceKm);
        }
        finally { Directory.Delete(folder, true); }
    }

    [Fact]
    public void SensorSelectionSurvivesRestartAndCanBeForgottenWithoutChangingRides()
    {
        string folder = Directory.CreateTempSubdirectory("ble-pair-").FullName;
        try
        {
            var pair = new PairedSensors("trainer-test", "Trainer de test", null, null);
            using (var first = new RideStore(folder))
            {
                Assert.Null(first.LoadSensors());
                first.SaveSensors(pair);
                first.Start(DateTimeOffset.UnixEpoch, MeasurementSource.Bluetooth);
            }
            using var next = new RideStore(folder);
            Assert.Equal(pair, next.LoadSensors());
            next.SaveSensors(null);
            Assert.Null(next.LoadSensors());
            Assert.Equal(MeasurementSource.Bluetooth, next.OpenRide()!.Source);
        }
        finally { Directory.Delete(folder,true); }
    }

    [Fact]
    public void UpgradeKeepsAnOpenV1RideProfileSamplesAndReadableBackup()
    {
        string folder = Directory.CreateTempSubdirectory("v1-ride-").FullName;
        try
        {
            // Initialise the system SQLite provider in the same way as production.
            using (var bootstrap = new RideStore(Path.Combine(folder, "bootstrap"))) { }
            SqliteConnection Open(string path) => new(new SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ToString());
            using (var v1 = Open(Path.Combine(folder, "activities.sqlite3")))
            {
                v1.Open();
                using var sql = v1.CreateCommand();
                sql.CommandText = """
                    PRAGMA user_version=1;
                    CREATE TABLE ride(id TEXT PRIMARY KEY,started_utc INTEGER NOT NULL,finished_utc INTEGER);
                    CREATE UNIQUE INDEX one_open ON ride((1)) WHERE finished_utc IS NULL;
                    CREATE TABLE sample(ride_id TEXT REFERENCES ride(id),slot INTEGER NOT NULL,utc_ms INTEGER NOT NULL,
                        watts REAL,cadence REAL,speed_kph REAL,bpm INTEGER,source TEXT NOT NULL,mode TEXT NOT NULL,
                        target REAL NOT NULL,PRIMARY KEY(ride_id,slot));
                    CREATE TABLE profile(id INTEGER PRIMARY KEY,height_cm REAL,mass_kg REAL,avatar TEXT,ftp_w INTEGER,resting_bpm INTEGER,maximum_bpm INTEGER);
                    INSERT INTO profile VALUES(1,180,76,'unspecified',230,50,175);
                    INSERT INTO ride VALUES('old',0,NULL);
                    INSERT INTO sample VALUES('old',1,1000,123,80,25,120,'Virtual','ErgWatts',100);
                    """;
                sql.ExecuteNonQuery();
            }
            using var store = new RideStore(folder);
            Assert.Equal(new SavedRide("old",1,1,MeasurementSource.Virtual), store.OpenRide());
            Assert.Equal(230, store.LoadProfile()!.FtpWatts);
            Assert.False(store.Append("old",2,DateTimeOffset.UtcNow,new(TimeSpan.Zero,150,82,27,MeasurementSource.Bluetooth),120,null,null));
            store.Finish("old", DateTimeOffset.UtcNow);
            Assert.Equal(123, Assert.Single(store.Recent()).AverageWatts);
            using var backup = Open(Assert.Single(Directory.GetFiles(folder, "activities-before-v2-*.sqlite3")));
            backup.Open();
            using var check = backup.CreateCommand();
            check.CommandText = "SELECT watts FROM sample WHERE ride_id='old'";
            Assert.Equal(123.0, check.ExecuteScalar());
        }
        finally { Directory.Delete(folder, true); }
    }

    [Fact]
    public void WattsAndCadenceAgeSeparatelyAndHeartExpires()
    {
        var clock = new Clock();
        var feed = new BluetoothFeed(clock);
        feed.Bike(new(20, 80, 145)); feed.Heart(120);
        clock.Step(1900); feed.Bike(new(null, 85, null));
        clock.Step(200);
        Assert.Null(feed.Read().Trainer!.Watts);
        Assert.Equal(85, feed.Read().Trainer!.CadenceRpm);
        clock.Step(3000);
        Assert.Null(feed.Read().Trainer);
        Assert.Null(feed.Read().Bpm);
    }

    [Fact]
    public async Task ErgUsesOnlySupportedGridAndAlwaysTriesStopAfterOwnership()
    {
        Assert.Null(ErgLimits.Read(new byte[8], [0,0,32,3,1,0]));
        var range = ErgLimits.Read([0,0,0,0,8,0,0,0], [1,0,32,3,3,0])!;
        Assert.Equal(349, range.Maximum);
        int waits = 0;
        var writes = new List<byte[]>();
        await Assert.ThrowsAsync<IOException>(() => LiveErg.Run(range, () => 600, _ => {},
            (b, _) => { writes.Add(b); return Task.CompletedTask; },
            _ => ++waits == 4 ? throw new IOException() : Task.CompletedTask, default));
        Assert.Equal(new byte[] {0,5,7,5,5,5,8}, writes.Select(b => b[0]));
        Assert.Equal(new[] {1,4,7,10}, writes.Where(b => b[0] == 5).Select(b => (int)BinaryPrimitives.ReadInt16LittleEndian(b.AsSpan(1))));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task IndependentWatchdogAndLowCadenceLatchControlUntilNewConsent(bool loseHeartbeat)
    {
        var clock = new Clock();
        var feed = new BluetoothFeed(clock);
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        feed.OfferErg(new(0,200,1), async (f, _, token) =>
        {
            f.BeginWrite(token, () => 1);
            started.SetResult();
            await Task.Delay(Timeout.Infinite, token);
        });
        feed.Bike(new(21,80,150));
        Assert.False(feed.EnableErg(100));
        feed.Recording(true);
        Assert.True(feed.EnableErg(100));
        Assert.False(feed.EnableErg(200));
        await started.Task.WaitAsync(TimeSpan.FromSeconds(2));
        if (loseHeartbeat) { clock.Step(2100); feed.Watchdog(); }
        else feed.Bike(new(17, 0, 0));
        Assert.True(SpinWait.SpinUntil(() => !feed.Erg.Busy, 2000));
        Assert.False(feed.EnableErg(100));
        await feed.StandDown();
    }

    [Fact]
    public async Task RejectedControlNeverLoadsAndRejectedTargetStopsTheSequence()
    {
        foreach (byte refused in new byte[] { 0, 5 })
        {
            var writes = new List<byte>();
            Task Send(byte[] packet, CancellationToken _)
            {
                writes.Add(packet[0]);
                if (packet[0] == refused) throw new IOException("Refus");
                return Task.CompletedTask;
            }
            await Assert.ThrowsAsync<IOException>(() => LiveErg.Run(new(0,350,1),
                () => 100, _ => {}, Send, _ => Task.CompletedTask, default));
            Assert.Equal(refused == 0 ? new byte[] {0} : new byte[] {0,5,8}, writes);
        }
    }

    [Fact]
    public async Task GradeReusesTheOfferedLinkAndWaitsForStopBeforeReconnection()
    {
        var feed = new BluetoothFeed(new Clock());
        var limits = ErgLimits.Read(Convert.FromHexString("824000000CA00000"),
            Convert.FromHexString("000020030100"))!;
        Assert.True(limits.SupportsGrade);
        Assert.Equal(350,limits.Maximum);
        Assert.Equal(350,limits.Quantize(800));
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var stopping = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var confirm = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var packets = new List<byte[]>();
        Task Send(byte[] packet, CancellationToken token)
        {
            packets.Add(packet);
            if (packet[0] == 7) started.TrySetResult();
            if (packet[0] != 8) return Task.CompletedTask;
            stopping.TrySetResult();
            return confirm.Task;
        }

        feed.OfferErg(limits, (f, range, ct) => LiveErg.Run(range, () => f.Requested, f.Applied,
            Send, cancel => Task.Delay(Timeout.Infinite, cancel), ct, f.Erg.Grade));
        feed.Recording(true);
        feed.Bike(new(12.2, 0, 0));
        Assert.False(feed.EnableErg(0, true));
        feed.Bike(new(18, 75, 120));
        Assert.True(feed.EnableErg(0, true));
        await started.Task.WaitAsync(TimeSpan.FromSeconds(2));
        feed.Disconnected(true);
        Assert.True(feed.Erg.Grade);
        Assert.False(feed.EnableErg(150));
        feed.Disconnected(false);
        var closing = feed.StandDown();
        await stopping.Task.WaitAsync(TimeSpan.FromSeconds(2));
        Assert.False(closing.IsCompleted);
        Assert.Null(feed.Erg.Limits);
        confirm.SetResult();
        await closing.WaitAsync(TimeSpan.FromSeconds(2));
        Assert.Equal(new byte[] { 0, 0x11, 7, 8 }, packets.Select(p => p[0]));
        Assert.Equal(0, BinaryPrimitives.ReadInt16LittleEndian(packets[1].AsSpan(3)));
        Assert.Equal("Pente arrêtée · liaison perdue", feed.Erg.Message);
        feed.Recording(true);
        feed.Bike(new(19, 75, 130));
        Assert.False(feed.EnableErg(0, true));
        Assert.False(feed.Erg.Busy);
    }

    [Fact]
    public async Task GradeSetupFailureKeepsTelemetryAndRequiresManualRetry()
    {
        var feed = new BluetoothFeed(new Clock());
        var limits = new ErgLimits(0, 350, 1) { SupportsGrade = true };
        int attempts = 0;
        feed.OfferErg(limits, (f, range, ct) =>
        {
            if (++attempts == 1) throw new IOException("Lecture FTMS 2ACC · Unreachable");
            return Task.Delay(Timeout.Infinite, ct);
        });
        feed.Recording(true);
        feed.Bike(new(18, 75, 120));
        Assert.True(feed.EnableErg(0, true));
        Assert.True(SpinWait.SpinUntil(() => !feed.Erg.Busy, 2000));
        Assert.Equal("Lecture FTMS 2ACC · Unreachable", feed.Erg.Message);
        Assert.Null(feed.Erg.Applied);
        feed.Bike(new(20, 80, 145));
        Assert.Equal(145, feed.Read().Trainer!.Watts);
        Assert.Equal(1, attempts);
        Assert.True(feed.EnableErg(0, true));
        feed.Bike(new(12.2, 0, 0));
        await feed.StandDown().WaitAsync(TimeSpan.FromSeconds(2));
        Assert.Equal(2, attempts);
        Assert.StartsWith("Pente arrêtée", feed.Erg.Message);
    }

    [Fact]
    public async Task UnconfirmedStopBlocksAnotherArm()
    {
        var feed = new BluetoothFeed(TimeProvider.System);
        feed.Bike(new(20,80,100)); feed.Recording(true);
        feed.OfferErg(new(0,350,1), (f, limits, token) => LiveErg.Run(limits, () => 100, f.Applied,
            (b, _) => b[0] == 8 ? throw new IOException() : Task.CompletedTask, _ => throw new IOException(), token));
        Assert.True(feed.EnableErg(100));
        Assert.True(SpinWait.SpinUntil(() => !feed.Erg.Busy, 2000));
        Assert.Contains("non confirmé", feed.Erg.Message);
        Assert.False(feed.EnableErg(100));
        await feed.StandDown();
    }
}
