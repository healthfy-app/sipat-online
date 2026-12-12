namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>Who pays, as Asaas registers it. Its own notices are off: the site and our e-mail say what there is to say.</summary>
internal sealed record AsaasCustomer(string Name, string CpfCnpj, string Email, string MobilePhone, string ExternalReference, bool NotificationDisabled);
