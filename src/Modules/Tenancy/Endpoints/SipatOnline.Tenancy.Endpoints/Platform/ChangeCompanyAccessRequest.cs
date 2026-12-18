namespace SipatOnline.Tenancy.Endpoints.Platform;

public sealed record ChangeCompanyAccessRequest(DateOnly? AccessUntil, string? Reason);
