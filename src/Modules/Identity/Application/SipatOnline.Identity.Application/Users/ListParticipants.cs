using FluentValidation;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Users;

/// <summary>
/// The people of the company that whoever asks takes care of: the whole of it, or the units they coordinate, whatever
/// was asked. Each comes with what whoever asked may do about them, so the page shows no button that would be refused.
/// </summary>
public sealed class ListParticipants(UserAccess access, IValidator<ListParticipantsRequest> validator, IUserAccountStore store)
    : IUseCase<ListParticipantsRequest, ParticipantPage>
{
    public async Task<Result<ParticipantPage>> HandleAsync(ListParticipantsRequest request, CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid) return Result<ParticipantPage>.Failure(IdentityErrors.Invalid(validation));
        var reach = await access.ReachAsync(cancellationToken);
        if (!reach.Manages) return Result<ParticipantPage>.Failure(IdentityErrors.CannotListParticipants);
        var company = access.Company();
        if (!company.IsSuccess) return Result<ParticipantPage>.Failure(company.Error);

        var page = await store.ListParticipantsAsync(
            company.Value,
            request.Offset,
            request.Limit,
            reach.Narrow(PeopleScope.Asked(request.UnitId, request.Unplaced)),
            cancellationToken);
        var me = access.Me;
        return Result<ParticipantPage>.Success(new ParticipantPage(
            page.Offset,
            page.Limit,
            page.TotalCount,
            page.Items.Select(user =>
            {
                var standing = page.Standings?.GetValueOrDefault(user.Id.Value);
                return new Participant(
                    user,
                    standing?.Level,
                    standing is null ? null : reach.Over(standing.Level, standing.UnitId, user.Id.Value == me));
            }).ToArray()));
    }
}
