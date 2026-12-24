using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Mail;
using SipatOnline.Tenancy.Domain.Entries;

namespace SipatOnline.Tenancy.Application.Entries;

/// <summary>
/// The entries a page at a time. The counts of the lists follow the search, so that what is not in the one on the screen is
/// seen to be in another; the numbers of the top never do.
/// </summary>
public sealed class ReadEntryPage(EntryDesk desk, ISiteEntryStore entries, ISiteMailDesk mails, EntryLines lines) : IUseCase<ReadEntryPageQuery, EntryPage>
{
    public async Task<Result<EntryPage>> HandleAsync(ReadEntryPageQuery query, CancellationToken cancellationToken)
    {
        if (!desk.IsOperation) return EntryErrors.Forbidden;
        if (!query.Page.IsValid) return TenancyErrors.PageInvalid;

        var today = Brasilia.DateOf(desk.Now);
        var found = await entries.PageAsync(query.Filter, query.Page, today, cancellationToken);
        var all = await entries.TallyAsync(null, today, cancellationToken);
        var searched = string.IsNullOrWhiteSpace(query.Filter.Search) ? all : await entries.TallyAsync(query.Filter.Search, today, cancellationToken);
        return Result<EntryPage>.Success(new EntryPage(mails.ChatAddress,
            query.Page.Of(await lines.OfAsync(found.Items, cancellationToken), found.TotalCount), EntryCounts.Of(searched), EntryNumbers.Of(all)));
    }
}
