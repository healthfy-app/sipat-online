using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Draws;

/// <summary>Who runs a draw: the company of the address and how far they reach in it.</summary>
public sealed record DrawManager(TenantId Company, CompanyReach Reach)
{
    /// <summary>A draw of these units is theirs: the whole company's only for who reaches it all.</summary>
    public bool Owns(IReadOnlyCollection<Guid> unitIds) =>
        unitIds.Count == 0 ? Reach.WholeCompany : unitIds.All(unit => Reach.Covers(unit));
}
