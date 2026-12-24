using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Engagement.Application.Help;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Engagement.Help;
using SipatOnline.Infrastructure.Persistence.Identity;

namespace SipatOnline.Engagement.Infrastructure.Help;

/// <summary>
/// The requests of a scope, as a query. The company is the one of the address: the global filter keeps the others out.
/// The people are not under it, so who a coordinator answers is looked up in the company by hand.
/// </summary>
public sealed class HelpReach(PlatformDbContext db)
{
    public IQueryable<HelpRequestEntity> Of(HelpScope scope) => Of(scope, db.HelpRequests);

    /// <summary>The ones of these that are of the scope.</summary>
    public IQueryable<HelpRequestEntity> Of(HelpScope scope, IQueryable<HelpRequestEntity> requests) => scope.Kind switch
    {
        HelpScopeKind.Mine => requests.Where(item => item.RequesterId == scope.User && !item.ToOperation),
        HelpScopeKind.ToAnswer => ToAnswer(scope, requests),
        HelpScopeKind.Support => requests.Where(item => item.ToOperation),
        _ => requests
    };

    /// <summary>
    /// All of it for the administration; for a coordinator, what the collaborators of their units asked. What a
    /// coordinator (or an administrator) asks only the administration sees.
    /// </summary>
    private IQueryable<HelpRequestEntity> ToAnswer(HelpScope scope, IQueryable<HelpRequestEntity> requests)
    {
        var asked = requests.Where(item => !item.ToOperation);
        if (scope.Reach.WholeCompany) return asked;
        var people = db.People(scope.Tenant).Within(scope.Reach.Narrow(PeopleScope.Everyone));
        var above = people.OnlyAdministrators(db).Select(user => user.Id);
        return asked.Where(item => people.Any(user => user.Id == item.RequesterId) && !above.Contains(item.RequesterId) &&
            !db.UnitCoordinators.Any(row => row.UserId == item.RequesterId));
    }
}
