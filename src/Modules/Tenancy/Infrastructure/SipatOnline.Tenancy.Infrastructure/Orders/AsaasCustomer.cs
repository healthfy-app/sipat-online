namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>
/// Who pays, as Asaas registers it. Its own notices are off: the site and our e-mail say what there is to say. That is why the
/// phone stays here, besides being a landline in many a company, which Asaas asks for apart from a mobile.
/// </summary>
internal sealed record AsaasCustomer(string Name, string CpfCnpj, string Email, string ExternalReference, bool NotificationDisabled);
