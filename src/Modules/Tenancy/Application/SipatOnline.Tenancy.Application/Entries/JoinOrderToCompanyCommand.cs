namespace SipatOnline.Tenancy.Application.Entries;

/// <summary>The operation joins an order of a customer, bought through the common checkout, to the company the customer has.</summary>
public sealed record JoinOrderToCompanyCommand(Guid OrderId, Guid CompanyId);
