namespace SipatOnline.Learning.Application.Quality;

public sealed record CompanyQualityScope(
    Guid CompanyId,
    string CompanyName,
    string CompanyKey,
    IReadOnlyList<SipatOption> Sipats,
    Guid? DefaultSipatId);
