namespace SipatOnline.Identity.Application.Signup.Desk;

/// <summary><c>WithoutPicture</c>: the pictures they sent do not go with them.</summary>
public sealed record ApproveSignupsCommand(IReadOnlyList<Guid>? Ids, bool WithoutPicture);
