using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SipatOnline.Engagement.Domain.Help;

namespace SipatOnline.Infrastructure.Persistence.Engagement.Help;

public sealed class HelpRequestEntityConfiguration : IEntityTypeConfiguration<HelpRequestEntity>
{
    public void Configure(EntityTypeBuilder<HelpRequestEntity> builder)
    {
        builder.ToTable("HelpRequests", "help");
        builder.HasKey(request => request.Id);
        builder.Property(request => request.Id).UseIdentityByDefaultColumn();
        builder.Property(request => request.Subject).HasMaxLength(30).IsRequired();
        builder.Property(request => request.Excerpt).HasMaxLength(HelpLimits.ExcerptLength).IsRequired();
        builder.Property(request => request.Page).HasMaxLength(HelpLimits.ContextLength);
        builder.Property(request => request.Device).HasMaxLength(HelpLimits.ContextLength);
        // what a person asked: read whenever they open the portal
        builder.HasIndex(request => new { request.RequesterId, request.ToOperation });
        // the queue of a company and the queue of the operation
        builder.HasIndex(request => new { request.TenantId, request.ToOperation, request.Status });
        builder.HasIndex(request => new { request.ToOperation, request.Status, request.WaitingSince });
        builder.HasIndex(request => request.LastMessageAt);
        builder.HasOne<HelpRequestEntity>().WithMany().HasForeignKey(request => request.OriginId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne<HelpArticleEntity>().WithMany().HasForeignKey(request => request.ArticleId).OnDelete(DeleteBehavior.SetNull);
    }
}
