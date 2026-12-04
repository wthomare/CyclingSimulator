using System.Buffers.Binary;

namespace CyclingSimulator.Infrastructure;

public sealed record BikeMeasurement(double? SpeedKph, double? CadenceRpm, int? Watts);

public static class BluetoothTelemetry
{
    private static ushort U16(ReadOnlySpan<byte> bytes) => BinaryPrimitives.ReadUInt16LittleEndian(bytes);
    public static int? HeartRate(ReadOnlySpan<byte> bytes) =>
        bytes.Length < 2 ? null : (bytes[0] & 1) == 0 ? bytes[1] : bytes.Length >= 3 ? U16(bytes[1..]) : null;

    public static int? CyclingPower(ReadOnlySpan<byte> bytes) =>
        bytes.Length >= 4 ? BinaryPrimitives.ReadInt16LittleEndian(bytes[2..]) : null;

    public static BikeMeasurement? IndoorBike(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length < 2) return null;
        int flags = U16(bytes), offset = 2;
        double? speed = null, cadence = null;
        int? power = null;
        // FTMS Indoor Bike Data. More Data suppresses instantaneous speed.
        for (int bit = 0; bit <= 12; bit++)
        {
            bool set = (flags & (1 << bit)) != 0;
            if (bit == 0 ? set : !set) continue;
            int width = bit switch { 4 => 3, 8 => 5, 9 or 10 => 1, _ => 2 };
            if (bytes.Length < offset + width) return null;
            if (bit == 0) speed = U16(bytes[offset..]) / 100.0;
            if (bit == 2) cadence = U16(bytes[offset..]) / 2.0;
            if (bit == 6) power = BinaryPrimitives.ReadInt16LittleEndian(bytes[offset..]);
            offset += width;
        }
        return new(speed, cadence, power);
    }
}
