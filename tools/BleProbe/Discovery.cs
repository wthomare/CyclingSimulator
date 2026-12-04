using Windows.Devices.Bluetooth;
using Windows.Devices.Enumeration;

namespace CyclingSimulator.BleProbe;

internal static class Discovery
{
    internal static async Task<IReadOnlyList<DeviceInformation>> Find(CancellationToken token)
    {
        var devices = new Dictionary<string, DeviceInformation>();
        var paired = await DeviceInformation.FindAllAsync(BluetoothLEDevice.GetDeviceSelectorFromPairingState(true)).AsTask(token);
        foreach (var info in paired) devices[info.Id] = info;
        var watcher = DeviceInformation.CreateWatcher(BluetoothLEDevice.GetDeviceSelectorFromPairingState(false),
            Array.Empty<string>(), DeviceInformationKind.AssociationEndpoint);
        void Added(DeviceWatcher _, DeviceInformation info) { lock (devices) devices[info.Id] = info; }
        void Updated(DeviceWatcher _, DeviceInformationUpdate info)
        {
            lock (devices) if (devices.TryGetValue(info.Id, out var item)) item.Update(info);
        }
        void Removed(DeviceWatcher _, DeviceInformationUpdate info) { lock (devices) devices.Remove(info.Id); }
        watcher.Added += Added;
        watcher.Updated += Updated;
        watcher.Removed += Removed;
        watcher.Start();
        try { await Task.Delay(TimeSpan.FromSeconds(8), token); }
        finally
        {
            if (watcher.Status is DeviceWatcherStatus.Started or DeviceWatcherStatus.EnumerationCompleted) watcher.Stop();
            watcher.Added -= Added;
            watcher.Updated -= Updated;
            watcher.Removed -= Removed;
        }
        lock (devices) return devices.Values.Where(d => !string.IsNullOrWhiteSpace(d.Name)).OrderBy(d => d.Name).ToArray();
    }
}
