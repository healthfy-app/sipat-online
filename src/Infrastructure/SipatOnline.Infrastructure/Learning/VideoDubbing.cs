using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.Extensions.Logging;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Dubs;

namespace SipatOnline.Infrastructure.Learning;

/// <summary>
/// The dubbed sound of a video in one language: one audio file (the voice over the original, turned down), stored
/// beside the video. The picture is never touched; the player plays this file in step with it.
/// </summary>
public sealed class PlatformVideoDubEntity
{
    public const string Ready = DubStatus.Ready;
    public const string Failed = DubStatus.Failed;
    public const string Queued = DubStatus.Queued;

    public Guid VideoId { get; set; }

    public string Language { get; set; } = "es";

    public string Status { get; set; } = Queued;

    public string? Error { get; set; }

    public int Attempts { get; set; }

    /// <summary>The voice that spoke it.</summary>
    public string? Speaker { get; set; }

    /// <summary>The voice asked for: "female" or "male" (null: the one of every dub so far, a woman's).</summary>
    public string? Voice { get; set; }

    public const string Female = DubVoices.Female;
    public const string Male = DubVoices.Male;

    /// <summary>What was asked, as one of the two voices: anything but "male" is the woman's.</summary>
    public static string VoiceOf(string? asked) => DubVoices.VoiceOf(asked);

    /// <summary>How many characters were spoken: what the voice is billed by.</summary>
    public int Characters { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    /// <summary>When the operation put it at the front of the queue; counts only while not older than <see cref="UpdatedAt"/>.</summary>
    public DateTimeOffset? PrioritizedAt { get; set; }

    /// <summary>The stored file of a dub; null for a language with none.</summary>
    public static VideoRendition? RenditionOf(string language) => DubLanguages.RenditionOf(language);
}

public sealed class PlatformVideoDubEntityConfiguration : IEntityTypeConfiguration<PlatformVideoDubEntity>
{
    public void Configure(EntityTypeBuilder<PlatformVideoDubEntity> builder)
    {
        builder.ToTable("PlatformVideoDubs", "learning");
        builder.HasKey(dub => new { dub.VideoId, dub.Language });
        builder.Property(dub => dub.Language).HasMaxLength(16).IsRequired();
        builder.Property(dub => dub.Status).HasMaxLength(16).IsRequired();
        builder.Property(dub => dub.Error).HasMaxLength(500);
        builder.Property(dub => dub.Speaker).HasMaxLength(40);
        builder.Property(dub => dub.Voice).HasMaxLength(16);
        builder.HasOne<PlatformCourseVideoEntity>()
            .WithMany()
            .HasForeignKey(dub => dub.VideoId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
