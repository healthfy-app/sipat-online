using System.ComponentModel;
using System.Diagnostics;

namespace SipatOnline.IntegrationTests;

/// <summary>
/// Why the tests that need a program outside .NET cannot run here, asked once in the whole run: the attributes are built
/// for each test, and asking Docker four hundred times took minutes of a run that needed none of them.
/// </summary>
internal static class ExternalPrograms
{
    private static readonly Lazy<string?> Docker = new(() =>
        Answers("docker", "info") ? null : "A running Docker engine is required for PostgreSQL integration tests.");

    private static readonly Lazy<string?> Ffmpeg = new(() =>
        Answers("ffmpeg", "-version") && Answers("ffprobe", "-version")
            ? null
            : "ffmpeg and ffprobe are required for the transcoder integration tests.");

    /// <summary>Null when a Docker engine is running, not only installed.</summary>
    public static string? WithoutDocker => Docker.Value;

    /// <summary>Null when ffmpeg and ffprobe are on the PATH.</summary>
    public static string? WithoutFfmpeg => Ffmpeg.Value;

    private static bool Answers(string program, string arguments)
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo(program, arguments)
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            });
            return process is not null && process.WaitForExit(5000) && process.ExitCode == 0;
        }
        catch (Win32Exception)
        {
            return false;
        }
    }
}
