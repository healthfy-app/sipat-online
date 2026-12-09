namespace SipatOnline.Identity.Application.Signup.Desk;

/// <summary>Someone waiting, as a decision about them reads them: with the password they chose and the picture they sent.</summary>
public sealed record SignupDeskRequest
{
    public Guid Id { get; init; }
    public Guid? LinkId { get; init; }
    public string Name { get; init; } = string.Empty;
    public string NameKey { get; init; } = string.Empty;
    public string? Registration { get; init; }
    public string? Email { get; init; }
    public string? Phone { get; init; }
    public Guid? UnitId { get; init; }
    public Guid? SectorId { get; init; }
    public string Login { get; init; } = string.Empty;
    public string NormalizedLogin { get; init; } = string.Empty;
    public bool LoginGenerated { get; init; }
    public string? PasswordHash { get; init; }
    public byte[]? Picture { get; init; }
    public string? PictureVersion { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
}
