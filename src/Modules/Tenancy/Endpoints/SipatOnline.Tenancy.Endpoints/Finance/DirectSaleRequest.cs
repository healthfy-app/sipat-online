namespace SipatOnline.Tenancy.Endpoints.Finance;

/// <summary>What the finance screen sends about a sale. The company counts only for a new one: a change keeps the sale's own.</summary>
public sealed record DirectSaleRequest(Guid CompanyId, decimal Value, int People, DateOnly Day, bool Received, string? Note);
