namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>
/// A charge as Asaas takes it. The external reference is the order, and comes back in every answer about it; the days after the
/// due one, for a boleto alone, are how long the banks still take it.
/// </summary>
internal sealed record AsaasCharge(string Customer, string BillingType, decimal Value, DateOnly DueDate, string Description, string ExternalReference,
    int? DaysAfterDueDateToRegistrationCancellation);
