using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Contracts;

/// <summary>
/// How many people a company may have with access, as it was sold. One person, one access: everyone active counts, whoever
/// administers it too, and an inactive person gives their place back. A company without a limit has as many as it wants.
/// Lowering the limit under what the company already has takes nobody's access away; it only lets nobody else in.
/// </summary>
public interface ICompanySeats
{
    /// <summary>How many people of the company have access now.</summary>
    Task<int> TakenAsync(Guid companyId, CancellationToken cancellationToken);

    /// <summary>The places left in the company; null when it has no limit.</summary>
    /// <param name="told">Whether who is adding may know the numbers: they are the company's, not a unit's.</param>
    Task<FreeSeats?> FreeAsync(Guid companyId, bool told, CancellationToken cancellationToken);

    /// <summary>
    /// Why <paramref name="adding"/> more people do not fit, or null when they do. Asked inside the transaction that adds
    /// them, it holds the company's row until it ends, so two people saving at the same time cannot both take the last place.
    /// </summary>
    /// <param name="told">Whether who is adding may know the numbers: they are the company's, not a unit's.</param>
    Task<DomainError?> RefusalAsync(Guid companyId, int adding, bool told, CancellationToken cancellationToken);
}
