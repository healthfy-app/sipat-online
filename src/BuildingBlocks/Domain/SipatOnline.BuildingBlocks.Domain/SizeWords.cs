namespace SipatOnline.BuildingBlocks.Domain;

/// <summary>How heavy a file may be, in the round number people read: "2 MB".</summary>
public static class SizeWords
{
    private const int Kilobyte = 1024, Megabyte = 1_000_000, Gigabyte = 1_000_000_000;

    /// <summary>Rounded down: a file of the size said always fits.</summary>
    public static string Of(long bytes) => bytes switch
    {
        >= Gigabyte => $"{bytes / Gigabyte} GB",
        >= Megabyte => $"{bytes / Megabyte} MB",
        _ => $"{bytes / Kilobyte} KB"
    };
}
