using SipatOnline.Identity.Domain.Import;

namespace SipatOnline.Identity.Application.Import;

/// <summary>
/// <c>NewUnits</c>/<c>NewSectors</c>: names the sheet brings that the company did not have; the import adds them to its lists.
/// <c>Unplaced</c>: how many of the accepted people are left without a unit, in a company that has units.
/// <c>PasswordsChanged</c>: of the people who already existed, how many get the password of the sheet (it was not theirs).
/// </summary>
public sealed record ImportResult(int Created, int Updated, int Unchanged, IReadOnlyList<ImportRejection> Rejected, IReadOnlyList<ImportCredential> Credentials,
    IReadOnlyList<string>? NewUnits = null, IReadOnlyList<string>? NewSectors = null, int Unplaced = 0, int PasswordsChanged = 0);
