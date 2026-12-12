namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>A charge as Asaas takes it; the external reference is the order, and comes back in every answer about it.</summary>
internal sealed record AsaasCharge(string Customer, string BillingType, decimal Value, string DueDate, string Description, string ExternalReference);
