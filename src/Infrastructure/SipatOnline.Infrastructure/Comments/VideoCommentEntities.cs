using SipatOnline.Engagement.Domain.Comments;
using SipatOnline.Engagement.Domain.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SipatOnline.Infrastructure.Comments;

/// <summary>
/// What someone wrote under a video of a training, or an answer to it. It belongs to the video inside the training, not
/// to the lesson: a day published again gives its lessons new ids, and the comments stay where they are. A removed
/// comment keeps its text until the retention ends, so who moderates can still read what was said.
/// </summary>
public sealed class VideoCommentEntity
{
    public long Id { get; set; }

    public Guid TenantId { get; set; }

    /// <summary>The training: a video that is in two trainings has the comments of each one apart.</summary>
    public Guid SipatEventId { get; set; }

    /// <summary>The video, as its lessons name it (see <c>LessonReference</c>).</summary>
    public string VideoReference { get; set; } = string.Empty;

    /// <summary>The video's name when the comment was written, for the moderation's list.</summary>
    public string VideoTitle { get; set; } = string.Empty;

    /// <summary>The comment this one answers; null for a comment. Answers have a single level.</summary>
    public long? ParentId { get; set; }

    public Guid AuthorId { get; set; }

    /// <summary>Written by the operation (shown as "Equipe SIPAT Online"), not by someone of the company.</summary>
    public bool FromOperation { get; set; }

    /// <summary>Written by who administers the company: it shows a mark beside the name.</summary>
    public bool FromCompany { get; set; }

    public string Body { get; set; } = string.Empty;

    public DateTimeOffset SentAt { get; set; }

    public DateTimeOffset? RemovedAt { get; set; }

    public Guid? RemovedBy { get; set; }

    /// <summary>Out of everyone's sight while the moderation looks at a serious report; it comes back or is removed.</summary>
    public DateTimeOffset? HiddenAt { get; set; }

    /// <summary>Kept past its time as evidence, until the operation says the case is over.</summary>
    public DateTimeOffset? PreservedAt { get; set; }
}

/// <summary>Someone told the moderation about a comment. The categories are the chat's (see <c>ReportCategory</c>).</summary>
public sealed class VideoCommentReportEntity
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public long CommentId { get; set; }

    public Guid ReporterId { get; set; }

    public string Category { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? ResolvedAt { get; set; }

    public Guid? ResolvedBy { get; set; }
}

public sealed class VideoCommentEntityConfiguration : IEntityTypeConfiguration<VideoCommentEntity>
{
    public void Configure(EntityTypeBuilder<VideoCommentEntity> builder)
    {
        builder.ToTable("Comments", "comments");
        builder.HasKey(comment => comment.Id);
        builder.Property(comment => comment.Id).UseIdentityByDefaultColumn();
        builder.Property(comment => comment.VideoReference).HasMaxLength(256).IsRequired();
        builder.Property(comment => comment.VideoTitle).HasMaxLength(200).IsRequired();
        builder.Property(comment => comment.Body).HasMaxLength(CommentLimits.MaximumLength).IsRequired();
        // the comments of a video, the newest first: what every participant who reaches the section asks
        builder.HasIndex(comment => new { comment.TenantId, comment.SipatEventId, comment.VideoReference, comment.Id })
            .HasFilter("\"ParentId\" IS NULL");
        // only the answers: counting the comments of a video never walks through every company's
        builder.HasIndex(comment => comment.ParentId).HasFilter("\"ParentId\" IS NOT NULL");
        builder.HasIndex(comment => new { comment.TenantId, comment.Id });
        builder.HasIndex(comment => comment.AuthorId);
        builder.HasIndex(comment => comment.SentAt);
        builder.HasOne<VideoCommentEntity>().WithMany().HasForeignKey(comment => comment.ParentId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class VideoCommentReportEntityConfiguration : IEntityTypeConfiguration<VideoCommentReportEntity>
{
    public void Configure(EntityTypeBuilder<VideoCommentReportEntity> builder)
    {
        builder.ToTable("CommentReports", "comments");
        builder.HasKey(report => report.Id);
        builder.Property(report => report.Id).ValueGeneratedNever();
        builder.Property(report => report.Category).HasMaxLength(20).IsRequired();
        builder.HasIndex(report => new { report.CommentId, report.ReporterId }).IsUnique();
        builder.HasIndex(report => new { report.TenantId, report.ResolvedAt });
        builder.HasOne<VideoCommentEntity>().WithMany().HasForeignKey(report => report.CommentId).OnDelete(DeleteBehavior.Cascade);
    }
}

/// <summary>Someone liked a comment under a video (or an answer). A like taken back is simply gone.</summary>
public sealed class CommentLikeEntity
{
    public long CommentId { get; set; }

    public Guid UserId { get; set; }

    public Guid TenantId { get; set; }

    public DateTimeOffset LikedAt { get; set; }
}

public sealed class CommentLikeEntityConfiguration : IEntityTypeConfiguration<CommentLikeEntity>
{
    public void Configure(EntityTypeBuilder<CommentLikeEntity> builder)
    {
        builder.ToTable("CommentLikes", "comments");
        // the likes of a comment are counted by the start of the key; a second tap is the same row
        builder.HasKey(like => new { like.CommentId, like.UserId });
        builder.HasIndex(like => new { like.TenantId, like.LikedAt });
        builder.HasIndex(like => like.UserId);
        // a comment that leaves (removed by time, or with its training) takes its likes
        builder.HasOne<VideoCommentEntity>().WithMany().HasForeignKey(like => like.CommentId).OnDelete(DeleteBehavior.Cascade);
    }
}
