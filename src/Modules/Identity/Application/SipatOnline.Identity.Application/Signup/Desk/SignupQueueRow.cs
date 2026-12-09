namespace SipatOnline.Identity.Application.Signup.Desk;

/// <summary>Someone waiting, as the list reads them: without the picture, which is asked for by its own address.</summary>
public sealed record SignupQueueRow(Guid Id, string Name, string NameKey, string? Registration, string? Email, string? Phone, Guid? UnitId, Guid? SectorId,
    string Login, string NormalizedLogin, bool LoginGenerated, Guid? LinkId, string LinkName, DateTimeOffset CreatedAt, string? PictureVersion);
