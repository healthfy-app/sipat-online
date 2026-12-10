using System.Diagnostics;
using System.Globalization;
using System.Text;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Infrastructure.Conversion;

public sealed class VideoConversionOptions
{
    public const string SectionName = "SipatOnline:VideoConversion";

    public bool Enabled { get; set; }

    /// <summary>Folder for the temporary files of a conversion.</summary>
    public string WorkPath { get; set; } = string.Empty;

    public string FfmpegPath { get; set; } = "ffmpeg";

    public string FfprobePath { get; set; } = "ffprobe";

    /// <summary>
    /// The longest one ffmpeg run may take. Only a guard against an ffmpeg that hangs (it would hold every video behind
    /// it): long enough that a real video, converted at low priority on a small machine, never reaches it.
    /// </summary>
    public TimeSpan Timeout { get; set; } = TimeSpan.FromHours(12);

    /// <summary>
    /// The worker switch: true runs the conversion worker in this process. Several instances may run it
    /// (they share the queue safely), or only a dedicated converter does.
    /// </summary>
    public bool RunInBackground { get; set; } = true;

    /// <summary>How long a claimed job stays owned without a renewal before another worker may take it over.</summary>
    public TimeSpan LeaseDuration { get; set; } = TimeSpan.FromMinutes(2);

    /// <summary>How often the owner of a running job renews its lease.</summary>
    public TimeSpan LeaseRenewInterval { get; set; } = TimeSpan.FromSeconds(30);
}
