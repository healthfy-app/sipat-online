using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Users;

/// <summary>
/// The people of the company that whoever asks takes care of: the whole of it, or the units they coordinate, whatever
/// was asked. Each comes with what whoever asked may do about them, so the page shows no button that would be refused.
/// </summary>
public sealed class ListParticipants(UserAccess access, IUserAccountStore store) : IUseCase<ListParticipantsRequest, Page<Participant>>
{
    /// <summary>
    /// More than the other lists give at once: the overview and the collaborators page read everyone, and with 100 a page
    /// 5000 people were 50 calls in a row.
    /// </summary>
    public const int MaximumLimit = 1000;

    public async Task<Result<Page<Participant>>> HandleAsync(ListParticipantsRequest request, CancellationToken cancellationToken)
    {
        if (request.Offset < 0 || request.Limit is < 1 or > MaximumLimit) return IdentityErrors.InvalidParticipantPage;
        var reach = await access.ReachAsync(cancellationToken);
        if (!reach.Manages) return IdentityErrors.CannotListParticipants;
        var company = access.Company();
        if (!company.IsSuccess) return company.Error;

        var asked = new PageRequest(request.Offset, request.Limit);
        var page = await store.ListParticipantsAsync(
            company.Value, asked, reach.Narrow(PeopleScope.Asked(request.UnitId, request.Unplaced)), cancellationToken);
        var me = access.Me;
        return Result<Page<Participant>>.Success(asked.Of<Participant>(
            page.Items.Select(person => new Participant(
                person.User,
                person.Standing.Level,
                reach.Over(person.Standing.Level, person.Standing.UnitId, person.User.Id.Value == me))).ToArray(),
            page.TotalCount));
    }
}
