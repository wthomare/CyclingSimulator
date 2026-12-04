using System.Diagnostics;
using CyclingSimulator.Core;
using CyclingSimulator.Infrastructure;
using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.GenericAttributeProfile;
using Windows.Storage.Streams;
using System.Runtime.InteropServices.WindowsRuntime;

namespace CyclingSimulator.BleProbe;

internal static class FtmsTrial
{
    internal static async Task<int> Run(BluetoothLEDevice device, bool slope, CancellationToken token)
    {
        using var owner = new Mutex(false, @"Local\CyclingSimulator.FtmsTrial", out bool unique);
        if (!unique) { Console.WriteLine("Un essai possède déjà le canal."); return 1; }
        var services = await device.GetGattServicesForUuidAsync(Program.Sig(0x1826), BluetoothCacheMode.Uncached).AsTask(token);
        try
        {
            if (services.Status != GattCommunicationStatus.Success || services.Services.Count != 1)
            { Console.WriteLine("Service FTMS unique indisponible."); return 1; }
            var result = await services.Services[0].GetCharacteristicsAsync(BluetoothCacheMode.Uncached).AsTask(token);
            if (result.Status != GattCommunicationStatus.Success) return 1;
            var chars = result.Characteristics.ToDictionary(ch => ch.Uuid);
            GattCharacteristic? Find(int id) => chars.GetValueOrDefault(Program.Sig(id));
            async Task<byte[]> Read(int id)
            {
                if (Find(id) is not {} ch) return [];
                var r = await ch.ReadValueAsync(BluetoothCacheMode.Uncached).AsTask(token);
                return r.Status == GattCommunicationStatus.Success ? Program.Bytes(r.Value) : [];
            }
            byte[] features = await Read(0x2acc);
            byte[] range = slope ? [] : await Read(0x2ad8);
            var plan = FtmsBench.FromFeatures(slope, features, range);
            if (plan is null || Find(0x2ad9) is not {} control || Find(0x2ad2) is not {} bike || Find(0x2ada) is not {} status ||
                !control.CharacteristicProperties.HasFlag(GattCharacteristicProperties.Write | GattCharacteristicProperties.Indicate))
            { Console.WriteLine("Mode, plage ou caractéristiques de sécurité incompatibles."); return 1; }

            string mode = slope ? "PENTE" : "ERG";
            Console.WriteLine($"Essai {mode} sur {device.Name}. Fermer les autres applis. Ctrl+C pour arrêter.");
            Console.WriteLine(slope ? "Paliers 0 %, 0,10 %, 0,20 %. Vérifier ces limites sur le modèle." :
                $"Paliers {plan.Minimum[1]}, {plan.First[1]}, {plan.Second[1]} W.");
            Console.Write($"Pour commencer en pédalant, saisir {mode} : ");
            if (Console.IsInputRedirected || await Console.In.ReadLineAsync(token) != mode) return 2;
            return await Exercise(device, control, bike, status, plan, token);
        }
        finally { foreach (var service in services.Services) service.Dispose(); }
    }

    private static async Task<int> Exercise(BluetoothLEDevice device, GattCharacteristic control,
        GattCharacteristic bike, GattCharacteristic status, FtmsBench plan, CancellationToken token)
    {
        var clock = Stopwatch.StartNew();
        TrainerSample? sample = null;
        using var safety = CancellationTokenSource.CreateLinkedTokenSource(token);
        var ct = safety.Token;
        var gate = new object();
        TaskCompletionSource<byte>? response = null;
        byte expected = 0;

        void OnBike(GattCharacteristic _, GattValueChangedEventArgs e)
        {
            if (BluetoothTelemetry.IndoorBike(Program.Bytes(e.CharacteristicValue)) is not { CadenceRpm: {} rpm } reading) return;
            Volatile.Write(ref sample, new(clock.Elapsed, reading.Watts, rpm, reading.SpeedKph, MeasurementSource.Bluetooth));
            if (rpm < 50 || rpm > 250) safety.Cancel();
        }
        void OnStatus(GattCharacteristic _, GattValueChangedEventArgs e)
        {
            var bytes = Program.Bytes(e.CharacteristicValue);
            if (bytes.Length == 0 || bytes[0] is 0x01 or 0x02 or 0x03 or 0xff) safety.Cancel();
        }
        void OnConnection(BluetoothLEDevice sender, object _) { if (sender.ConnectionStatus != BluetoothConnectionStatus.Connected) safety.Cancel(); }
        void OnAck(GattCharacteristic _, GattValueChangedEventArgs e)
        {
            byte[] bytes = Program.Bytes(e.CharacteristicValue);
            lock (gate) if (FtmsBench.IsResponse(bytes, expected)) response?.TrySetResult(bytes[2]);
        }

        async Task Command(byte[] packet, CancellationToken cancel)
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancel);
            timeout.CancelAfter(TimeSpan.FromSeconds(2));
            var ack = new TaskCompletionSource<byte>(TaskCreationOptions.RunContinuationsAsynchronously);
            lock (gate) { expected = packet[0]; response = ack; }
            try
            {
                var sent = await control.WriteValueAsync(packet.AsBuffer(), GattWriteOption.WriteWithResponse).AsTask(timeout.Token);
                if (sent != GattCommunicationStatus.Success) throw new IOException($"GATT {sent}");
                byte result = await ack.Task.WaitAsync(timeout.Token);
                Console.WriteLine($"FTMS {packet[0]:X2}, réponse {result:X2}");
                if (result != 1) throw new IOException($"Refus FTMS {result:X2}");
            }
            finally { lock (gate) response = null; }
        }

        async Task Subscribe(GattCharacteristic ch, GattClientCharacteristicConfigurationDescriptorValue value)
        {
            if (await ch.WriteClientCharacteristicConfigurationDescriptorAsync(value).AsTask(ct) != GattCommunicationStatus.Success)
                throw new IOException("Abonnement GATT refusé.");
        }

        bool Fresh() => SensorSafety.CanLoad(Volatile.Read(ref sample), clock.Elapsed);
        async Task Watch()
        {
            while (!ct.IsCancellationRequested)
            {
                if (!Fresh()) { safety.Cancel(); return; }
                await Task.Delay(100, ct);
            }
        }

        Task? watchdog = null;
        bike.ValueChanged += OnBike;
        control.ValueChanged += OnAck;
        status.ValueChanged += OnStatus;
        device.ConnectionStatusChanged += OnConnection;
        try
        {
            await Subscribe(control, GattClientCharacteristicConfigurationDescriptorValue.Indicate);
            await Subscribe(status, GattClientCharacteristicConfigurationDescriptorValue.Notify);
            await Subscribe(bike, GattClientCharacteristicConfigurationDescriptorValue.Notify);
            var deadline = clock.Elapsed + TimeSpan.FromSeconds(10);
            while (!Fresh() && clock.Elapsed < deadline) await Task.Delay(100, ct);
            if (!Fresh()) throw new IOException("Cadence fraîche indisponible.");
            watchdog = Watch();
            await FtmsSequence.RunAsync(plan, Command, Fresh, cancel => Task.Delay(2000, cancel), ct);
        }
        finally
        {
            safety.Cancel();
            if (watchdog is not null) try { await watchdog; } catch (OperationCanceledException) { }
            device.ConnectionStatusChanged -= OnConnection;
            bike.ValueChanged -= OnBike;
            status.ValueChanged -= OnStatus;
            control.ValueChanged -= OnAck;
        }
        return 0;
    }
}
