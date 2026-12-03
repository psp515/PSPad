namespace PSPad.Module.Tasks.Points;

public static class PointIds
{
    static readonly byte[] BoardSalt = [0x50, 0x42, 0x6f, 0x61, 0x72, 0x64, 0x2d, 0x31, 0x9a, 0x2b, 0x44, 0x01, 0x7c, 0x55, 0x13, 0xe1];
    static readonly byte[] EntrySalt = [0x50, 0x45, 0x6e, 0x74, 0x72, 0x79, 0x2d, 0x31, 0x3c, 0x81, 0x0d, 0x6a, 0xb2, 0x47, 0x29, 0x5f];
    static readonly byte[] DaySalt = [0x50, 0x44, 0x61, 0x79, 0x2d, 0x2d, 0x2d, 0x31, 0x71, 0x0e, 0xc4, 0x38, 0x5a, 0x93, 0x6d, 0x02];

    public static Guid Board(Guid userId) => From(userId, BoardSalt, 0);

    public static Guid TaskEntry(Guid userId, Guid taskId, DateOnly? occurrence) =>
        From(Combine(userId, taskId), EntrySalt, occurrence is { } day ? (ulong)day.DayNumber + 1 : 0);

    static Guid Combine(Guid first, Guid second)
    {
        var bytes = first.ToByteArray();
        var other = second.ToByteArray();
        for (var index = 0; index < bytes.Length; index++)
        {
            bytes[index] ^= (byte)(other[index] + index);
        }

        return new Guid(bytes);
    }

    public static Guid Day(Guid userId, DateOnly day) => From(userId, DaySalt, (ulong)day.DayNumber + 1);

    static Guid From(Guid seed, byte[] salt, ulong value)
    {
        var bytes = seed.ToByteArray();
        for (var index = 0; index < bytes.Length; index++)
        {
            bytes[index] ^= salt[index];
        }

        for (var index = 0; index < 8; index++)
        {
            bytes[8 + index] ^= (byte)(value >> (8 * index));
        }

        return new Guid(bytes);
    }
}
