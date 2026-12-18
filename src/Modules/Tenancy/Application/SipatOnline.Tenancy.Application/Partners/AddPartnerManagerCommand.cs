namespace SipatOnline.Tenancy.Application.Partners;

public sealed record AddPartnerManagerCommand(Guid PartnerId, string? Login, string? Name, string? Password);
