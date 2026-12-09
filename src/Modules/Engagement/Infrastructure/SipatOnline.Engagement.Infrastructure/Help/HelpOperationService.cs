using SipatOnline.Engagement.Application.Help;
using SipatOnline.Engagement.Infrastructure.Comments;
using SipatOnline.Engagement.Infrastructure.Chat;
using SipatOnline.Infrastructure.Help;
using SipatOnline.Infrastructure.Comments;
using SipatOnline.Infrastructure.Chat;
using SipatOnline.Infrastructure;
using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Engagement.Infrastructure.Help;

/// <summary>
/// The operation's side: it answers the support the companies ask for. What the people of each company ask their
/// administration it reads, to know what is asked the most and write the frequent questions, and does not answer here.
/// </summary>
public sealed class HelpOperationService(PlatformDbContext db, HelpRules rules, HelpReading reading) : IHelpOperation
{
    public const string Participants = "participants";

    /// <param name="view">waiting, answered or closed, of what the companies asked; or participants, of what their people asked them.</param>
    /// <param name="status">With participants: only the ones that are waiting, answered or closed.</param>
    public async Task<Result<HelpOperationDesk>> ListAsync(string? view, string? status, Guid? companyId, string? subject, string? search, int offset, CancellationToken token)
    {
        var operation = rules.Operation();
        if (!operation.IsSuccess) return Result<HelpOperationDesk>.Failure(operation.Error);
        var everything = db.HelpRequests.AsNoTracking();
        var companies = await db.Tenants.AsNoTracking().Where(company => everything.Any(item => item.TenantId == company.Id))
            .OrderBy(company => company.Name).Select(company => new HelpCompany(company.Id, company.Name)).ToListAsync(token);
        var reached = companyId is { } only ? everything.Where(item => item.TenantId == only) : everything;
        var counted = await reached.GroupBy(item => new { item.ToOperation, item.Status }).Select(group => new { group.Key.ToOperation, group.Key.Status, Count = group.Count() }).ToListAsync(token);
        int Count(bool toOperation, HelpStatus of) => counted.Where(item => item.ToOperation == toOperation && item.Status == of).Sum(item => item.Count);

        var ofPeople = view == Participants;
        var chosen = HelpReading.StatusOf(ofPeople ? status : view);
        var listed = reached.Where(item => item.ToOperation == !ofPeople);
        if (chosen is not null) listed = listed.Where(item => item.Status == chosen);
        var rows = await reading.RowsAsync(HelpReading.Ordered(reading.Matching(listed, subject, search), chosen), offset, companies: true, token);
        return Result<HelpOperationDesk>.Success(new HelpOperationDesk(
            new HelpOperationCounts(Count(true, HelpStatus.Waiting), Count(true, HelpStatus.Answered), Count(true, HelpStatus.Closed), Count(false, HelpStatus.Waiting)),
            companies, rows.Items, rows.More));
    }

    public async Task<Result<HelpOperationAttention>> AttentionAsync(CancellationToken token)
    {
        var operation = rules.Operation();
        if (!operation.IsSuccess) return Result<HelpOperationAttention>.Failure(operation.Error);
        return Result<HelpOperationAttention>.Success(new HelpOperationAttention(
            await db.HelpRequests.AsNoTracking().CountAsync(item => item.ToOperation && item.Status == HelpStatus.Waiting, token)));
    }

    public Task<Result<HelpThread>> GetAsync(long id, CancellationToken token) => OnAsync(id, null, token);

    public Task<Result<HelpThread>> AnswerAsync(long id, string? text, CancellationToken token) =>
        OnAsync(id, (user, request) => rules.AddAsync(request, user, HelpSide.Operation, text, token), token);

    public Task<Result<HelpThread>> CloseAsync(long id, CancellationToken token) => OnAsync(id, async (user, request) =>
    {
        await rules.CloseAsync(request, user, token);
        return Result<HelpRequestEntity>.Success(request);
    }, token);

    private async Task<Result<HelpThread>> OnAsync(long id, Func<Guid, HelpRequestEntity, Task<Result<HelpRequestEntity>>>? act, CancellationToken token)
    {
        var operation = rules.Operation();
        if (!operation.IsSuccess) return Result<HelpThread>.Failure(operation.Error);
        if (await db.HelpRequests.SingleOrDefaultAsync(item => item.Id == id, token) is not { } request) return HelpRules.NotFound<HelpThread>();
        if (act is not null)
        {
            if (!request.ToOperation)
                return HelpRules.Forbidden<HelpThread>("Quem responde a este pedido é a administração da empresa. Para responder por ela, abra a empresa.");
            var done = await act(operation.Value, request);
            if (!done.IsSuccess) return Result<HelpThread>.Failure(done.Error);
        }

        return Result<HelpThread>.Success(await reading.ThreadAsync(request,
            new HelpReader(operation.Value, Asking: false, CanAnswer: request.ToOperation, Operation: true, SeesTies: true), token));
    }
}
