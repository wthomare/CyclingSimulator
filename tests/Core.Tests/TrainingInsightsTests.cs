using CyclingSimulator.Core;
using Xunit;

public class TrainingInsightsTests
{
    private static IEnumerable<Observation> Stable(int watts=200) =>
        Enumerable.Range(1,1500).Select(i=>new Observation(i,i*1000L,watts,i<=900 ? 135 : 150,true,200));

    [Fact]
    public void ComparesEqualContinuousHalvesAndRespectsGaps()
    {
        RideQuality Inspect(IEnumerable<Observation> data)=>Fitness.Analyse(data,null,200).Quality;
        var quality=Inspect(Stable());
        Assert.Equal(10,quality.DriftPercent!.Value,5);
        Assert.Equal(300,quality.DriftStart);
        Assert.Equal(0,quality.VariationPercent);
        Assert.Equal(1500,quality.ErgHits);
        Assert.Null(Inspect(Stable().Where(s=>s.Slot!=600)).DriftPercent);
        Assert.Null(Inspect(Stable().Select(s=>s.Slot==620 ? s with {Bpm=null}:s)).DriftPercent);
        Assert.Null(Inspect(Stable().Select(s=>s.Slot>900 ? s with {Watts=270}:s)).DriftPercent);
        var gap=Inspect(Stable().Select(s=>s.Slot==501 ? s with {Watts=null}:s));
        Assert.Null(gap.VariationPercent);
        Assert.Null(gap.DriftPercent);
        Assert.Equal(1499,gap.ErgHits);
        Assert.Equal(1500,gap.ErgSeconds);
        Assert.Null(Inspect(Stable(0)).DriftPercent);
    }

    [Fact]
    public void ComparesDistinctWeeksAndMonthsWithoutMixingSourcesOrInferringRest()
    {
        var day=DateTime.Today;
        Activity Ride(int days,int watts=200)=>new(day.AddDays(-days),"Test",false,null,null,
            Fitness.Analyse(Stable(watts),null,200),Rpe:7);
        Activity[] samples=[Ride(0,220),Ride(7),Ride(14),Ride(21),Ride(28),Ride(56,900),Ride(-1,900),Ride(0,900) with {Simulated=true}];
        var report=TrainingInsights.Calculate(samples,day,false);
        Assert.Equal(1,report.ActiveDays);
        Assert.Equal(7,report.MeanRpe);
        Assert.Equal(1500/36d,report.PreviousWeeklyStress!.Value,5);
        Assert.Equal(1500*1.21/36,report.WeekStress!.Value,5);
        Assert.Equal(1500*.21/36,report.LoadDifference!.Value,5);
        Assert.All(report.Changes,c=>Assert.Equal(10,c!.Value,6));
        var sparse=TrainingInsights.Calculate([Ride(1),Ride(4) with {Results=Fitness.Analyse([],null,null)}],day,false);
        Assert.Equal(1,sparse.Known);
        Assert.Null(sparse.WeekStress);
        Assert.Null(sparse.PreviousWeeklyStress);
        Assert.All(sparse.Changes,c=>Assert.Null(c));
        Assert.Null(TrainingInsights.Calculate([],day,true).MeanRpe);
    }
}
