namespace SipatOnline.BuildingBlocks.Application;

/// <summary>
/// Which companies a page of many companies is about: every one (the operation) or a closed set (a partner's companies,
/// or the one company asked for). A company out of the set is never read, even when it is asked for.
/// </summary>
public sealed class CompanyScope
{
    private CompanyScope(IReadOnlyList<Guid>? companies) => Companies = companies;

    /// <summary>Every company of the platform.</summary>
    public static CompanyScope Every { get; } = new(null);

    /// <summary>These companies only (none, when the list is empty).</summary>
    public static CompanyScope Of(IEnumerable<Guid> companies) => new(companies.Distinct().Order().ToArray());

    public static CompanyScope Of(Guid company) => new([company]);

    /// <summary>The companies that are in; null when every company is.</summary>
    public IReadOnlyList<Guid>? Companies { get; }

    public bool Includes(Guid company) => Companies is null || Companies.Contains(company);

    /// <summary>Only the company asked for, when one is: a company out of this scope leaves nothing to read.</summary>
    public CompanyScope Narrow(Guid? company) => company is { } one ? Includes(one) ? Of(one) : Of([]) : this;

    /// <summary>Tells one scope from another, to keep what was computed for each apart.</summary>
    public string Key => Companies is null ? "every" : string.Join('-', Companies.Select(company => company.ToString("N")));
}
