using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SipatOnline.Engagement.Domain.Help;

namespace SipatOnline.Infrastructure.Persistence.Engagement.Help;

public sealed class HelpMessageEntityConfiguration : IEntityTypeConfiguration<HelpMessageEntity>
{
    public void Configure(EntityTypeBuilder<HelpMessageEntity> builder)
    {
        builder.ToTable("HelpMessages", "help");
        builder.HasKey(message => message.Id);
        builder.Property(message => message.Id).UseIdentityByDefaultColumn();
        builder.Property(message => message.Body).HasMaxLength(HelpLimits.MaximumLength).IsRequired();
        builder.HasIndex(message => new { message.RequestId, message.Id });
        builder.HasIndex(message => message.AuthorId);
        builder.HasOne<HelpRequestEntity>().WithMany().HasForeignKey(message => message.RequestId).OnDelete(DeleteBehavior.Cascade);
    }
}
