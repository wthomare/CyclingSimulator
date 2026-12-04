using System.Buffers.Binary;

namespace CyclingSimulator.Infrastructure;

// Three fixed setpoints, only for the supervised bench. The technician selects one mode per connection.
public sealed record FtmsBench(byte[] Minimum, byte[] First, byte[] Second)
{
    public static FtmsBench? FromFeatures(bool slope, ReadOnlySpan<byte> features, ReadOnlySpan<byte> range)
    {
        if (features.Length != 8) return null;
        uint targets = BinaryPrimitives.ReadUInt32LittleEndian(features[4..]);
        if (slope)
        {
            if ((targets & (1u << 13)) == 0) return null;
            // Hundredths of one percent, no wind. The operator verifies the physical slope envelope.
            byte[] Grade(byte hundredths) => [0x11, 0, 0, hundredths, 0, 35, 0];
            return new(Grade(0), Grade(10), Grade(20));
        }
        if ((targets & (1u << 3)) == 0 || range.Length != 6) return null;
        int min = BinaryPrimitives.ReadInt16LittleEndian(range);
        int max = BinaryPrimitives.ReadInt16LittleEndian(range[2..]);
        int increment = BinaryPrimitives.ReadUInt16LittleEndian(range[4..]);
        // Only accept devices where a low, non-negative starting point and small steps exist.
        if (min < 0 || min > 25 || increment is < 1 or > 5 || min + 2 * increment > max) return null;
        byte[] Power(int watts) => [0x05, (byte)watts, 0];
        return new(Power(min), Power(min + increment), Power(min + 2 * increment));
    }

    public static bool IsResponse(ReadOnlySpan<byte> data, byte opcode) =>
        data.Length == 3 && data[0] == 0x80 && data[1] == opcode;
}
