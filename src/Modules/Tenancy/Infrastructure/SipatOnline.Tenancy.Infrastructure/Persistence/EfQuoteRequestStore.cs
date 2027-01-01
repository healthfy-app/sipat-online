using System.Linq.Expressions;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Tenancy;
using SipatOnline.Tenancy.Application.Mail;
using SipatOnline.Tenancy.Application.Quotes;
using SipatOnline.Tenancy.Domain.Quotes;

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

    public async Task<Page<QuoteRequest>> PageAsync(
        string? search, DateTimeOffset? since, PageRequest page, ColumnOrder<QuoteColumn> order, CancellationToken cancellationToken)
    {
        var found = Found(search);
        if (since is { } start) found = found.Where(item => item.RequestedAt >= start);
        var total = await found.CountAsync(cancellationToken);
        var down = order.Descending;
        // the newest first inside a draw of any column
        var requests = await (order.Column switch
        {
            QuoteColumn.Name => down ? found.OrderByDescending(item => item.Name) : found.OrderBy(item => item.Name),
            QuoteColumn.Company => down ? found.OrderByDescending(item => item.Company) : found.OrderBy(item => item.Company),
            QuoteColumn.Plan => down ? found.OrderByDescending(item => item.Plan).ThenByDescending(item => item.People) : found.OrderBy(item => item.Plan).ThenBy(item => item.People),
            QuoteColumn.Value => down ? found.OrderByDescending(item => item.Value) : found.OrderBy(item => item.Value),
            QuoteColumn.Delivery => down ? found.OrderByDescending(item => item.Delivery) : found.OrderBy(item => item.Delivery),
            _ => down ? found.OrderByDescending(item => item.RequestedAt) : found.OrderBy(item => item.RequestedAt),
        })
            .ThenByDescending(item => item.RequestedAt).ThenByDescending(item => item.Id)
            .Skip(page.Offset).Take(page.Limit).Select(ToRequest).ToListAsync(cancellationToken);
        var given = await GivenUpAsync([.. requests.Where(item => item.Delivery == QuoteRequestRules.EmailDelivery).Select(item => item.Id)], cancellationToken);
        return page.Of([.. requests.Select(item => given.Contains(item.Id) ? item with { Delivery = QuoteRequestRules.HeldDelivery } : item)], total);
    }

    /// <summary>The ones whose e-mail the mail server refused to the last try: nothing else tells the operation to call them.</summary>
    private async Task<IReadOnlySet<Guid>> GivenUpAsync(Guid[] asked, CancellationToken cancellationToken) =>
        asked.Length == 0 ? new HashSet<Guid>() : await db.SiteMails.AsNoTracking()
            .Where(mail => mail.Kind == (int)SiteMailKind.QuoteSent && asked.Contains(mail.Reference) && mail.SentAt == null && mail.DueAt == null)
            .Select(mail => mail.Reference).ToHashSetAsync(cancellationToken);

    public async Task<QuoteTotals> TotalsAsync(string? search, DateTimeOffset since, CancellationToken cancellationToken) =>
        await Found(search).GroupBy(_ => 1)
            .Select(all => new QuoteTotals(all.Count(), all.Count(item => item.RequestedAt >= since), all.Sum(item => (long)item.People)))
            .SingleOrDefaultAsync(cancellationToken) ?? new QuoteTotals(0, 0, 0);

    /// <summary>The CNPJ of a quote is kept as it was typed on the site, with its dots or without them.</summary>
    private IQueryable<QuoteRequestEntity> Found(string? typed)
    {
        var requests = db.QuoteRequests.AsNoTracking();
        if (TypedSearch.Of(typed) is not { } search) return requests;
        var (words, digits) = (search.Words, search.Digits);
        return requests.Where(item =>
            Regex.IsMatch(item.Name, words, RegexOptions.IgnoreCase) || Regex.IsMatch(item.Email, words, RegexOptions.IgnoreCase) ||
            Regex.IsMatch(item.Number, words, RegexOptions.IgnoreCase) || (item.Company != null && Regex.IsMatch(item.Company, words, RegexOptions.IgnoreCase)) ||
            (digits != null && item.Cnpj != null && item.Cnpj.Replace(".", "").Replace("/", "").Replace("-", "").Contains(digits)));
    }
}
