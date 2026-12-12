using CyclingSimulator.Infrastructure;
using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.GenericAttributeProfile;
using Windows.Storage.Streams;

internal sealed record SensorChoice(string Id, string Name);

internal static class WindowsRideSensors
{
    private static Guid Sig(int id) => Guid.Parse($"{id:x8}-0000-1000-8000-00805f9b34fb");

    internal static async Task<SensorChoice[]> Scan(CancellationToken token)
    {
        var radio = await BluetoothAdapter.GetDefaultAsync().AsTask(token);
        if (radio is null || !radio.IsLowEnergySupported) throw new IOException("Radio Bluetooth LE indisponible.");
        var list = await CyclingSimulator.BleProbe.Discovery.Find(token);
        return list.Select(d => new SensorChoice(d.Id, d.Name)).ToArray();
    }

    internal static async Task Follow(string id, bool heart, BluetoothFeed feed, Action<string> status,
        CancellationToken token)
    {
        try
        {
            while (!token.IsCancellationRequested)
            {
                try
                {
                    status("Connexion…");
                    await Listen(id, heart, feed, status, token);
                    status("Liaison interrompue · reconnexion…");
                }
                catch (Exception ex) when (!token.IsCancellationRequested)
                {
                    status(ex is IOException ? ex.Message : "Capteur inaccessible · nouvel essai…");
                }
                await Task.Delay(TimeSpan.FromSeconds(3), token);
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
    }

    private static async Task Listen(string id, bool heart, BluetoothFeed feed, Action<string> status,
        CancellationToken token)
    {
        using var setup = CancellationTokenSource.CreateLinkedTokenSource(token);
        setup.CancelAfter(TimeSpan.FromSeconds(15));
        using var device = await BluetoothLEDevice.FromIdAsync(id).AsTask(setup.Token);
        if (device is null) throw new IOException("Capteur indisponible · nouvel essai…");
        var services = new List<GattDeviceService>();
        try
        {
            async Task<GattCharacteristic?> Notify(int service, int characteristic)
            {
                var found = await device.GetGattServicesForUuidAsync(Sig(service), BluetoothCacheMode.Uncached).AsTask(setup.Token);
                services.AddRange(found.Services);
                if (found.Status != GattCommunicationStatus.Success || found.Services.Count != 1) return null;
                var chars = await found.Services[0].GetCharacteristicsForUuidAsync(Sig(characteristic),
                    BluetoothCacheMode.Uncached).AsTask(setup.Token);
                return chars.Status == GattCommunicationStatus.Success && chars.Characteristics.Count == 1 &&
                    chars.Characteristics[0].CharacteristicProperties.HasFlag(GattCharacteristicProperties.Notify)
                    ? chars.Characteristics[0] : null;
            }

            var ch = heart ? await Notify(0x180d, 0x2a37) : await Notify(0x1826, 0x2ad2) ?? await Notify(0x1818, 0x2a63);
            if (ch is null) throw new IOException(heart ? "Service cardiaque indisponible" : "Service vélo indisponible");
            var ended = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            object gate = new();
            bool closed = false;
            long last = Environment.TickCount64;
            void Close()
            {
                lock (gate)
                {
                    if (closed) return;
                    closed = true;
                    feed.Disconnected(heart);
                    ended.TrySetResult();
                }
            }
            void Connection(BluetoothLEDevice sender, object _) { if (sender.ConnectionStatus == BluetoothConnectionStatus.Disconnected) Close(); }
            void Received(GattCharacteristic sender, GattValueChangedEventArgs args)
            {
                using var buffer = DataReader.FromBuffer(args.CharacteristicValue);
                var bytes = new byte[buffer.UnconsumedBufferLength];
                buffer.ReadBytes(bytes);
                lock (gate)
                {
                    if (closed || token.IsCancellationRequested) return;
                    if (heart && BluetoothTelemetry.HeartRate(bytes) is > 0 and var bpm) feed.Heart(bpm);
                    else if (!heart && sender.Uuid == Sig(0x2ad2) && BluetoothTelemetry.IndoorBike(bytes) is {} bike) feed.Bike(bike);
                    else if (!heart && sender.Uuid == Sig(0x2a63) && BluetoothTelemetry.CyclingPower(bytes) is {} w)
                        feed.Bike(new(null, null, w));
                    else return;
                    last = Environment.TickCount64;
                }
            }
            ch.ValueChanged += Received;
            device.ConnectionStatusChanged += Connection;
            try
            {
                var result = await ch.WriteClientCharacteristicConfigurationDescriptorAsync(
                    GattClientCharacteristicConfigurationDescriptorValue.Notify).AsTask(setup.Token);
                if (result != GattCommunicationStatus.Success) throw new IOException("Abonnement refusé · nouvel essai…");
                status("Connecté");
                if (!heart && ch.Uuid == Sig(0x2ad2))
                {
                    // Discover control once, on the connection that is already receiving bike data.
                    try
                    {
                        var service = services.Single(s => s.Uuid == Sig(0x1826));
                        var all = await service.GetCharacteristicsAsync(BluetoothCacheMode.Uncached).AsTask(setup.Token);
                        if (all.Status != GattCommunicationStatus.Success)
                            throw new IOException($"Découverte FTMS · {all.Status}");
                        var ftms = new WindowsErg(all.Characteristics.ToDictionary(c => c.Uuid));
                        if (await ftms.Limits(setup.Token) is {} limits)
                        {
                            lock (gate)
                            {
                                if (!closed && !token.IsCancellationRequested) feed.OfferErg(limits, ftms.Run);
                            }
                        }
                        else status("Mesures seules · pilotage FTMS indisponible");
                    }
                    catch (Exception ex) when (!token.IsCancellationRequested)
                    {
                        status(ex is IOException ? $"Mesures seules · {ex.Message}" : "Mesures seules · vérification FTMS interrompue");
                    }
                }
                while (!ended.Task.IsCompleted)
                {
                    await Task.WhenAny(ended.Task, Task.Delay(1000, token));
                    token.ThrowIfCancellationRequested();
                    lock (gate) if (Environment.TickCount64 - last > 12000) break;
                }
            }
            finally
            {
                Close();
                // Allow the controller's stop indication to arrive before disposing its GATT service.
                if (!heart) await feed.StandDown();
                device.ConnectionStatusChanged -= Connection;
                ch.ValueChanged -= Received;
            }
        }
        finally { foreach (var service in services) service.Dispose(); }
    }
}
