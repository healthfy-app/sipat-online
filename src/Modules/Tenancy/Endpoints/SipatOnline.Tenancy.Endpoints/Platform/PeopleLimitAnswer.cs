namespace SipatOnline.Tenancy.Endpoints.Platform;

/// <summary>How many participants the company may have now; null is no limit.</summary>
internal sealed record PeopleLimitAnswer(int? MaxPeople);
