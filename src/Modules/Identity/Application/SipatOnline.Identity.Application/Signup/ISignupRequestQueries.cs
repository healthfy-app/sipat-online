using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Signup;

/// <summary>A request as the device that sent it asks for it, by its receipt.</summary>
public interface ISignupRequestQueries
{
    Task<SignupRequestFacts?> RequestAsync(TenantId tenant, string receiptHash, CancellationToken cancellationToken);

    /// <summary>The account, while it is active.</summary>
    Task<SignupAccountFacts?> ActiveAccountAsync(Guid? userId, CancellationToken cancellationToken);

    /// <summary>The names of a unit and a sector; none for what is not given.</summary>
    Task<(string? Unit, string? Sector)> PlaceNamesAsync(Guid? unitId, Guid? sectorId, CancellationToken cancellationToken);
}
