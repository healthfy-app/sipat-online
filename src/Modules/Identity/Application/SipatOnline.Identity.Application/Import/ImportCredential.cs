namespace SipatOnline.Identity.Application.Import;

/// <summary>Someone the import creates (or would create, in the preview). The front joins it with the password it sent.</summary>
public sealed record ImportCredential(int Row, string Name, string Login);
