using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Signup.Links;
using SipatOnline.Identity.Domain.Signup;
using SipatOnline.Identity.Domain.Signup.Links;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Identity;
using SipatOnline.Infrastructure.Persistence.Identity.Signup;

namespace SipatOnline.Identity.Infrastructure.Persistence;

public sealed class EfSignupLinkPeople(PlatformDbContext db) : ISignupLinkPeople
{
    public async Task<Page<SignupLinkPerson>> OfLinkAsync(TenantId tenant, Guid linkId, ListAsked list, CancellationToken cancellationToken)
    {
        // who waits is only on the request; once in, the name is the account's and the request keeps nothing of them
        var rows = db.SignupRequests.AsNoTracking().OfCompany(tenant.Value).Where(request => request.LinkId == linkId && request.Status != SignupStatus.Refused)
            .WithPeople(db, request => request.UserId ?? Guid.Empty)
            .Select(row => new OfPerson<SignupRequestEntity>
            {
                Fact = row.Fact,
                Name = row.Fact.Status == SignupStatus.Pending ? row.Fact.Name : row.Name,
                Login = row.Fact.Status == SignupStatus.Pending ? row.Fact.Login : row.Login,
            })
            .Named(list.Words);
        var (column, down) = list.OrderOr(SignupLinkPerson.Latest);
        var ordered = column switch
        {
            SignupLinkPersonColumn.Name => rows.ByOptional(row => row.Name, down),
            SignupLinkPersonColumn.Waiting => rows.By(row => row.Fact.Status == SignupStatus.Pending, down),
            _ => rows.By(row => row.Fact.CreatedAt, down),
        };
        return await ordered.ThenByDescending(row => row.Fact.CreatedAt).ThenBy(row => row.Fact.Id)
            .PageAsync(list.Page, row => new SignupLinkPerson(row.Fact.Id, row.Fact.UserId, row.Name, row.Login, row.Fact.Status == SignupStatus.Pending, row.Fact.CreatedAt), cancellationToken);
    }
}
