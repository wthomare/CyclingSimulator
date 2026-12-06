using System.Buffers.Binary;
using Dynastream.Fit;

namespace CyclingSimulator.Infrastructure;

public sealed record WorkoutFitSummary(int Steps, int Repeats, bool CyclingDeclared);

public static class WorkoutFit
{
    // Bench ceiling for a single structured workout, independent of HTTP Content-Length.
    internal const int MaximumBytes = 4 * 1024 * 1024;

    public static WorkoutFitSummary Inspect(byte[] bytes, CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();
        if (bytes.Length is < 14 or > MaximumBytes || bytes[0] < 12 ||
            !bytes.AsSpan(8, 4).SequenceEqual(".FIT"u8))
            throw new InvalidDataException("Signature ou taille FIT invalide.");
        uint size = BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(4));
        if (size == 0 || bytes[0] + (long)size + 2 != bytes.Length)
            throw new InvalidDataException("Longueur FIT incohérente.");

        using var stream = new MemoryStream(bytes, writable: false);
        var decoder = new Decode();
        bool fileId = false, first = true, cycling = false;
        int? declared = null;
        var indices = new HashSet<ushort>();
        int repeats = 0;
        decoder.MesgEvent += (_, args) =>
        {
            token.ThrowIfCancellationRequested();
            var m = args.mesg;
            if (first && m.Num != MesgNum.FileId) throw InvalidStructure();
            first = false;
            switch (m.Num)
            {
                case MesgNum.FileId:
                    if (fileId || new FileIdMesg(m).GetType() != Dynastream.Fit.File.Workout)
                        throw new InvalidDataException("Le fichier FIT doit contenir une séance structurée.");
                    fileId = true;
                    break;
                case MesgNum.Workout:
                    var workout = new WorkoutMesg(m);
                    if (declared.HasValue || workout.GetNumValidSteps() is not ushort count || count == 0)
                        throw InvalidStructure();
                    var sport = workout.GetSport();
                    if (sport is not (null or Sport.Generic or Sport.Cycling))
                        throw new InvalidDataException("Le sport du fichier FIT contredit le calendrier cycliste.");
                    cycling = sport == Sport.Cycling;
                    declared = count;
                    break;
                case MesgNum.WorkoutStep:
                    var step = new WorkoutStepMesg(m);
                    if (!declared.HasValue || step.GetMessageIndex() is not ushort index ||
                        index >= declared.Value || !indices.Add(index) ||
                        step.GetDurationType() is not {} duration || step.GetTargetType() is null ||
                        (duration != WktStepDuration.Open && !step.GetDurationValue().HasValue))
                        throw InvalidStructure();
                    if (duration is WktStepDuration.Time or WktStepDuration.Distance && step.GetDurationValue() == 0)
                        throw InvalidStructure();
                    if (duration == WktStepDuration.RepeatUntilStepsCmplt)
                    {
                        if (step.GetDurationValue() >= index || step.GetTargetValue() is null or 0) throw InvalidStructure();
                        repeats++;
                    }
                    break;
            }
        };
        try
        {
            if (!decoder.CheckIntegrity(stream)) throw new InvalidDataException("CRC ou intégrité FIT invalide.");
            if (!decoder.Read(stream) || !fileId || !declared.HasValue || indices.Count != declared.Value)
                throw InvalidStructure();
        }
        catch (FitException) { throw new InvalidDataException("Décodage des messages FIT impossible."); }
        return new(indices.Count, repeats, cycling);
    }

    private static InvalidDataException InvalidStructure() => new("Messages ou étapes de séance FIT incohérents.");
}
