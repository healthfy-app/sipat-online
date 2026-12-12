namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>What Asaas answers of a customer or a charge, in the fields the site reads.</summary>
internal sealed record AsaasPayment(string? Id, string? Status, string? BillingType, decimal Value, string? InvoiceUrl, string? BankSlipUrl, string? ExternalReference);
