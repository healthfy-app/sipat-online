using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Infrastructure.Learning;

public sealed class PlatformCourseEntityConfiguration : IEntityTypeConfiguration<PlatformCourseEntity>
{
    public void Configure(EntityTypeBuilder<PlatformCourseEntity> builder)
    {
        builder.ToTable("PlatformCourses", "learning");
        builder.HasKey(course => course.Id);
        builder.Property(course => course.Title).HasMaxLength(200).IsRequired();
        builder.Property(course => course.Description).HasMaxLength(2000);
        builder.Property(course => course.CreatedAt).IsRequired();
        builder.Property(course => course.Status).HasDefaultValue(0).IsRequired();
        builder.Property(course => course.GamificationEnabled).HasDefaultValue(false).IsRequired();
        builder.Property(course => course.GameType).HasDefaultValue(0).IsRequired();
        builder.Property(course => course.CoverContentType).HasMaxLength(50);
        builder.Property(course => course.IsReadySipat).HasDefaultValue(false).IsRequired();
        builder.Property(course => course.OpensByDay).HasDefaultValue(false).IsRequired();
        builder.HasIndex(course => course.CreatedAt);
        builder.HasIndex(course => course.TenantId);
    }
}

public sealed class PlatformCourseCoverEntityConfiguration :
    IEntityTypeConfiguration<PlatformCourseCoverEntity>
{
    public void Configure(EntityTypeBuilder<PlatformCourseCoverEntity> builder)
    {
        builder.ToTable("PlatformCourseCovers", "learning");
        builder.HasKey(cover => cover.CourseId);
        builder.Property(cover => cover.Data).IsRequired();
        builder.HasOne<PlatformCourseEntity>()
            .WithOne()
            .HasForeignKey<PlatformCourseCoverEntity>(cover => cover.CourseId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class PlatformCourseVideoEntityConfiguration :
    IEntityTypeConfiguration<PlatformCourseVideoEntity>
{
    public void Configure(EntityTypeBuilder<PlatformCourseVideoEntity> builder)
    {
        builder.ToTable("PlatformCourseVideos", "learning");
        builder.HasKey(video => video.Id);
        builder.Property(video => video.Title).HasMaxLength(200).IsRequired();
        builder.Property(video => video.ContentType).HasMaxLength(100).IsRequired();
        builder.Property(video => video.SizeBytes).IsRequired();
        builder.Property(video => video.DurationMilliseconds).IsRequired();
        builder.Property(video => video.CreatedAt).IsRequired();
        builder.Property(video => video.Status).HasMaxLength(16).IsRequired().HasDefaultValue("Ready");
        builder.Property(video => video.ProcessingError).HasMaxLength(500);
        builder.Property(video => video.HasSd480).IsRequired().HasDefaultValue(false);
        builder.Property(video => video.HasFhd1080).IsRequired().HasDefaultValue(false);
        builder.Property(video => video.Provider).HasMaxLength(16).IsRequired().HasDefaultValue("Sipat");
        builder.Property(video => video.ExternalId).HasMaxLength(ExternalVideoLink.MaximumIdLength);
        builder.Property(video => video.ThumbnailContentType).HasMaxLength(50);
        builder.HasIndex(video => video.CreatedAt);
        builder.HasIndex(video => video.OwnerTenantId);
        builder.HasIndex(video => new { video.Provider, video.ExternalId })
            .IsUnique()
            .HasFilter("\"ExternalId\" IS NOT NULL");
    }
}

public sealed class PlatformCourseVideoLinkEntityConfiguration :
    IEntityTypeConfiguration<PlatformCourseVideoLinkEntity>
{
    public void Configure(EntityTypeBuilder<PlatformCourseVideoLinkEntity> builder)
    {
        builder.ToTable("PlatformCourseVideoLinks", "learning");
        builder.HasKey(link => new { link.CourseId, link.VideoId });
        builder.HasOne(link => link.Course)
            .WithMany(course => course.VideoLinks)
            .HasForeignKey(link => link.CourseId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(link => link.Video)
            .WithMany(video => video.CourseLinks)
            .HasForeignKey(link => link.VideoId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Property(link => link.TitleOverride).HasMaxLength(200);
        builder.HasOne<PlatformCourseLessonEntity>()
            .WithMany()
            .HasForeignKey(link => link.LessonId)
            .OnDelete(DeleteBehavior.SetNull);
        builder.HasIndex(link => new { link.CourseId, link.Position });
    }
}

public sealed class PlatformCourseLessonEntityConfiguration :
    IEntityTypeConfiguration<PlatformCourseLessonEntity>
{
    public void Configure(EntityTypeBuilder<PlatformCourseLessonEntity> builder)
    {
        builder.ToTable("PlatformCourseLessons", "learning");
        builder.HasKey(lesson => lesson.Id);
        builder.Property(lesson => lesson.Id).ValueGeneratedNever();
        builder.Property(lesson => lesson.Title).HasMaxLength(200).IsRequired();
        builder.Property(lesson => lesson.Description).HasMaxLength(2000);
        builder.Property(lesson => lesson.Subject).HasMaxLength(120);
        builder.HasOne(lesson => lesson.Course)
            .WithMany(course => course.Lessons)
            .HasForeignKey(lesson => lesson.CourseId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(lesson => new { lesson.CourseId, lesson.Position });
    }
}

public sealed class GameModuleEntityConfiguration : IEntityTypeConfiguration<GameModuleEntity>
{
    public void Configure(EntityTypeBuilder<GameModuleEntity> builder)
    {
        builder.ToTable("GameModules", "learning");
        builder.HasKey(module => module.Id);
        builder.Property(module => module.Title).HasMaxLength(200).IsRequired();
        builder.Property(module => module.QuestionsJson).IsRequired();
        builder.Property(module => module.CreatedAt).IsRequired();
    }
}

public sealed class PlatformCourseModuleLinkEntityConfiguration :
    IEntityTypeConfiguration<PlatformCourseModuleLinkEntity>
{
    public void Configure(EntityTypeBuilder<PlatformCourseModuleLinkEntity> builder)
    {
        builder.ToTable("PlatformCourseModuleLinks", "learning");
        builder.HasKey(link => link.Id);
        builder.HasOne(link => link.Course)
            .WithMany(course => course.ModuleLinks)
            .HasForeignKey(link => link.CourseId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(link => link.Module)
            .WithMany()
            .HasForeignKey(link => link.ModuleId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(link => new { link.CourseId, link.Order });
    }
}

public sealed class PlatformVideoCheckpointEntityConfiguration :
    IEntityTypeConfiguration<PlatformVideoCheckpointEntity>
{
    public void Configure(EntityTypeBuilder<PlatformVideoCheckpointEntity> builder)
    {
        builder.ToTable("PlatformVideoCheckpoints", "learning");
        builder.HasKey(checkpoint => checkpoint.Id);
        builder.HasOne(checkpoint => checkpoint.Video)
            .WithMany(video => video.Checkpoints)
            .HasForeignKey(checkpoint => checkpoint.VideoId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(checkpoint => checkpoint.Module)
            .WithMany()
            .HasForeignKey(checkpoint => checkpoint.ModuleId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<PlatformCourseEntity>()
            .WithMany()
            .HasForeignKey(checkpoint => checkpoint.CourseId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(checkpoint => new { checkpoint.VideoId, checkpoint.TimeMilliseconds });
        builder.HasIndex(checkpoint => new { checkpoint.CourseId, checkpoint.VideoId });
    }
}

public sealed class PlatformVideoThumbnailEntityConfiguration : IEntityTypeConfiguration<PlatformVideoThumbnailEntity>
{
    public void Configure(EntityTypeBuilder<PlatformVideoThumbnailEntity> builder)
    {
        builder.ToTable("PlatformVideoThumbnails", "learning");
        builder.HasKey(thumbnail => thumbnail.VideoId);
        builder.Property(thumbnail => thumbnail.Data).IsRequired();
        builder.HasOne<PlatformCourseVideoEntity>()
            .WithOne()
            .HasForeignKey<PlatformVideoThumbnailEntity>(thumbnail => thumbnail.VideoId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
