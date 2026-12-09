using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Identity.Application.Signup;

namespace SipatOnline.Infrastructure.Signup;

/// <summary>The requests of who said they are of the units of a scope.</summary>
public static class SignupRequestScope
{
    /// <summary>Who waits in a company, of the scope.</summary>
    public static IQueryable<SignupRequestEntity> Pending(PlatformDbContext db, Guid tenant, PeopleScope scope) =>
        Within(db.SignupRequests.Where(item => item.TenantId == tenant && item.Status == SignupStatus.Pending), scope);

    public static IQueryable<SignupRequestEntity> Within(IQueryable<SignupRequestEntity> requests, PeopleScope scope)
    {
        if (scope.OnlyUnplaced) return requests.Where(item => item.UnitId == null);
        if (scope.Units is null) return requests;
        var units = scope.Units.ToArray();
        return requests.Where(item => item.UnitId != null && units.Contains(item.UnitId.Value));
    }
}
