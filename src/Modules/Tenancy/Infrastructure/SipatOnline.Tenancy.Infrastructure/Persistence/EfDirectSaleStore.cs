using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Tenancy;
using SipatOnline.Tenancy.Application.Finance;

namespace SipatOnline.Tenancy.Infrastructure.Persistence;

public sealed class EfDirectSaleStore(PlatformDbContext db) : IDirectSaleStore
{
    private static readonly Expression<Func<DirectSaleEntity, DirectSale>> ToSale = item => new DirectSale(
        item.Id, item.CompanyId, item.Company, item.Value, item.People, item.Day, item.Received, item.Note, item.CreatedAt);

    public async Task<IReadOnlyList<DirectSale>> AllAsync(CancellationToken cancellationToken) =>
        await db.DirectSales.AsNoTracking().OrderBy(item => item.Day).ThenBy(item => item.CreatedAt).Select(ToSale).ToListAsync(cancellationToken);

    public Task<DirectSale?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        db.DirectSales.AsNoTracking().Where(item => item.Id == id).Select(ToSale).SingleOrDefaultAsync(cancellationToken);

    public async Task AddAsync(DirectSale sale, CancellationToken cancellationToken)
    {
        db.DirectSales.Add(new DirectSaleEntity
        {
            Id = sale.Id,
            CompanyId = sale.CompanyId,
            Company = sale.Company,
            Value = sale.Value,
            People = sale.People,
            Day = sale.Day,
            Received = sale.Received,
            Note = sale.Note,
            CreatedAt = sale.CreatedAt,
        });
        // one save for the sale and the audit written before it
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task SaveAsync(DirectSale sale, CancellationToken cancellationToken)
    {
        var row = await db.DirectSales.SingleAsync(item => item.Id == sale.Id, cancellationToken);
        row.Value = sale.Value;
        row.People = sale.People;
        row.Day = sale.Day;
        row.Received = sale.Received;
        row.Note = sale.Note;
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task RemoveAsync(Guid id, CancellationToken cancellationToken)
    {
        // read and removed through the context, not deleted in place, so the audit written before goes in the same save
        db.DirectSales.Remove(await db.DirectSales.SingleAsync(item => item.Id == id, cancellationToken));
        await db.SaveChangesAsync(cancellationToken);
    }
}
