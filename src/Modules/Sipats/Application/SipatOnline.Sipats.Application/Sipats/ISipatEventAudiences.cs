using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Sipats.Application.Sipats;

/// <summary>
/// The groups of the company a training can be for, as they are saved. It only reads and checks against the company's
/// lists; which audience a new training gets, and who may give it, is decided by <see cref="SipatEventCreation"/>.
/// </summary>
public interface ISipatEventAudiences
{
    /// <summary>
    /// The groups without repeats, without the ones that name nothing, and without a sector of a unit when the whole
    /// unit is already there.
    /// </summary>
    IReadOnlyList<SipatEventTarget> Tidy(IReadOnlyList<SipatEventTarget> targets);

    /// <summary>Why these groups cannot be a new training's, or null: too many, or a unit or sector not active in the company.</summary>
    Task<DomainError?> RefuseAsync(TenantId company, IReadOnlyList<SipatEventTarget> targets, CancellationToken cancellationToken);

    /// <summary>The groups of another training of the company, as they are; refused when whoever asks does not see it.</summary>
    Task<Result<IReadOnlyList<SipatEventTarget>>> OfTrainingAsync(TenantId company, Guid trainingId, CancellationToken cancellationToken);

    /// <summary>Whether the company of the request has any active unit.</summary>
    Task<bool> CompanyHasUnitsAsync(CancellationToken cancellationToken);
}
