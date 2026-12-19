namespace SipatOnline.Tenancy.Application.Partners;

/// <summary>A partner on the operation's list: its companies and the people of them.</summary>
public sealed record PartnerOverview(
    Guid Id,
    string Key,
    string Name,
    string? Cnpj,
    string? LogoReference,
    bool IsActive,
    int Companies,
    int People,
    int Managers,
    DateTimeOffset CreatedAt,
    bool AwaitingApproval = false,
    string? Contact = null,
    string? ManagerName = null,
    string? ManagerLogin = null);
