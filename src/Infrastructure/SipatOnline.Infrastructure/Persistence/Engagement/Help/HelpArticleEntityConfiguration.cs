using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SipatOnline.Engagement.Domain.Help;

namespace SipatOnline.Infrastructure.Persistence.Engagement.Help;

public sealed class HelpArticleEntityConfiguration : IEntityTypeConfiguration<HelpArticleEntity>
{
    public void Configure(EntityTypeBuilder<HelpArticleEntity> builder)
    {
        builder.ToTable("HelpArticles", "help");
        builder.HasKey(article => article.Id);
        builder.Property(article => article.Id).ValueGeneratedNever();
        builder.Property(article => article.Question).HasMaxLength(HelpLimits.QuestionLength).IsRequired();
        builder.Property(article => article.Answer).HasMaxLength(HelpLimits.AnswerLength).IsRequired();
        builder.Property(article => article.Subject).HasMaxLength(30).IsRequired();
    }
}
