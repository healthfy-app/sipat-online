using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.People;
using SipatOnline.Identity.Application.Signup.Desk;

namespace SipatOnline.Identity.Application.Signup.Roster;

/// <summary>Empties the list. Who already got in by it stays.</summary>
public sealed class ClearSignupRoster(CompanyPeopleAccess people, IApplicationUnitOfWork unitOfWork, ISignupRosterStore store, SignupDeskHistory history)
    : IUseCase<ClearSignupRosterCommand, int>
{
    public async Task<Result<int>> HandleAsync(ClearSignupRosterCommand command, CancellationToken cancellationToken)
    {
        var administrator = await people.AdministratorAsync(cancellationToken);
        if (!administrator.IsSuccess) return Result<int>.Failure(administrator.Error);
        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        var removed = await store.ClearAsync(administrator.Value.Tenant.Value, cancellationToken);
        await history.RosterAsync("signup.roster.cleared", $"removed={removed}", cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result<int>.Success(removed);
    }
}
