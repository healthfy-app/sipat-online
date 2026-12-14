namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>One reason of a refusal: a code and a sentence in Portuguese, which is for who reads the log and never for the buyer.</summary>
internal sealed record AsaasRefusalReason(string? Code, string? Description);
