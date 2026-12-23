namespace SipatOnline.Learning.Endpoints.CompanyVideos;

/// <param name="Gigabytes">The room of the company; none puts the standard back.</param>
public sealed record SetVideoQuotaRequest(int? Gigabytes);
