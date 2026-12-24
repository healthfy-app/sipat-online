namespace SipatOnline.Tenancy.Endpoints.Orders;

/// <summary>What the checkout of a partner's new company shows: whose purchase it is, and the partner's prices.</summary>
internal sealed record PartnerCheckoutAnswer(string Partner, IReadOnlyDictionary<string, IReadOnlyDictionary<int, decimal>> Prices);
