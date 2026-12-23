using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Signup;

namespace SipatOnline.Identity.Application.Signup.Desk;

/// <summary>The requests decided about, inside the transaction of the decision. Nothing is saved before <see cref="SaveAsync"/>.</summary>
public interface ISignupDecisionStore
{
    /// <summary>Holds these requests until the transaction ends: two people deciding about the same one at the same moment, the second waits and finds it decided.</summary>
    Task LockAsync(TenantId tenant, IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken);

    /// <summary>The ones of these requests that still wait and are of the scope, in the order they came.</summary>
    Task<IReadOnlyList<SignupDeskRequest>> PendingAsync(TenantId tenant, PeopleScope scope, IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken);

    Task<SignupTaken> TakenAsync(TenantId tenant, IReadOnlyCollection<string> logins, IReadOnlyCollection<string> registrations, CancellationToken cancellationToken);

    /// <summary>The participant's account, with the picture when one goes; its line of the HR list is marked used.</summary>
    Task AdmitAsync(NewSignupAccount account, CancellationToken cancellationToken);

    /// <summary>Decides a request found: what identifies the person is taken out of it.</summary>
    void Decide(Guid requestId, SignupStatus status, Guid? userId, Guid? decidedBy, DateTimeOffset now);

    /// <summary>A request found is of no unit from now on.</summary>
    void Unplace(Guid requestId);

    /// <summary>Gives a link back the places of who was refused.</summary>
    Task ReturnPlacesAsync(Guid linkId, int count, CancellationToken cancellationToken);

    /// <summary>False when someone saved the same login at the same moment; then nothing stays.</summary>
    Task<bool> SaveAsync(CancellationToken cancellationToken);
}
