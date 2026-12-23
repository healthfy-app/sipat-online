namespace SipatOnline.Learning.Application.CompanyVideos;

/// <param name="Gigabytes">The room for the videos of the company; none puts the standard back.</param>
public sealed record SetVideoQuotaCommand(Guid CompanyId, int? Gigabytes);
