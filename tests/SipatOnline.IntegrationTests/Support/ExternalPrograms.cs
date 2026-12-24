using System.ComponentModel;
using System.Diagnostics;

namespace SipatOnline.IntegrationTests.Support;

/// <summary>
/// Why the tests that need a program outside .NET cannot run here, asked once in the whole run: the attributes are built
/// for each test, and asking Docker four hundred times took minutes of a run that needed none of them.
/// </summary>
internal static class ExternalPrograms
{
    /// <summary>One slow answer would skip the whole suite: what it is asked for decides about every test there is.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    /// <summary>The CI's machine has both programs: there the tests run whatever they answer, and without them they fail, instead of a green run that tested nothing.</summary>
    private static readonly bool OnTheCi = Environment.GetEnvironmentVariable("CI") == "true";

    private static readonly Lazy<string?> Docker = new(() =>
        OnTheCi || Answers("docker", "info") ? null : "A running Docker engine is required for PostgreSQL integration tests.");

    private static readonly Lazy<string?> Ffmpeg = new(() =>
        OnTheCi || (Answers("ffmpeg", "-version") && Answers("ffprobe", "-version"))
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
            if (process is null) return false;
            // read to the end: a program that says much waits forever for somebody to read it
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
            if (process.WaitForExit(Patience)) return process.ExitCode == 0;
            process.Kill(entireProcessTree: true);
            return false;
        }
        catch (Win32Exception)
        {
            return false;
        }
    }
}
