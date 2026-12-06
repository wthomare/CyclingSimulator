using CyclingSimulator.Infrastructure;
using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.GenericAttributeProfile;
using Windows.Devices.Enumeration;
using Windows.Storage.Streams;

namespace CyclingSimulator.BleProbe;

internal static class Program
{
    internal static Guid Sig(int id) => Guid.Parse($"{id:x8}-0000-1000-8000-00805f9b34fb");

    internal static byte[] Bytes(IBuffer value)
    {
        using var reader = DataReader.FromBuffer(value);
        byte[] bytes = new byte[reader.UnconsumedBufferLength];
        reader.ReadBytes(bytes);
        return bytes;
    }

    private static async Task<int> Main(string[] args)
    {
        if (args is not ([] or ["--radio"] or ["--scan"] or ["--erg"] or ["--grade"] or ["--link-loss"])) return 2;
        bool trial = args is ["--erg"] or ["--grade"] or ["--link-loss"];
        if (trial && Console.IsInputRedirected) return 2;
        using var stop = new CancellationTokenSource(TimeSpan.FromMinutes(3));
        Console.CancelKeyPress += (_, e) => { e.Cancel = true; stop.Cancel(); };
        try
        {
            var adapter = await BluetoothAdapter.GetDefaultAsync().AsTask(stop.Token);
            if (adapter is null || !adapter.IsLowEnergySupported) { Console.WriteLine("Radio BLE indisponible."); return 1; }
            Console.WriteLine("Radio BLE disponible.");
            if (args is ["--radio"]) return 0;
            Console.WriteLine("Recherche des capteurs BLE pendant 8 s…");
            var devices = await Discovery.Find(stop.Token);
            if (args is ["--scan"]) { Console.WriteLine($"Périphériques nommés : {devices.Count}"); return 0; }
            for (int i = 0; i < devices.Count; i++) Console.WriteLine($"{i + 1}. {devices[i].Name}");
            if (devices.Count == 0) { Console.WriteLine("Réveiller le capteur, vérifier les autorisations Bluetooth puis relancer."); return 1; }
            Console.Write("Numéro du capteur (Entrée pour quitter) : ");
            string? line = await Console.In.ReadLineAsync(stop.Token);
            if (string.IsNullOrEmpty(line)) return 0;
            if (!int.TryParse(line, out int index) || index < 1 || index > devices.Count) return 2;
            using var device = await BluetoothLEDevice.FromIdAsync(devices[index - 1].Id).AsTask(stop.Token);
            if (device is null) { Console.WriteLine("Accès refusé ou périphérique indisponible."); return 1; }
            return trial ? await FtmsTrial.Run(device, args[0] == "--grade", args[0] == "--link-loss", stop.Token) : await Inspect(device, stop.Token);
        }
        catch (OperationCanceledException) { Console.WriteLine("Diagnostic interrompu."); return 2; }
        catch (IOException ex) { Console.Error.WriteLine(ex.Message); return 1; }
        catch (Exception ex) { Console.Error.WriteLine($"Échec WinRT {ex.GetType().Name} (0x{ex.HResult:X8})."); return 1; }
    }

    private static async Task<int> Inspect(BluetoothLEDevice device, CancellationToken token)
    {
        var result = await device.GetGattServicesAsync(BluetoothCacheMode.Uncached).AsTask(token);
        if (result.Status != GattCommunicationStatus.Success) { Console.WriteLine(result.Status); return 1; }
        var active = new List<GattCharacteristic>();
        int notifications = 0;
        try
        {
            foreach (var service in result.Services)
            {
                Console.WriteLine($"Service {service.Uuid}");
                var chars = await service.GetCharacteristicsAsync(BluetoothCacheMode.Uncached).AsTask(token);
                if (chars.Status != GattCommunicationStatus.Success) { Console.WriteLine(chars.Status); continue; }
                foreach (var ch in chars.Characteristics)
                {
                    Console.WriteLine($"  {ch.Uuid} {ch.CharacteristicProperties}");
                    if (service.Uuid == Sig(0x1826) && (ch.Uuid == Sig(0x2acc) || ch.Uuid == Sig(0x2ad8) || ch.Uuid == Sig(0x2ad6)))
                    {
                        var read = await ch.ReadValueAsync(BluetoothCacheMode.Uncached).AsTask(token);
                        Console.WriteLine(read.Status == GattCommunicationStatus.Success
                            ? $"  Capacités/plage LE {Convert.ToHexString(Bytes(read.Value))}" : $"  Lecture {read.Status}");
                    }
                    if (!((service.Uuid == Sig(0x180d) && ch.Uuid == Sig(0x2a37)) ||
                          (service.Uuid == Sig(0x1818) && ch.Uuid == Sig(0x2a63)) ||
                          (service.Uuid == Sig(0x1826) && ch.Uuid == Sig(0x2ad2)))) continue;
                    if (!ch.CharacteristicProperties.HasFlag(GattCharacteristicProperties.Notify)) continue;
                    ch.ValueChanged += Received;
                    active.Add(ch);
                    var status = await ch.WriteClientCharacteristicConfigurationDescriptorAsync(
                        GattClientCharacteristicConfigurationDescriptorValue.Notify).AsTask(token);
                    Console.WriteLine($"  Abonnement {status}");
                }
            }
            if (active.Count > 0) await Task.Delay(TimeSpan.FromSeconds(15), token);
            Console.WriteLine($"Mesures décodées : {notifications}");
            return notifications > 0 ? 0 : 1;
        }
        finally
        {
            foreach (var ch in active) ch.ValueChanged -= Received;
            foreach (var service in result.Services) service.Dispose();
        }

        void Received(GattCharacteristic ch, GattValueChangedEventArgs args)
        {
            byte[] data = Bytes(args.CharacteristicValue);
            string? sample = null;
            if (ch.Uuid == Sig(0x2a37) && BluetoothTelemetry.HeartRate(data) is int bpm) sample = $"FC {bpm} bpm";
            if (ch.Uuid == Sig(0x2a63) && BluetoothTelemetry.CyclingPower(data) is int watts) sample = $"Puissance {watts} W";
            if (ch.Uuid == Sig(0x2ad2) && BluetoothTelemetry.IndoorBike(data) is {} bike)
                sample = $"Vitesse {bike.SpeedKph} km/h | cadence {bike.CadenceRpm} tr/min | puissance {bike.Watts} W";
            if (sample is null) return;
            Interlocked.Increment(ref notifications);
            Console.WriteLine(sample);
        }
    }
}
