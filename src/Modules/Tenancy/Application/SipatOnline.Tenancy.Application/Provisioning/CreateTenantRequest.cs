namespace SipatOnline.Tenancy.Application.Provisioning;

public sealed record CreateTenantRequest(
    string? Key,
    string? Name,
    string? AdminLoginIdentifier,
    string? AdminDisplayName,
    string? AdminPassword,
    string? Plan = null,
    int? MaxPeople = null,
    // the last day the company is open; null is no term
    DateOnly? AccessUntil = null);
