using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.People;

namespace SipatOnline.Identity.Application.Signup.Desk;

/// <summary>How many signups wait to be let in, and when the last one came. The open screens ask it over and over, and read everything again when it changes.</summary>
public sealed class GetSignupPulse(CompanyPeopleAccess people, ISignupQueueQueries queue) : IUseCase<GetSignupPulseQuery, SignupPulse>
{
    public async Task<Result<SignupPulse>> HandleAsync(GetSignupPulseQuery query, CancellationToken cancellationToken)
    {
        var manager = await people.ManagerAsync(cancellationToken);
        return manager.IsSuccess
            ? Result<SignupPulse>.Success(await queue.PulseAsync(manager.Value.Tenant, manager.Value.Reach.Narrow(PeopleScope.Everyone), cancellationToken))
            : Result<SignupPulse>.Failure(manager.Error);
    }
}
