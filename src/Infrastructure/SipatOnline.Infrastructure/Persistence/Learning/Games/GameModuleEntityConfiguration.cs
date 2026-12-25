using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Infrastructure.Persistence.Learning.Games;

public sealed class GameModuleEntityConfiguration : IEntityTypeConfiguration<GameModuleEntity>
{
    public void Configure(EntityTypeBuilder<GameModuleEntity> builder)
    {
        builder.ToTable("GameModules", "learning");
        builder.HasKey(module => module.Id);
        builder.Property(module => module.Title).HasMaxLength(GameLimits.MaximumTitleLength).IsRequired();
        builder.Property(module => module.QuestionsJson).IsRequired();
        builder.Property(module => module.CreatedAt).IsRequired();
    }
}
