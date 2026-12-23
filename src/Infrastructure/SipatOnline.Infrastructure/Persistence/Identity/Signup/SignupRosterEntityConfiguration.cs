using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SipatOnline.Infrastructure.Persistence.Identity.Signup;

public sealed class SignupRosterEntityConfiguration : IEntityTypeConfiguration<SignupRosterEntity>
{
    public void Configure(EntityTypeBuilder<SignupRosterEntity> builder)
    {
        builder.ToTable("SignupRoster", "signup");
        builder.HasKey(line => line.Id);
        builder.Property(line => line.Id).ValueGeneratedNever();
        builder.Property(line => line.RegistrationNumber).HasMaxLength(64).IsRequired();
        builder.Property(line => line.Name).HasMaxLength(150).IsRequired();
        builder.HasOne<CompanyUnitEntity>().WithMany().HasForeignKey(line => line.UnitId).OnDelete(DeleteBehavior.SetNull).IsRequired(false);
        builder.HasOne<CompanySectorEntity>().WithMany().HasForeignKey(line => line.SectorId).OnDelete(DeleteBehavior.SetNull).IsRequired(false);
        builder.HasIndex(line => new { line.TenantId, line.RegistrationNumber }).IsUnique();
    }
}
