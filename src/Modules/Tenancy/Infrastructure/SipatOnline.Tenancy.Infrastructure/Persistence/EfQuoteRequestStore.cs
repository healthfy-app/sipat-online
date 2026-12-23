using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Tenancy;
using SipatOnline.Tenancy.Application.Quotes;

namespace SipatOnline.Tenancy.Infrastructure.Persistence;

public sealed class EfQuoteRequestStore(PlatformDbContext db) : IQuoteRequestStore
{
    private static readonly Expression<Func<QuoteRequestEntity, QuoteRequest>> ToRequest = item => new QuoteRequest(
        item.Id, item.RequestedAt, item.Name, item.Email, item.Company, item.Cnpj, (CompanyPlan)item.Plan, item.People, item.Value, item.Number,
        item.Delivery, item.Origin);

    public async Task AddAsync(QuoteRequest request, CancellationToken cancellationToken)
    {
        db.QuoteRequests.Add(new QuoteRequestEntity
        {
            Id = request.Id,
            RequestedAt = request.RequestedAt,
            Name = request.Name,
            Email = request.Email,
            Company = request.Company,
            Cnpj = request.Cnpj,
            Plan = (int)request.Plan,
            People = request.People,
            Value = request.Value,
            Number = request.Number,
            Delivery = request.Delivery,
            Origin = request.Origin,
        });
        await db.SaveChangesAsync(cancellationToken);
    }

    public Task<QuoteRequest?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        db.QuoteRequests.AsNoTracking().Where(item => item.Id == id).Select(ToRequest).SingleOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<QuoteRequest>> LatestAsync(int take, CancellationToken cancellationToken) =>
        await db.QuoteRequests.AsNoTracking().OrderByDescending(item => item.RequestedAt).Take(take).Select(ToRequest).ToListAsync(cancellationToken);
}
