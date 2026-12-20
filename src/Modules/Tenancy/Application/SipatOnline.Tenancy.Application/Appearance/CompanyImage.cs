using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Appearance;

/// <summary>A picture of an active company: its logo or its entry banner.</summary>
public sealed record CompanyImage(Guid CompanyId, Guid? PartnerId, byte[] Data, string ContentType)
{
    /// <summary>Anyone sees it away from the companies' addresses; on a company's address, only that company's own;
    /// on a partner's, its own and those of the companies it takes care of.</summary>
    public bool IsSeenFrom(TenantId? currentCompany) => currentCompany is not { } current || current.Value == CompanyId || current.Value == PartnerId;
}
