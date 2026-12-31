using Microsoft.EntityFrameworkCore;
using SipatOnline.Engagement.Application.Help;
using SipatOnline.Engagement.Application.Help.Counters;
using SipatOnline.Engagement.Application.Help.Lists;
using SipatOnline.Engagement.Application.Help.Requests;
using SipatOnline.Engagement.Domain.Help;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Engagement.Help;
using SipatOnline.Infrastructure.Persistence.Tenancy;

namespace SipatOnline.Engagement.Infrastructure.Help;

/// <summary>How the help is read from the database.</summary>
public sealed class EfHelpQueries(PlatformDbContext db, HelpReach reach, HelpReading reading, HelpNewsReading news) : IHelpQueries
{
    public Task<HelpThread> ThreadAsync(HelpRequest request, HelpReader reader, CancellationToken cancellationToken) =>
        reading.ThreadAsync(request, reader, cancellationToken);

    public Task<HelpRows> RowsAsync(HelpList list, int offset, CancellationToken cancellationToken)
    {
        var listed = Reached(list.Scope, list.Company);
        if (list.ToOperation is { } toOperation) listed = listed.Where(item => item.ToOperation == toOperation);
        if (list.Statuses is { } statuses) listed = listed.Where(item => statuses.Contains(item.Status));
        if (list.Since is { } since) listed = listed.Where(item => item.OpenedAt >= since);
        return reading.RowsAsync(Ordered(Matching(listed, list.Subject, list.Search), list.OrderedFor), offset, list.Companies, cancellationToken);
    }

    public async Task<IReadOnlyList<HelpTally>> TallyAsync(HelpScope scope, Guid? company, CancellationToken cancellationToken) =>
        await Reached(scope, company).GroupBy(item => new { item.ToOperation, item.Status })
            .Select(group => new HelpTally(group.Key.ToOperation, group.Key.Status, group.Count())).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<HelpCompany>> CompaniesAsync(CancellationToken cancellationToken)
    {
        var asking = db.HelpRequests.Select(item => item.TenantId);
        return await db.Tenants.Companies().AsNoTracking().Where(company => asking.Contains(company.Id))
            .OrderBy(company => company.Name).Select(company => new HelpCompany(company.Id, company.Name)).ToListAsync(cancellationToken);
    }

    public Task<int> WaitingAtOperationAsync(CancellationToken cancellationToken) =>
        db.HelpRequests.AsNoTracking().CountAsync(item => item.ToOperation && item.Status == HelpStatus.Waiting, cancellationToken);

    public async Task<IReadOnlyList<HelpAsked>> AskedSinceAsync(DateTimeOffset since, CancellationToken cancellationToken) =>
        await db.HelpRequests.AsNoTracking().Where(item => item.OpenedAt >= since).GroupBy(item => new { item.Subject, item.ToOperation })
            .Select(group => new HelpAsked(group.Key.Subject, group.Key.ToOperation, group.Count())).ToListAsync(cancellationToken);

    public Task<HelpNews> NewsAsync(HelpScope? answering, HelpScope? asking, CancellationToken cancellationToken) => news.ReadAsync(answering, asking, cancellationToken);

    /// <summary>The scope; of one company only when the operation picks one.</summary>
    private IQueryable<HelpRequestEntity> Reached(HelpScope scope, Guid? company)
    {
        var reached = reach.Of(scope).AsNoTracking();
        return company is { } only ? reached.OfCompany(only) : reached;
    }

    /// <summary>Only the ones about a subject, and where someone's name or anything said has these words.</summary>
    private IQueryable<HelpRequestEntity> Matching(IQueryable<HelpRequestEntity> requests, string? subject, string? search)
    {
        if (!string.IsNullOrWhiteSpace(subject)) requests = requests.Where(item => item.Subject == subject);
        if (string.IsNullOrWhiteSpace(search)) return requests;
        var pattern = SearchPattern.Containing(search);
        return requests.Where(item => db.Users.Any(user => user.Id == item.RequesterId && EF.Functions.ILike(user.DisplayName, pattern, SearchPattern.Escape)) ||
            db.HelpMessages.Any(message => message.RequestId == item.Id && EF.Functions.ILike(message.Body, pattern, SearchPattern.Escape)));
    }

    /// <summary>Who waits comes first by who waits the longest; what does not wait, by what moved last.</summary>
    private static IQueryable<HelpRequestEntity> Ordered(IQueryable<HelpRequestEntity> requests, HelpStatus? status) => status == HelpStatus.Waiting
        ? requests.OrderBy(item => item.WaitingSince).ThenBy(item => item.Id)
        : requests.OrderByDescending(item => item.LastMessageAt).ThenByDescending(item => item.Id);
}
