namespace SipatOnline.Identity.Application.Import;

/// <summary>
/// The password a line brings for someone who exists. <c>RecordChanged</c>: the line changes something else of the person
/// too, so they are already counted as updated.
/// </summary>
public sealed record PasswordChange(ImportPerson Person, string Password, bool RecordChanged, ImportCredential Credential);
