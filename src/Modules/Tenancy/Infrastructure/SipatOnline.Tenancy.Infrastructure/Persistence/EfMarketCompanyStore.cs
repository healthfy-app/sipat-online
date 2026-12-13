using Microsoft.EntityFrameworkCore;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Tenancy;
using SipatOnline.Tenancy.Application.Market;

namespace SipatOnline.Tenancy.Infrastructure.Persistence;

public sealed class EfMarketCompanyStore(PlatformDbContext db) : IMarketCompanyStore
{
    public async Task AddAsync(MarketCompany company, CancellationToken cancellationToken)
    {
        db.MarketCompanies.Add(new MarketCompanyEntity
        {
            Id = company.Id,
            RegisteredAt = company.RegisteredAt,
            Name = company.Name,
            CityCode = company.CityCode,
            Size = (int)company.Size,
            Contact = company.Contact,
            Source = company.Source,
            SourceUrl = company.SourceUrl,
            Note = company.Note,
        });
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> RemoveAsync(Guid id, CancellationToken cancellationToken) =>
        await db.MarketCompanies.Where(item => item.Id == id).ExecuteDeleteAsync(cancellationToken) > 0;

    public async Task<IReadOnlyList<MarketCompany>> ListAsync(int take, CancellationToken cancellationToken) =>
        await db.MarketCompanies.AsNoTracking().OrderBy(item => item.Name).Take(take)
            .Select(item => new MarketCompany(item.Id, item.RegisteredAt, item.Name, item.CityCode, (MarketCompanySize)item.Size, item.Contact, item.Source,
                item.SourceUrl, item.Note))
            .ToListAsync(cancellationToken);
}
