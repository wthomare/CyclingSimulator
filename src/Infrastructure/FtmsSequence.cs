namespace CyclingSimulator.Infrastructure;

public static class FtmsSequence
{
    // One sequential writer for the complete trial, including its independent stop attempt.
    public static async Task RunAsync(FtmsBench plan, Func<byte[], CancellationToken, Task> send,
        Func<bool> fresh, Func<CancellationToken, Task> dwell, CancellationToken cancel)
    {
        async Task Checked(byte[] packet)
        {
            cancel.ThrowIfCancellationRequested();
            if (!fresh()) throw new IOException("Cadence périmée ou trop basse.");
            await send(packet, cancel);
        }

        await Checked([0x00]); // Only proceed after the server grants this client control.
        try
        {
            await Checked(plan.Minimum);
            await Checked([0x07]);
            foreach (var target in new[] { plan.First, plan.Second, plan.Minimum })
            {
                await dwell(cancel);
                await Checked(target);
            }
        }
        finally
        {
            // Different opcode from all loads. A timeout/refusal always ends the trial.
            try { await send([0x08, 0x01], CancellationToken.None); }
            catch (Exception ex) { throw new IOException("Arrêt NON confirmé. Cesser de pédaler et vérifier le trainer.", ex); }
        }
    }
}
