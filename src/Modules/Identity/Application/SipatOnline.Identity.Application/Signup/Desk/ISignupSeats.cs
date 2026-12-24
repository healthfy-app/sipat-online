using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Signup.Desk;

/// <summary>Whether the people bought have room for more, holding the company until the transaction ends.</summary>
public interface ISignupSeats
{
    /// <param name="told">Whether who lets them in may know the numbers: they are the company's, not a unit's.</param>
    Task<DomainError?> RefusalAsync(TenantId tenant, int adding, bool told, CancellationToken cancellationToken);
}
