using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SipatOnline.Identity.Domain.Signup;

namespace SipatOnline.Infrastructure.Persistence.Identity.Signup;

public sealed class SignupLinkEntityConfiguration : IEntityTypeConfiguration<SignupLinkEntity>
{
    /// <summary>One way in at the login page for each company.</summary>
    public const string DoorIndex = "UX_SignupLinks_Door";

    public void Configure(EntityTypeBuilder<SignupLinkEntity> builder)
    {
        builder.ToTable("SignupLinks", "signup");
        builder.HasKey(link => link.Id);
        builder.Property(link => link.Id).ValueGeneratedNever();
        builder.Property(link => link.Name).HasMaxLength(SignupLinkLimits.MaximumNameLength).IsRequired();
        builder.Property(link => link.KeyHash).HasMaxLength(64).IsRequired();
        builder.Property(link => link.KeySealed).HasMaxLength(1024).IsRequired();
        builder.Property(link => link.Gate).HasConversion<int>();
        builder.Property(link => link.Registration).HasConversion<int>();
        builder.Property(link => link.Email).HasConversion<int>();
        builder.Property(link => link.Phone).HasConversion<int>();
        builder.Property(link => link.Picture).HasConversion<int>();
        builder.HasOne<CompanyUnitEntity>().WithMany().HasForeignKey(link => link.UnitId).OnDelete(DeleteBehavior.SetNull).IsRequired(false);
        builder.HasOne<CompanySectorEntity>().WithMany().HasForeignKey(link => link.SectorId).OnDelete(DeleteBehavior.SetNull).IsRequired(false);
        builder.HasIndex(link => link.KeyHash).IsUnique();
        builder.HasIndex(link => link.TenantId);
        builder.HasIndex(link => link.TenantId, DoorIndex).IsUnique().HasFilter("\"AtLogin\"");
    }
}
