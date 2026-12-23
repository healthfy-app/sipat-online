using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SipatOnline.Learning.Domain.Captions;

namespace SipatOnline.Infrastructure.Learning;

/// <summary>
/// The subtitles of a video in one language, as WebVTT. One row per video and language: the Portuguese one is made from
/// the speech, other languages can be added later (a translation of the same cues, with the same times).
/// </summary>
public sealed class PlatformVideoCaptionEntity
{
    public Guid VideoId { get; set; }

    /// <summary>One of <see cref="CaptionLanguages"/>.</summary>
    public string Language { get; set; } = CaptionLanguages.Portuguese;

    /// <summary>One of <see cref="CaptionStatus"/>.</summary>
    public string Status { get; set; } = CaptionStatus.Ready;

    public string? Vtt { get; set; }

    public string? Error { get; set; }

    public int Attempts { get; set; }

    /// <summary>What made a translation: the model's name, or <see cref="VideoCaption.ManualEngine"/> for a file sent by the operation.</summary>
    public string? Engine { get; set; }

    /// <summary>Corrected by a person: the automatic translation leaves it alone unless someone asks for a new one.</summary>
    public bool Revised { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    /// <summary>
    /// When the operation put it at the front of the queue ("Passar na frente"). It counts only while it is not older
    /// than <see cref="UpdatedAt"/>: asked again or tried, the item goes back to its normal turn.
    /// </summary>
    public DateTimeOffset? PrioritizedAt { get; set; }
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
