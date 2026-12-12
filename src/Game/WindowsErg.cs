using System.Runtime.InteropServices.WindowsRuntime;
using CyclingSimulator.Infrastructure;
using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.GenericAttributeProfile;
using Windows.Storage.Streams;

internal sealed class WindowsErg(IReadOnlyDictionary<Guid, GattCharacteristic> chars)
{
    private static Guid Sig(int id) => Guid.Parse($"{id:x8}-0000-1000-8000-00805f9b34fb");

    private static byte[] Bytes(IBuffer value)
    {
        using var buffer = DataReader.FromBuffer(value);
        var bytes = new byte[buffer.UnconsumedBufferLength];
        buffer.ReadBytes(bytes);
        return bytes;
    }

    internal async Task<ErgLimits?> Limits(CancellationToken token)
    {
        if (!chars.TryGetValue(Sig(0x2ad9), out var control) ||
            !control.CharacteristicProperties.HasFlag(GattCharacteristicProperties.Write | GattCharacteristicProperties.Indicate) ||
            !chars.TryGetValue(Sig(0x2ada), out var status) ||
            !status.CharacteristicProperties.HasFlag(GattCharacteristicProperties.Notify)) return null;
        async Task<byte[]> Read(int id)
        {
            if (!chars.TryGetValue(Sig(id), out var ch)) return [];
            var read = await ch.ReadValueAsync(BluetoothCacheMode.Uncached).AsTask(token);
            if (read.Status != GattCommunicationStatus.Success)
                throw new IOException($"Lecture FTMS {id:X4} · {read.Status}");
            return Bytes(read.Value);
        }
        return ErgLimits.Read(await Read(0x2acc), await Read(0x2ad8));
    }

    internal async Task Run(BluetoothFeed feed, ErgLimits offered, CancellationToken token)
    {
        using var owner = new Mutex(false, @"Local\CyclingSimulator.FtmsTrial", out bool unique);
        if (!unique) throw new IOException("Canal occupé par un autre essai.");
        using var setup = CancellationTokenSource.CreateLinkedTokenSource(token);
        setup.CancelAfter(TimeSpan.FromSeconds(10));
        // Only the telemetry connection owns GATT services. Recheck live values on its handles.
        if (await Limits(setup.Token) != offered) throw new IOException("Capacités modifiées. Reconnecte le trainer.");
        var control = chars[Sig(0x2ad9)];
        var status = chars[Sig(0x2ada)];
        var gate = new object();
        TaskCompletionSource<byte>? response = null;
        byte expected = 0xff;
        void Ack(GattCharacteristic _, GattValueChangedEventArgs e)
        {
            var b = Bytes(e.CharacteristicValue);
            lock (gate) if (FtmsBench.IsResponse(b, expected)) response?.TrySetResult(b[2]);
        }
        void Status(GattCharacteristic _, GattValueChangedEventArgs e)
        {
            var b = Bytes(e.CharacteristicValue);
            if (b.Length == 0 || b[0] is 1 or 2 or 3 or 0xff) feed.CancelErg("arrêt machine ou perte de contrôle");
        }
        async Task Send(byte[] packet, CancellationToken cancel)
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancel);
            timeout.CancelAfter(TimeSpan.FromSeconds(2));
            var ack = new TaskCompletionSource<byte>(TaskCreationOptions.RunContinuationsAsynchronously);
            lock (gate) { response = ack; expected = packet[0]; }
            try
            {
                var write = packet[0] == 8 ? control.WriteValueAsync(packet.AsBuffer(), GattWriteOption.WriteWithResponse)
                    : feed.BeginWrite(cancel, () => control.WriteValueAsync(packet.AsBuffer(), GattWriteOption.WriteWithResponse));
                var result = await write.AsTask(timeout.Token);
                if (result != GattCommunicationStatus.Success)
                    throw new IOException($"Écriture FTMS {packet[0]:X2} · {result}");
                byte code = await ack.Task.WaitAsync(timeout.Token);
                if (code != 1) throw new IOException($"Commande FTMS {packet[0]:X2} refusée ({code:X2}).");
            }
            catch (OperationCanceledException) when (!cancel.IsCancellationRequested && timeout.IsCancellationRequested)
            {
                throw new IOException($"Commande FTMS {packet[0]:X2} · délai dépassé");
            }
            finally { lock (gate) response = null; }
        }
        async Task Subscribe(GattCharacteristic ch, GattClientCharacteristicConfigurationDescriptorValue value)
        {
            var result = await ch.WriteClientCharacteristicConfigurationDescriptorAsync(value).AsTask(setup.Token);
            if (result != GattCommunicationStatus.Success)
                throw new IOException($"Abonnement FTMS {value} · {result}");
        }
        control.ValueChanged += Ack;
        status.ValueChanged += Status;
        using var monitoring = CancellationTokenSource.CreateLinkedTokenSource(token);
        async Task Watch()
        {
            try { while (true) { feed.Watchdog(); await Task.Delay(100, monitoring.Token); } }
            catch (OperationCanceledException) when (monitoring.IsCancellationRequested) { }
        }
        var watch = Watch();
        try
        {
            await Subscribe(control, GattClientCharacteristicConfigurationDescriptorValue.Indicate);
            await Subscribe(status, GattClientCharacteristicConfigurationDescriptorValue.Notify);
            await LiveErg.Run(offered, () => feed.Requested, feed.Applied, Send, ct => Task.Delay(1000, ct), token, feed.Erg.Grade);
        }
        finally
        {
            monitoring.Cancel();
            await watch;
            status.ValueChanged -= Status;
            control.ValueChanged -= Ack;
        }
    }
}
