namespace SipatOnline.Tenancy.Application.Partners;

public sealed record CreatePartnerCommand(string? Key, string? Name, string? Cnpj, string? ManagerLogin, string? ManagerName,
    string? ManagerPassword);
