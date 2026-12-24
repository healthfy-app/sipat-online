namespace SipatOnline.Tenancy.Endpoints.Platform;

/// <summary>The last day the company is open; null is no term.</summary>
internal sealed record CompanyAccessAnswer(DateOnly? AccessUntil);
