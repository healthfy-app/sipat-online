namespace SipatOnline.Tenancy.Application.Finance;

/// <summary>What the operation writes about a sale, and may write again: the value, the people, the day, whether it came in, a note.</summary>
public sealed record DirectSaleTerms(decimal Value, int People, DateOnly Day, bool Received, string? Note);
