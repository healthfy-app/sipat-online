using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SipatOnline.Infrastructure.Persistence.Learning.Videos;

namespace SipatOnline.Infrastructure.Persistence.Learning.Games;

public sealed class GameSubjectLinkEntityConfiguration : IEntityTypeConfiguration<GameSubjectLinkEntity>
{
    public void Configure(EntityTypeBuilder<GameSubjectLinkEntity> builder)
    {
        builder.ToTable("GameSubjectLinks", "learning");
        builder.HasKey(item => new { item.SubjectId, item.ModuleId });
        builder.HasIndex(item => item.ModuleId);
        // the link leaves with the game or with the assunto
        builder.HasOne<VideoSubjectEntity>().WithMany().HasForeignKey(item => item.SubjectId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<GameModuleEntity>().WithMany().HasForeignKey(item => item.ModuleId).OnDelete(DeleteBehavior.Cascade);
    }
}
