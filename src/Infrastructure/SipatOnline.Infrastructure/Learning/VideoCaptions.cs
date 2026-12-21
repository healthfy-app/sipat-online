using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SipatOnline.Learning.Application.Captions;

namespace SipatOnline.Infrastructure.Learning;

/// <summary>
/// The subtitles of a video in one language, as WebVTT. One row per video and language: the Portuguese one is made from
/// the speech, other languages can be added later (a translation of the same cues, with the same times).
/// </summary>
public sealed class PlatformVideoCaptionEntity
{
    public const string Portuguese = CaptionLanguages.Portuguese;
    public const string Ready = CaptionStatus.Ready;
    /// <summary>Transcribed, but nobody speaks in the video (music only): nothing to show.</summary>
    public const string Empty = CaptionStatus.Empty;
    public const string Failed = CaptionStatus.Failed;
    /// <summary>Asked for by hand from the library: goes ahead of the rest of the queue.</summary>
    public const string Queued = CaptionStatus.Queued;
    /// <summary>Made, but turned off by the operation: kept (and downloadable), not shown in the player.</summary>
    public const string Disabled = CaptionStatus.Disabled;

    public Guid VideoId { get; set; }

    public string Language { get; set; } = Portuguese;

    public string Status { get; set; } = Ready;

    public string? Vtt { get; set; }

    public string? Error { get; set; }

    public int Attempts { get; set; }

    /// <summary>What made a translation: the model's name, or <see cref="Manual"/> for a file sent by the operation.</summary>
    public string? Engine { get; set; }

    /// <summary>Corrected by a person: the automatic translation leaves it alone unless someone asks for a new one.</summary>
    public bool Revised { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    /// <summary>
    /// When the operation put it at the front of the queue ("Passar na frente"). It counts only while it is not older
    /// than <see cref="UpdatedAt"/>: asked again or tried, the item goes back to its normal turn.
    /// </summary>
    public DateTimeOffset? PrioritizedAt { get; set; }

    public const string Manual = VideoCaption.ManualEngine;

    /// <summary>
    /// Libras, kept like one more language of the subtitles: the same sentences in the same times, each written as the
    /// signs the avatar makes (the gloss). The player never shows it as text.
    /// </summary>
    public const string SignLanguage = CaptionLanguages.SignLanguage;

    /// <summary>The languages a video can be translated to.</summary>
    public static bool IsTranslation(string language) => CaptionLanguages.IsTranslation(language);
}

public sealed class PlatformVideoCaptionEntityConfiguration : IEntityTypeConfiguration<PlatformVideoCaptionEntity>
{
    public void Configure(EntityTypeBuilder<PlatformVideoCaptionEntity> builder)
    {
        builder.ToTable("PlatformVideoCaptions", "learning");
        builder.HasKey(caption => new { caption.VideoId, caption.Language });
        builder.Property(caption => caption.Language).HasMaxLength(16).IsRequired();
        builder.Property(caption => caption.Status).HasMaxLength(16).IsRequired();
        builder.Property(caption => caption.Error).HasMaxLength(500);
        builder.Property(caption => caption.Engine).HasMaxLength(80);
        builder.HasOne<PlatformCourseVideoEntity>()
            .WithMany()
            .HasForeignKey(caption => caption.VideoId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

/// <summary>The one switch of the subtitles queue: paused, nothing new is captioned (not even what was asked for).</summary>
public sealed class CaptionQueueStateEntity
{
    public const int SingleId = 1;

    public int Id { get; set; } = SingleId;

    public bool Paused { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}

public sealed class CaptionQueueStateEntityConfiguration : IEntityTypeConfiguration<CaptionQueueStateEntity>
{
    public void Configure(EntityTypeBuilder<CaptionQueueStateEntity> builder)
    {
        builder.ToTable("CaptionQueueState", "learning");
        builder.HasKey(state => state.Id);
        builder.Property(state => state.Id).ValueGeneratedNever();
    }
}

/// <summary>The name each subtitle language shows in the player's menu.</summary>
public static class CaptionLabels
{
    public static string Of(string language) => language switch
    {
        "pt-BR" or "pt" => "Português",
        "es" => "Español",
        "en" => "English",
        PlatformVideoCaptionEntity.SignLanguage => "Libras",
        _ => language
    };
}
