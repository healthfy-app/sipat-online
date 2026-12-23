using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SipatOnline.Infrastructure.Persistence.Identity;

public sealed class LoginAttemptWindowEntityConfiguration : IEntityTypeConfiguration<LoginAttemptWindowEntity>
{
    public void Configure(EntityTypeBuilder<LoginAttemptWindowEntity> builder)
    {
        builder.ToTable("LoginAttemptWindows", "identity");
        builder.HasKey(window => new { window.Key, window.WindowStart });
        builder.Property(window => window.Key).HasMaxLength(64);
        builder.HasIndex(window => window.WindowStart);
    }
}
