namespace SipatOnline.Tenancy.Application.Partners;

/// <summary>What the site sends when someone asks to be a partner: the reseller's company, its address, and who will manage it.</summary>
public sealed record ApplyAsPartnerCommand(string? Key, string? Name, string? Cnpj, string? ManagerName, string? Email, string? Phone, string? Password);
