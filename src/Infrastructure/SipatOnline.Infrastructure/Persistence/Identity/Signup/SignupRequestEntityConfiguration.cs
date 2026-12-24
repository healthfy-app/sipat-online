using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SipatOnline.Identity.Domain.Profile;
using SipatOnline.Identity.Domain.Signup;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Infrastructure.Persistence.Identity.Signup;

public sealed class SignupRequestEntityConfiguration : IEntityTypeConfiguration<SignupRequestEntity>
{
    /// <summary>One waiting request for each login of a company.</summary>
    public const string WaitingLoginIndex = "UX_SignupRequests_Waiting_Login";
    public const string ReceiptIndex = "UX_SignupRequests_Receipt";

    public void Configure(EntityTypeBuilder<SignupRequestEntity> builder)
    {
        builder.ToTable("SignupRequests", "signup");
        builder.HasKey(request => request.Id);
        builder.Property(request => request.Id).ValueGeneratedNever();
        builder.Property(request => request.LinkName).HasMaxLength(SignupLinkLimits.MaximumNameLength).IsRequired();
        builder.Property(request => request.Status).HasConversion<int>();
        builder.Property(request => request.Name).HasMaxLength(DisplayName.MaximumLength).IsRequired();
        builder.Property(request => request.NameKey).HasMaxLength(DisplayName.MaximumLength).IsRequired();
        builder.Property(request => request.RegistrationNumber).HasMaxLength(ProfileText.MaximumRegistrationLength);
        builder.Property(request => request.Email).HasMaxLength(ProfileText.MaximumEmailLength);
        builder.Property(request => request.Phone).HasMaxLength(16);
        builder.Property(request => request.Login).HasMaxLength(LoginIdentifier.MaximumLength).IsRequired();
        builder.Property(request => request.NormalizedLogin).HasMaxLength(LoginIdentifier.MaximumLength).IsRequired();
        builder.Property(request => request.PasswordHash).HasMaxLength(512);
        builder.Property(request => request.PictureVersion).HasMaxLength(PictureVersion.Length);
        builder.Property(request => request.ReceiptHash).HasMaxLength(64).IsRequired();
        builder.HasOne<SignupLinkEntity>().WithMany().HasForeignKey(request => request.LinkId).OnDelete(DeleteBehavior.SetNull).IsRequired(false);
        builder.HasOne<CompanyUnitEntity>().WithMany().HasForeignKey(request => request.UnitId).OnDelete(DeleteBehavior.SetNull).IsRequired(false);
        builder.HasOne<CompanySectorEntity>().WithMany().HasForeignKey(request => request.SectorId).OnDelete(DeleteBehavior.SetNull).IsRequired(false);
        builder.HasIndex(request => request.ReceiptHash).IsUnique().HasDatabaseName(ReceiptIndex);
        builder.HasIndex(request => new { request.TenantId, request.NormalizedLogin }).IsUnique().HasFilter("\"Status\" = 0").HasDatabaseName(WaitingLoginIndex);
        builder.HasIndex(request => new { request.TenantId, request.Status, request.CreatedAt });
    }
}
