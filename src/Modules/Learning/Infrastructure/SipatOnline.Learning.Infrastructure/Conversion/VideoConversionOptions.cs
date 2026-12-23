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

/// <summary>The conversion of the uploads into the library versions, with ffmpeg on this machine.</summary>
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

    /// <summary>The longest a run that only touches the sound may take (the pieces for the subtitles, the mix of a dub).</summary>
    public TimeSpan SoundTimeout { get; set; } = TimeSpan.FromMinutes(30);

    /// <summary>The longest a look at a file may take: its duration, its height, one frame of it.</summary>
    public TimeSpan ProbeTimeout { get; set; } = TimeSpan.FromMinutes(1);

    /// <summary>
    /// The worker switch: true runs the conversion worker in this process. Several instances may run it
    /// (they share the queue safely), or only a dedicated converter does.
    /// </summary>
    public bool RunInBackground { get; set; } = true;

    /// <summary>How long a claimed job stays owned without a renewal before another worker may take it over.</summary>
    public TimeSpan LeaseDuration { get; set; } = TimeSpan.FromMinutes(2);

    /// <summary>How often the owner of a running job renews its lease.</summary>
    public TimeSpan LeaseRenewInterval { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>With no upload announced on this instance, the queue is looked at again after this long.</summary>
    public TimeSpan PollInterval { get; set; } = TimeSpan.FromSeconds(30);

    public ConversionSettings Settings => new(Enabled, LeaseDuration, LeaseRenewInterval, PollInterval);

    public bool HasWorkPath => !Enabled || !string.IsNullOrWhiteSpace(WorkPath);

    public bool RenewsInTime => LeaseRenewInterval > TimeSpan.Zero && LeaseRenewInterval < LeaseDuration;

    public bool HasTimes => new[] { Timeout, SoundTimeout, ProbeTimeout, PollInterval }.All(time => time > TimeSpan.Zero);
}
