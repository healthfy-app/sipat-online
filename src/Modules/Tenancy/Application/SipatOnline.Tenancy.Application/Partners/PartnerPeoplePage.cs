namespace SipatOnline.Tenancy.Application.Partners;

/// <summary>A page of the people of a partner's companies, with how many there are in all.</summary>
public sealed record PartnerPeoplePage(int Total, int Page, int PageSize, IReadOnlyList<PartnerPerson> Items);
