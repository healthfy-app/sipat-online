using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Platform;

/// <summary>The accounts of the operation itself, which are of no company.</summary>
public interface IPlatformOperatorStore
{
    /// <summary>Every operator, by name.</summary>
    Task<IReadOnlyList<PlatformOperator>> ListAsync(CancellationToken cancellationToken);

    /// <summary>Creates the account with the operator's role. It fails when the login is taken or the password is refused.</summary>
    Task<Result<PlatformOperator>> AddAsync(PlatformOperator account, string initialPassword, CancellationToken cancellationToken);
}
