using SipatOnline.Identity.Domain.Import;

namespace SipatOnline.Identity.Application.Import;

/// <summary>
/// The new password of someone who exists, as it is kept. It is saved as the individual reset saves it: the old sessions
/// stop being valid and someone locked out by the wrong password gets back in.
/// </summary>
/// <param name="Version">The state of the person the sheet read (<see cref="ImportPerson.Version"/>).</param>
public sealed record ImportedPassword(Guid PersonId, string? Version, string PasswordHash);
