namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>How the registration of the account stands, in general: PENDING, AWAITING_APPROVAL, APPROVED or REJECTED.</summary>
internal sealed record AsaasStatus(string? General);
