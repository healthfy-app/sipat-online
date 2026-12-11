using Microsoft.EntityFrameworkCore;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Tenancy;
using SipatOnline.Tenancy.Application.Quotes;

namespace SipatOnline.Tenancy.Infrastructure.Persistence;

public sealed class EfQuoteRequestStore(PlatformDbContext db) : IQuoteRequestStore
{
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

    public async Task<IReadOnlyList<QuoteRequest>> LatestAsync(int take, CancellationToken cancellationToken) =>
        await db.QuoteRequests.AsNoTracking()
            .OrderByDescending(item => item.RequestedAt)
            .Take(take)
            .Select(item => new QuoteRequest(item.Id, item.RequestedAt, item.Name, item.Email, item.Company, item.Cnpj, (CompanyPlan)item.Plan,
                item.People, item.Value, item.Number, item.Delivery, item.Origin))
            .ToListAsync(cancellationToken);
}
