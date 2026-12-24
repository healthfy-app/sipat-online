namespace SipatOnline.Tenancy.Application.Partners;

/// <summary>A partner that asked on the site, answered already or not, and who asked: the manager that signs in with that e-mail.</summary>
public sealed record PartnerApplicant(
    string Key,
    string Name,
    string? Cnpj,
    string? Contact,
    bool IsActive,
    bool AwaitingApproval,
    string ManagerName,
    string ManagerEmail);
