using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SipatOnline.Infrastructure.Chat;

/// <summary>
/// One text message of a company's chat. A null <see cref="UnitId"/> is the company's general group. A removed
/// message keeps its text until the retention ends, so who moderates can still read what was said.
/// </summary>
public sealed class ChatMessageEntity
{
    public long Id { get; set; }

    public Guid TenantId { get; set; }

    public Guid? UnitId { get; set; }

    public Guid AuthorId { get; set; }

    /// <summary>Written by the operation (shown as "Equipe SIPAT Online"), not by someone of the company.</summary>
    public bool FromOperation { get; set; }

    public string Body { get; set; } = string.Empty;

    public DateTimeOffset SentAt { get; set; }

    public DateTimeOffset? RemovedAt { get; set; }

    public Guid? RemovedBy { get; set; }

    public string? RemovalReason { get; set; }

    /// <summary>Out of the group's sight while the moderation looks at a serious report; it comes back or is removed.</summary>
    public DateTimeOffset? HiddenAt { get; set; }

    /// <summary>Kept past its time as evidence, until the operation says the case is over.</summary>
    public DateTimeOffset? PreservedAt { get; set; }

    public string? PreservedReason { get; set; }
}

/// <summary>Someone of the group told the moderation about a message.</summary>
public sealed class ChatReportEntity
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public long MessageId { get; set; }

    public Guid ReporterId { get; set; }

    /// <summary>What the report is about (see <see cref="ChatReportCategory"/>).</summary>
    public string Category { get; set; } = ChatReportCategory.Other;

    public string? Reason { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? ResolvedAt { get; set; }

    public Guid? ResolvedBy { get; set; }
}

public static class ChatReportCategory
{
    public const string Other = "outro";
    private static readonly string[] Serious = ["racismo", "assedio", "ameaca"];

    public static string Of(string? value) => value is "ofensa" || Serious.Contains(value) ? value! : Other;

    /// <summary>Discrimination, harassment and threats: the message leaves the group at once and is kept as evidence.</summary>
    public static bool IsSerious(string category) => Serious.Contains(category);
}

/// <summary>A person who reads the chat but cannot write in it.</summary>
public sealed class ChatMuteEntity
{
    public Guid TenantId { get; set; }

    public Guid UserId { get; set; }

    public Guid MutedBy { get; set; }

    public DateTimeOffset MutedAt { get; set; }

    public string? Reason { get; set; }
}

/// <summary>The person read the chat's notice (who sees the messages, for how long) and confirmed it.</summary>
public sealed class ChatAcceptanceEntity
{
    public Guid UserId { get; set; }

    public Guid TenantId { get; set; }

    public int Version { get; set; }

    public DateTimeOffset AcceptedAt { get; set; }
}

/// <summary>How far a person has read a group. <see cref="GroupId"/> is the unit, or <see cref="Guid.Empty"/> for the general group.</summary>
public sealed class ChatReadEntity
{
    public Guid UserId { get; set; }

    public Guid TenantId { get; set; }

    public Guid GroupId { get; set; }

    public long LastReadId { get; set; }
}

/// <summary>A word the operation does not let through, for every company.</summary>
public sealed class ChatBlockedWordEntity
{
    public Guid Id { get; set; }

    public string Word { get; set; } = string.Empty;

    /// <summary>The word as it is compared (see <see cref="ChatWordFilter.Key"/>); unique.</summary>
    public string WordKey { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }

    public Guid CreatedBy { get; set; }
}

/// <summary>The profile picture a person chose: a small JPEG without metadata. Apart from the user, so reading a user never carries it.</summary>
public sealed class UserPictureEntity
{
    public Guid UserId { get; set; }

    public Guid? TenantId { get; set; }

    public byte[] Data { get; set; } = [];

    public string Version { get; set; } = string.Empty;

    public DateTimeOffset UpdatedAt { get; set; }
}

