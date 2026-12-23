using Xunit;

namespace SipatOnline.IntegrationTests;

/// <summary>Needs ffmpeg and ffprobe on the PATH.</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class FfmpegFactAttribute : FactAttribute
{
    public FfmpegFactAttribute() => Skip = ExternalPrograms.WithoutFfmpeg;
}
