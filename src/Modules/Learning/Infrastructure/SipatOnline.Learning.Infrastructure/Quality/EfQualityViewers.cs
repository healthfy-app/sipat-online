using System.Linq.Expressions;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Infrastructure.Persistence.Identity;
using SipatOnline.Learning.Application.Quality;
using SipatOnline.Learning.Application.Quality.Viewers;
using SipatOnline.Learning.Domain.Quality;

namespace SipatOnline.Learning.Infrastructure.Quality;

public sealed class EfQualityViewers(PlatformDbContext db) : IQualityViewers
{
    // who never got to watch anything had no time to stall in
    private static readonly Expression<Func<OfPerson<SessionGroup<Guid>>, double>> StalledTime = row =>
        row.Fact.Totals.WatchedMilliseconds + row.Fact.Totals.StallMilliseconds == 0 ? 0
            : row.Fact.Totals.StallMilliseconds * 100d / (row.Fact.Totals.WatchedMilliseconds + row.Fact.Totals.StallMilliseconds);

    public async Task<Page<QualityViewer>> InAsync(QualityFilter filter, SessionCut cut, ListAsked list, CancellationToken cancellationToken)
    {
        var rows = db.SessionsOf(filter).In(cut).TotalsBy(item => item.ParticipantId).WithPeople(db, group => group.Key).Named(list.Words);
        var (column, down) = list.OrderOr(QualityViewer.MostTrouble);
        var ordered = column switch
        {
            QualityViewerColumn.Name => rows.ByOptional(row => row.Name, down),
            QualityViewerColumn.Unit => rows.ByOptional(row => row.Unit, down),
            QualityViewerColumn.Sessions => rows.By(row => row.Fact.Totals.Sessions, down),
            QualityViewerColumn.NeverStarted => rows.By(row => row.Fact.Totals.NeverStarted, down),
            QualityViewerColumn.StalledTime => rows.By(StalledTime, down),
            _ => rows.By(row => row.Fact.Totals.StalledSessions, down),
        };
        return await ordered.ThenBy(row => row.Name).ThenBy(row => row.Fact.Key).PageAsync(list.Page, row => new QualityViewer(
            row.Fact.Key, row.Name, row.Login, row.Unit, row.Fact.Totals.Sessions, row.Fact.Totals.StalledSessions, row.Fact.Totals.NeverStarted,
            row.Fact.Totals.WatchedMilliseconds + row.Fact.Totals.StallMilliseconds == 0 ? 0
                : row.Fact.Totals.StallMilliseconds * 100d / (row.Fact.Totals.WatchedMilliseconds + row.Fact.Totals.StallMilliseconds)), cancellationToken);
    }
}
