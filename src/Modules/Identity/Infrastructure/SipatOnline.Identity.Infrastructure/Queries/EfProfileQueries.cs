using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Identity.Application.Profile;
using SipatOnline.Identity.Domain.Profile;
using SipatOnline.Infrastructure.Persistence;

namespace SipatOnline.Identity.Infrastructure.Queries;

/// <summary>One's own profile, and the pictures of the people, as the pages read them.</summary>
public sealed class EfProfileQueries(PlatformDbContext db) : IProfileQueries
{
    public async Task<MyProfile?> MineAsync(Guid userId, CancellationToken cancellationToken)
    {
        var found = await (from user in db.Users.AsNoTracking()
                           join tenant in db.Tenants.AsNoTracking() on user.TenantId equals (Guid?)tenant.Id into companies
                           from company in companies.DefaultIfEmpty()
                           where user.Id == userId && user.IsActive
                           select new
                           {
                               user.DisplayName,
                               user.EmployeeIdentifier,
                               user.RegistrationNumber,
                               user.Email,
                               user.Phone,
                               Unit = db.CompanyUnits.Where(unit => unit.Id == user.UnitId).Select(unit => unit.Name).FirstOrDefault(),
                               Sector = db.CompanySectors.Where(sector => sector.Id == user.SectorId).Select(sector => sector.Name).FirstOrDefault(),
                               Company = company == null ? null : company.Name,
                               Picture = db.UserPictures.Where(picture => picture.UserId == user.Id).Select(picture => picture.Version).FirstOrDefault(),
                               Avatar = db.UserAvatars.Where(avatar => avatar.UserId == user.Id).Select(avatar => avatar.Look).FirstOrDefault(),
                               Coordinates = db.UnitCoordinators.Where(item => item.UserId == user.Id)
                                   .Join(db.CompanyUnits, item => item.UnitId, unit => unit.Id, (_, unit) => unit.Name).OrderBy(name => name).ToList()
                           }).SingleOrDefaultAsync(cancellationToken);
        return found is null ? null : new MyProfile(found.DisplayName, found.EmployeeIdentifier, found.RegistrationNumber, found.Email,
            found.Phone, found.Unit, found.Sector, found.Company, found.Picture is null ? null : PictureAddress.Of(userId, found.Picture),
            found.Coordinates, found.Avatar);
    }

    public Task<byte[]?> PictureAsync(Guid userId, Guid? companyId, CancellationToken cancellationToken) =>
        db.UserPictures.AsNoTracking().InScope(CompanyScope.Every.Narrow(companyId)).Where(item => item.UserId == userId)
            .Select(item => item.Data).SingleOrDefaultAsync(cancellationToken);
}