public sealed class ChatMessageEntityConfiguration : IEntityTypeConfiguration<ChatMessageEntity>
{
    public void Configure(EntityTypeBuilder<ChatMessageEntity> builder)
    {
        builder.ToTable("Messages", "chat");
        builder.HasKey(message => message.Id);
        builder.Property(message => message.Id).UseIdentityByDefaultColumn();
        builder.Property(message => message.Body).HasMaxLength(2000).IsRequired();
        builder.Property(message => message.RemovalReason).HasMaxLength(200);
        builder.Property(message => message.PreservedReason).HasMaxLength(200);
        builder.HasIndex(message => new { message.TenantId, message.UnitId, message.Id });
        builder.HasIndex(message => message.SentAt);
        builder.HasIndex(message => message.AuthorId);
    }
}

public sealed class ChatReportEntityConfiguration : IEntityTypeConfiguration<ChatReportEntity>
{
    public void Configure(EntityTypeBuilder<ChatReportEntity> builder)
    {
        builder.ToTable("Reports", "chat");
        builder.HasKey(report => report.Id);
        builder.Property(report => report.Id).ValueGeneratedNever();
        builder.Property(report => report.Reason).HasMaxLength(300);
        builder.Property(report => report.Category).HasMaxLength(20).IsRequired();
        builder.HasIndex(report => new { report.MessageId, report.ReporterId }).IsUnique();
        builder.HasIndex(report => new { report.TenantId, report.ResolvedAt });
        builder.HasOne<ChatMessageEntity>().WithMany().HasForeignKey(report => report.MessageId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class ChatMuteEntityConfiguration : IEntityTypeConfiguration<ChatMuteEntity>
{
    public void Configure(EntityTypeBuilder<ChatMuteEntity> builder)
    {
        builder.ToTable("Mutes", "chat");
        builder.HasKey(mute => new { mute.TenantId, mute.UserId });
        builder.Property(mute => mute.Reason).HasMaxLength(200);
    }
}

public sealed class ChatAcceptanceEntityConfiguration : IEntityTypeConfiguration<ChatAcceptanceEntity>
{
    public void Configure(EntityTypeBuilder<ChatAcceptanceEntity> builder)
    {
        builder.ToTable("Acceptances", "chat");
        builder.HasKey(acceptance => acceptance.UserId);
        builder.Property(acceptance => acceptance.UserId).ValueGeneratedNever();
        builder.HasIndex(acceptance => acceptance.TenantId);
    }
}

public sealed class ChatReadEntityConfiguration : IEntityTypeConfiguration<ChatReadEntity>
{
    public void Configure(EntityTypeBuilder<ChatReadEntity> builder)
    {
        builder.ToTable("Reads", "chat");
        builder.HasKey(read => new { read.UserId, read.TenantId, read.GroupId });
    }
}

public sealed class ChatBlockedWordEntityConfiguration : IEntityTypeConfiguration<ChatBlockedWordEntity>
{
    public void Configure(EntityTypeBuilder<ChatBlockedWordEntity> builder)
    {
        builder.ToTable("BlockedWords", "chat");
        builder.HasKey(word => word.Id);
        builder.Property(word => word.Id).ValueGeneratedNever();
        builder.Property(word => word.Word).HasMaxLength(60).IsRequired();
        builder.Property(word => word.WordKey).HasMaxLength(60).IsRequired();
        builder.HasIndex(word => word.WordKey).IsUnique();
    }
}

public sealed class UserPictureEntityConfiguration : IEntityTypeConfiguration<UserPictureEntity>
{
    public void Configure(EntityTypeBuilder<UserPictureEntity> builder)
    {
        builder.ToTable("UserPictures", "identity");
        builder.HasKey(picture => picture.UserId);
        builder.Property(picture => picture.UserId).ValueGeneratedNever();
        builder.Property(picture => picture.Data).IsRequired();
        builder.Property(picture => picture.Version).HasMaxLength(16).IsRequired();
        builder.HasIndex(picture => picture.TenantId);
    }
}
