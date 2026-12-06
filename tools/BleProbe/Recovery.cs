using CyclingSimulator.Infrastructure;
using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.GenericAttributeProfile;

namespace CyclingSimulator.BleProbe;

internal static class Recovery
{
    // New BLE objects for the same selected device. Only Indoor Bike Data is subscribed here.
    internal static async Task<bool> WaitAsync(string id, Action<string> report, CancellationToken token)
    {
        report("Rétablir la liaison. Recherche de télémétrie pendant 60 s, commandes suspendues.");
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
        deadline.CancelAfter(TimeSpan.FromSeconds(60));
        try
        {
            while (true)
            {
                deadline.Token.ThrowIfCancellationRequested();
                using var attempt = CancellationTokenSource.CreateLinkedTokenSource(deadline.Token);
                attempt.CancelAfter(TimeSpan.FromSeconds(8));
                try
                {
                    if (await HasNewSample(id, attempt.Token)) return true;
                }
                catch (OperationCanceledException) when (!deadline.IsCancellationRequested) { }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Runtime.InteropServices.COMException) { }
                await Task.Delay(750, deadline.Token);
            }
        }
        catch (OperationCanceledException) when (!token.IsCancellationRequested) { return false; }
    }

    private static async Task<bool> HasNewSample(string id, CancellationToken token)
    {
        using var device = await BluetoothLEDevice.FromIdAsync(id).AsTask(token);
        if (device is null) return false;
        var found = await device.GetGattServicesForUuidAsync(Program.Sig(0x1826), BluetoothCacheMode.Uncached).AsTask(token);
        try
        {
            if (found.Status != GattCommunicationStatus.Success || found.Services.Count != 1) return false;
            var data = await found.Services[0].GetCharacteristicsForUuidAsync(Program.Sig(0x2ad2),
                BluetoothCacheMode.Uncached).AsTask(token);
            if (data.Status != GattCommunicationStatus.Success || data.Characteristics.Count != 1) return false;
            var ch = data.Characteristics[0];
            var received = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            void OnData(GattCharacteristic _, GattValueChangedEventArgs args)
            {
                if (BluetoothTelemetry.IndoorBike(Program.Bytes(args.CharacteristicValue)) is { CadenceRpm: not null })
                    received.TrySetResult(true);
            }
            ch.ValueChanged += OnData;
            try
            {
                if (await ch.WriteClientCharacteristicConfigurationDescriptorAsync(
                    GattClientCharacteristicConfigurationDescriptorValue.Notify).AsTask(token) != GattCommunicationStatus.Success)
                    return false;
                return await received.Task.WaitAsync(token);
            }
            finally { ch.ValueChanged -= OnData; }
        }
        finally { foreach (var service in found.Services) service.Dispose(); }
    }
}
