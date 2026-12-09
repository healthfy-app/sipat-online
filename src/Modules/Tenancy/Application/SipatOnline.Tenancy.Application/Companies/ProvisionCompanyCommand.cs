namespace SipatOnline.Tenancy.Application.Companies;

/// <summary>A new company and its first administrator; the plan and the limit it was sold with come after, in <see cref="CreateCompany"/>.</summary>
public sealed record ProvisionCompanyCommand(
    string? Key,
    string? Name,
    string? AdminLoginIdentifier,
    string? AdminDisplayName,
    string? AdminPassword);
