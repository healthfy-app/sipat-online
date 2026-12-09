using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Infrastructure.Signup;

/// <summary>The requests of who said they are of the units of a scope.</summary>
public static class SignupRequestScope
{
    public static IQueryable<SignupRequestEntity> Within(IQueryable<SignupRequestEntity> requests, PeopleScope scope)
    {
        if (scope.OnlyUnplaced) return requests.Where(item => item.UnitId == null);
        if (scope.Units is null) return requests;
        var units = scope.Units.ToArray();
        return requests.Where(item => item.UnitId != null && units.Contains(item.UnitId.Value));
    }
}
