using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Learning;
using SipatOnline.Infrastructure.Tenancy;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Infrastructure.Conversion;

/// <summary>How a run of ffmpeg or ffprobe ended, with what it wrote.</summary>
internal sealed record ProcessRun(int ExitCode, string Output, string Error, bool TimedOut, bool Canceled)
{
    private const int ErrorTailLength = 500;

    /// <summary>The end of <paramref name="text"/>, where ffmpeg says what went wrong; <paramref name="fallback"/> when it said nothing.</summary>
    public static string Tail(string text, string fallback)
    {
        var trimmed = text.Trim();
        if (trimmed.Length == 0) return fallback;

        return trimmed.Length <= ErrorTailLength ? trimmed : trimmed[^ErrorTailLength..];
    }
}
