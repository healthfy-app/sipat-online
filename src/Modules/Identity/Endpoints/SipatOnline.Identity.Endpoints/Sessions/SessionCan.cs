using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Identity.Endpoints.Sessions;

/// <summary>What whoever signed in may do. The pages ask this, and know nothing of levels.</summary>
/// <param name="Learn">Takes the trainings.</param>
/// <param name="Manage">Administrates the company, or at least one unit of it.</param>
/// <param name="WholeCompany">Administrates the whole of it.</param>
/// <param name="Delegate">Chooses who coordinates each unit.</param>
/// <param name="Operate">Is of SIPAT Online: chooses the administrators of every company.</param>
/// <param name="Resell">Manages a partner: takes care of the partner's companies, from the partner's address.</param>
public sealed record SessionCan(bool Learn, bool Manage, bool WholeCompany, bool Delegate, bool Operate, bool Resell = false)
{
    public static SessionCan Of(CompanyReach reach, bool learns, bool resells = false) =>
        new(learns, reach.Manages, reach.WholeCompany, reach.WholeCompany, reach.Level == CompanyLevel.Operation, resells);
}
