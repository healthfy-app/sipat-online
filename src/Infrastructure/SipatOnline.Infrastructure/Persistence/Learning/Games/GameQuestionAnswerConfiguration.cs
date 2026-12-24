using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SipatOnline.Infrastructure.Persistence.Learning.Games;

public sealed class GameQuestionAnswerConfiguration : IEntityTypeConfiguration<GameQuestionAnswerEntity>
{
    public void Configure(EntityTypeBuilder<GameQuestionAnswerEntity> builder)
    {
        builder.ToTable("GameQuestionAnswers", "learning");
        builder.HasKey(item => new { item.TenantId, item.ParticipantId, item.GameModuleId, item.QuestionIndex });
        builder.HasIndex(item => new { item.TenantId, item.GameModuleId });
    }
}
