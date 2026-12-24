using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Signup.Desk;

/// <summary>What is decided about who waits, in the transaction of the decision. Each step is saved at once.</summary>
public interface ISignupDecisionStore
{
    /// <summary>
    /// The ones of these requests that still wait and are of the scope, in the order they came, held until the transaction
    /// ends: two people deciding about the same one at the same moment, the second waits and finds it decided.
    /// </summary>
    Task<IReadOnlyList<SignupDeskRequest>> HoldAsync(TenantId tenant, PeopleScope scope, IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken);

    /// <summary>
    /// Makes the participants, with the pictures that go with them, and decides their requests; the line of the HR list of
    /// each is used. False when someone saved one of the logins at the same moment.
    /// </summary>
    Task<bool> AdmitAsync(TenantId tenant, IReadOnlyList<SignupAdmission> admitted, Guid? decidedBy, DateTimeOffset now, CancellationToken cancellationToken);

    /// <summary>Refuses these requests: what identifies the person is taken out of them.</summary>
    Task RefuseAsync(TenantId tenant, IReadOnlyCollection<Guid> requestIds, Guid? decidedBy, DateTimeOffset now, CancellationToken cancellationToken);

    /// <summary>Gives a link back the places of who was refused.</summary>
    Task ReturnPlacesAsync(Guid linkId, int count, CancellationToken cancellationToken);

    /// <summary>These requests are of no unit from now on.</summary>
    Task UnplaceAsync(TenantId tenant, IReadOnlyCollection<Guid> requestIds, CancellationToken cancellationToken);
}
