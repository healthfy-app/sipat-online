using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Engagement.Domain.Help;

namespace SipatOnline.Engagement.Application.Help;

/// <summary>
/// How what happened to a request is kept: the request, its message and the history together, or nothing. A message
/// from who asked makes it wait; one from who answers makes it answered, and is what who asked has not read yet.
/// </summary>
public sealed class HelpRecords(IHelpRequestStore requests, IHelpEntryStore entries, IApplicationUnitOfWork unitOfWork, HelpAudit audit)
{
    public async Task OpenedAsync(HelpRequest request, string body, CancellationToken cancellationToken)
    {
        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        await requests.AddAsync(request, cancellationToken);
        entries.Add(HelpEntry.Of(request, request.RequesterId, HelpSide.Requester, body, request.OpenedAt));
        await audit.RequestAsync(request.RequesterId, request, "opened", cancellationToken);
        await requests.SaveAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task WrittenAsync(HelpRequest request, HelpEntry entry, CancellationToken cancellationToken)
    {
        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        if (entry.Side == HelpSide.Requester)
        {
            entries.Add(entry);
            request.Asked(entry.SentAt);
            requests.Put(request);
        }
        else
        {
            request.Answered(entry.SentAt);
            requests.Put(request);
            await audit.RequestAsync(entry.AuthorId, request, "answered", cancellationToken);
            request.AnswerIs(await entries.KeepAsync(entry, cancellationToken));
            requests.Put(request);
        }

        await requests.SaveAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task ClosedAsync(HelpRequest request, Guid by, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (!request.Close(by, now)) return;
        requests.Put(request);
        await audit.RequestAsync(by, request, "closed", cancellationToken);
        await requests.SaveAsync(cancellationToken);
    }

    public async Task ReadAsync(HelpRequest request, long lastId, CancellationToken cancellationToken)
    {
        if (!request.ReadUpTo(lastId)) return;
        requests.Put(request);
        await requests.SaveAsync(cancellationToken);
    }
}
