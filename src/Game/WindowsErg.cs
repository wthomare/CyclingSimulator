using System.Runtime.InteropServices.WindowsRuntime;
using CyclingSimulator.Infrastructure;
using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.GenericAttributeProfile;
using Windows.Storage.Streams;

internal static class WindowsErg
{
    internal static Guid Sig(int id) => Guid.Parse($"{id:x8}-0000-1000-8000-00805f9b34fb");

    internal static byte[] Bytes(IBuffer value)
    {
        using var buffer = DataReader.FromBuffer(value);
        var bytes = new byte[buffer.UnconsumedBufferLength];
        buffer.ReadBytes(bytes);
        return bytes;
    }

    internal static async Task<ErgLimits?> Limits(IReadOnlyDictionary<Guid, GattCharacteristic> chars, CancellationToken token)
    {
        if (!chars.TryGetValue(Sig(0x2ad9), out var control) ||
            !control.CharacteristicProperties.HasFlag(GattCharacteristicProperties.Write | GattCharacteristicProperties.Indicate) ||
            !chars.TryGetValue(Sig(0x2ada), out var status) ||
            !status.CharacteristicProperties.HasFlag(GattCharacteristicProperties.Notify)) return null;
        async Task<byte[]> Read(int id)
        {
            if (!chars.TryGetValue(Sig(id), out var ch)) return [];
            var read = await ch.ReadValueAsync(BluetoothCacheMode.Uncached).AsTask(token);
            return read.Status == GattCommunicationStatus.Success ? Bytes(read.Value) : [];
        }
        return ErgLimits.Read(await Read(0x2acc), await Read(0x2ad8));
    }

    internal static async Task Run(string deviceId, BluetoothFeed feed, ErgLimits offered, CancellationToken token)
    {
        using var owner = new Mutex(false, @"Local\CyclingSimulator.FtmsTrial", out bool unique);
        if (!unique) throw new IOException("Canal occupé par un autre essai.");
        using var setup = CancellationTokenSource.CreateLinkedTokenSource(token);
        setup.CancelAfter(TimeSpan.FromSeconds(10));
        using var device = await BluetoothLEDevice.FromIdAsync(deviceId).AsTask(setup.Token);
        if (device is null) throw new IOException("Trainer indisponible.");
        var result = await device.GetGattServicesForUuidAsync(Sig(0x1826), BluetoothCacheMode.Uncached).AsTask(setup.Token);
        try
        {
            if (result.Status != GattCommunicationStatus.Success || result.Services.Count != 1)
                throw new IOException("Service FTMS indisponible.");
            var all = await result.Services[0].GetCharacteristicsAsync(BluetoothCacheMode.Uncached).AsTask(setup.Token);
            if (all.Status != GattCommunicationStatus.Success) throw new IOException("Caractéristiques FTMS indisponibles.");
            var chars = all.Characteristics.ToDictionary(c => c.Uuid);
            if (await Limits(chars, setup.Token) != offered) throw new IOException("Capacités modifiées. Reconnecte le trainer.");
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
            void Connection(BluetoothLEDevice d, object _) { if (d.ConnectionStatus == BluetoothConnectionStatus.Disconnected) feed.CancelErg("liaison perdue"); }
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
                    if (await write.AsTask(timeout.Token) != GattCommunicationStatus.Success)
                        throw new IOException("Écriture FTMS refusée.");
                    byte code = await ack.Task.WaitAsync(timeout.Token);
                    if (code != 1) throw new IOException($"Commande FTMS refusée ({code:X2}).");
                }
                finally { lock (gate) response = null; }
            }
            async Task Subscribe(GattCharacteristic ch, GattClientCharacteristicConfigurationDescriptorValue value)
            {
                if (await ch.WriteClientCharacteristicConfigurationDescriptorAsync(value).AsTask(setup.Token) != GattCommunicationStatus.Success)
                    throw new IOException("Abonnement de sécurité refusé.");
            }
            control.ValueChanged += Ack;
            status.ValueChanged += Status;
            device.ConnectionStatusChanged += Connection;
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
                device.ConnectionStatusChanged -= Connection;
                status.ValueChanged -= Status;
                control.ValueChanged -= Ack;
            }
        }
        finally { foreach (var service in result.Services) service.Dispose(); }
    }
}
