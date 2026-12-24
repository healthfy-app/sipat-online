using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Signup.Desk;
using SipatOnline.Identity.Domain.Signup;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Identity.Signup;

namespace SipatOnline.Identity.Infrastructure.Signup;

/// <summary>The requests of who said they are of the units of a scope.</summary>
internal static class SignupRequestScope
{
    /// <summary>Who waits in a company, of the scope.</summary>
    public static IQueryable<SignupRequestEntity> Pending(PlatformDbContext db, TenantId tenant, PeopleScope scope) =>
        Within(db.SignupRequests.OfCompany(tenant.Value).Where(item => item.Status == SignupStatus.Pending), scope);

    /// <summary>The same, only whom the desk is looking for.</summary>
    public static IQueryable<SignupRequestEntity> Matching(PlatformDbContext db, TenantId tenant, SignupSearch search)
    {
        var query = Pending(db, tenant, search.Scope);
        if (search.LinkId is { } link) query = query.Where(item => item.LinkId == link);
        if (search.Term is { } term)
            query = query.Where(item => item.NameKey.Contains(term) || (item.RegistrationNumber != null && item.RegistrationNumber.Contains(term)));
        return query;
    }

    public static IQueryable<SignupRequestEntity> Within(IQueryable<SignupRequestEntity> requests, PeopleScope scope)
    {
        if (scope.OnlyUnplaced) return requests.Where(item => item.UnitId == null);
        if (scope.Units is null) return requests;
        var units = scope.Units.ToArray();
        return requests.Where(item => item.UnitId != null && units.Contains(item.UnitId.Value));
    }
}
