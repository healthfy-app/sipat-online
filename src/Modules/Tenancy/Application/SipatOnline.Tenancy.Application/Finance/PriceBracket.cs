namespace SipatOnline.Tenancy.Application.Finance;

/// <summary>A bracket of the site's table: up to <see cref="Top"/> people, and what each plan asks for it.</summary>
public sealed record PriceBracket(int Top, IReadOnlyDictionary<CompanyPlan, decimal> Values);
