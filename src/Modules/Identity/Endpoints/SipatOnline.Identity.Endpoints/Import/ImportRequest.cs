using SipatOnline.Identity.Application.Import;

namespace SipatOnline.Identity.Endpoints.Import;

/// <summary>
/// <c>CreateOnly</c> is the form of one person: a line that names someone who already exists is refused instead of updating them.
/// <c>DefaultUnitId</c>: where whoever is left without a unit goes, the line not naming one and the person not having one.
/// </summary>
public sealed record ImportRequest(bool DryRun, IReadOnlyList<ImportRow> Rows, bool CreateOnly = false, Guid? DefaultUnitId = null);
