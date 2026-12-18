namespace SipatOnline.Tenancy.Application.Partners;

/// <summary>Which people: of one company or of all of them, whose name or login has these words, which page and how many in it (up to 100).</summary>
public sealed record PartnerPeopleQuery(Guid? CompanyId, string? Search, int Page, int PageSize)
{
    public const int MaximumPageSize = 100;
}
