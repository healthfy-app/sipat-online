using SipatOnline.Identity.Domain.Import;

namespace SipatOnline.Identity.Application.Import;

/// <summary>
/// A sheet to save, or only to preview (<c>DryRun</c>). <c>CreateOnly</c> is the form of one person: a line that names
/// someone who already exists is refused instead of updating them. <c>DefaultUnitId</c>: where whoever is left without a
/// unit goes, the line not naming one and the person not having one.
/// </summary>
public sealed record ImportParticipantsCommand(bool DryRun, IReadOnlyList<ImportRow>? Rows, bool CreateOnly = false, Guid? DefaultUnitId = null);
