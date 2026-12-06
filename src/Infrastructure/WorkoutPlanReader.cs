using CyclingSimulator.Core;
using Dynastream.Fit;

namespace CyclingSimulator.Infrastructure;

public static class WorkoutPlanReader
{
    public static TrainingPlan Read(byte[] fit, string name, int ftp)
    {
        WorkoutFit.Inspect(fit);
        var rows = new SortedDictionary<int, WorkoutStepMesg>();
        var decoder = new Decode();
        decoder.MesgEvent += (_, e) =>
        {
            if (e.mesg.Num != MesgNum.WorkoutStep) return;
            var step = new WorkoutStepMesg(e.mesg);
            rows.Add(step.GetMessageIndex()!.Value, step);
        };
        decoder.Read(new MemoryStream(fit, false));
        var result = new List<Interval>();
        var offsets = new List<int>();
        foreach (var (index, row) in rows)
        {
            offsets.Add(result.Count);
            var duration = row.GetDurationType();
            uint value = row.GetDurationValue() ?? 0;
            if (duration == WktStepDuration.RepeatUntilStepsCmplt)
            {
                var block = result.Skip(offsets[(int)value]).ToArray();
                uint repeats = row.GetTargetValue()!.Value;
                if (block.Length == 0 || (long)block.Length * repeats + result.Count > 8192) throw Unsupported();
                for (int i = 1; i < repeats; i++) result.AddRange(block);
                continue;
            }
            if (duration is not (WktStepDuration.Time or WktStepDuration.Distance) || result.Count >= 8192) throw Unsupported();
            var kind = row.GetTargetType();
            int? watts = null, cadence = null;
            if (kind is WktStepTarget.Power or WktStepTarget.Cadence)
            {
                if (row.GetTargetValue() is not (null or 0) || row.GetCustomTargetValueLow() is not uint lo ||
                    row.GetCustomTargetValueHigh() is not uint hi || hi < lo) throw Unsupported();
                if (kind == WktStepTarget.Power)
                {
                    if ((lo > 1000) != (hi > 1000) || hi > 4000) throw Unsupported();
                    double Power(uint n) => n > 1000 ? n - 1000 : n * (double)ftp / 100;
                    watts = (int)Math.Round((Power(lo) + Power(hi)) / 2);
                }
                else if (hi <= 250) cadence = (int)((lo + hi) / 2);
                else throw Unsupported();
            }
            else if (kind != WktStepTarget.Open) throw Unsupported();
            result.Add(new(row.GetWktStepNameAsString() ?? $"Intervalle {index + 1}",
                value / (duration == WktStepDuration.Time ? 1000d : 100d), duration == WktStepDuration.Distance, watts, cadence));
        }
        return new(name, result.ToArray(), ftp);
    }
    private static InvalidDataException Unsupported() => new("Cette étape FIT ne peut pas être exécutée (durée, zone ou cible non prise en charge).");
}
