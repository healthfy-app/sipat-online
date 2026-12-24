using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SipatOnline.Engagement.Application.Chat;
using SipatOnline.Engagement.Application.Help;
using SipatOnline.Engagement.Domain.Help;
using SipatOnline.Engagement.Infrastructure.Chat;
using SipatOnline.Engagement.Infrastructure.Comments;
using SipatOnline.Engagement.Infrastructure.Help;
using SipatOnline.Identity.Domain.Signup;
using SipatOnline.Identity.Infrastructure.Signup;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Engagement.Chat;
using SipatOnline.Infrastructure.Persistence.Engagement.Comments;
using SipatOnline.Infrastructure.Persistence.Engagement.Help;
using SipatOnline.Infrastructure.Persistence.Identity.Signup;
using SipatOnline.Infrastructure.Persistence.Learning.Participation;
using SipatOnline.IntegrationTests.Support;
using SipatOnline.Learning.Application.Playback;
using SipatOnline.Learning.Infrastructure.Playback;

namespace SipatOnline.IntegrationTests.Platform;

/// <summary>
/// What each module keeps for a time only, on a real database: a minute past it goes, a minute before it stays, and what is
/// evidence stays whatever its age. No server runs here, so the daily round deletes nothing while the test looks.
/// </summary>
public sealed class RetentionPeriodsTests
{
    private static readonly DateTimeOffset Now = new(2027, 1, 10, 15, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan Minute = TimeSpan.FromMinutes(1);
    private static readonly Guid Company = Guid.NewGuid();
    private static readonly Guid Person = Guid.NewGuid();

    [DockerFact]
    public async Task A_message_of_the_chat_goes_unless_it_is_evidence()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var db = ContextOf(postgres);
        var options = new ChatOptions();
        db.ChatMessages.AddRange(
            Message("antiga", options.Kept + Minute), Message("no prazo", options.Kept - Minute),
            Message("prova", options.Kept + Minute, preserved: true), Message("removida", options.Kept + Minute, removed: true));
        await db.SaveChangesAsync();

        Assert.Equal(2, await new ChatRetention(db, options).PurgeAsync(Now, default));

        Assert.Equal(["no prazo", "prova"], await db.ChatMessages.AsNoTracking().Select(item => item.Body).OrderBy(body => body).ToListAsync());

        static ChatMessageEntity Message(string body, TimeSpan age, bool preserved = false, bool removed = false) => new()
        {
            TenantId = Company,
            AuthorId = Person,
            Body = body,
            SentAt = Now - age,
            PreservedAt = preserved ? Now : null,
            RemovedAt = removed ? Now : null,
        };
    }

    [DockerFact]
    public async Task A_comment_goes_with_its_answers_unless_one_of_them_is_evidence()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var db = ContextOf(postgres);
        var options = new ChatOptions();
        var (old, recent) = (options.Kept + Minute, options.Kept - Minute);
        await ThreadAsync("antigo", old, answered: recent);
        await ThreadAsync("no prazo", recent, answered: recent);
        await ThreadAsync("prova", old, answered: recent, preserved: true);
        await ThreadAsync("com prova", old, answered: recent, answerPreserved: true);

        Assert.Equal(1, await new CommentRetention(db, options).PurgeAsync(Now, default));

        Assert.Equal(
            ["com prova", "com prova: resposta", "no prazo", "no prazo: resposta", "prova", "prova: resposta"],
            (await db.VideoComments.AsNoTracking().Select(item => item.Body).ToListAsync()).Order(StringComparer.Ordinal));

        async Task ThreadAsync(string body, TimeSpan age, TimeSpan answered, bool preserved = false, bool answerPreserved = false)
        {
            var comment = Comment(body, age, null, preserved);
            db.VideoComments.Add(comment);
            await db.SaveChangesAsync();
            db.VideoComments.Add(Comment($"{body}: resposta", answered, comment.Id, answerPreserved));
            await db.SaveChangesAsync();
        }

        static VideoCommentEntity Comment(string body, TimeSpan age, long? parent, bool preserved) => new()
        {
            TenantId = Company,
            SipatEventId = Company,
            VideoReference = "video",
            VideoTitle = "Altura",
            AuthorId = Person,
            Body = body,
            ParentId = parent,
            SentAt = Now - age,
            PreservedAt = preserved ? Now : null,
        };
    }

    [DockerFact]
    public async Task A_request_for_help_goes_by_its_last_message_and_an_answered_one_left_quiet_is_closed()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var db = ContextOf(postgres);
        var options = new HelpOptions();
        db.HelpRequests.AddRange(
            Request("velho", HelpStatus.Closed, options.Kept + Minute), Request("no prazo", HelpStatus.Closed, options.Kept - Minute),
            Request("quieto", HelpStatus.Answered, options.Quiet + Minute), Request("há pouco", HelpStatus.Answered, options.Quiet - Minute),
            // nobody answered it: it waits for the administration however long it takes
            Request("esperando", HelpStatus.Waiting, options.Quiet + Minute));
        await db.SaveChangesAsync();

        Assert.Equal(1, await new HelpRetention(db, options).PurgeAsync(Now, default));

        var kept = await db.HelpRequests.AsNoTracking().ToDictionaryAsync(item => item.Excerpt, item => (item.Status, item.ClosedAt));
        Assert.Equal(["esperando", "há pouco", "no prazo", "quieto"], kept.Keys.Order(StringComparer.Ordinal));
        Assert.Equal((HelpStatus.Closed, Now), kept["quieto"]);
        Assert.Equal((HelpStatus.Answered, null), kept["há pouco"]);
        Assert.Equal((HelpStatus.Waiting, null), kept["esperando"]);

        static HelpRequestEntity Request(string excerpt, HelpStatus status, TimeSpan quietFor) => new()
        {
            TenantId = Company,
            RequesterId = Person,
            Excerpt = excerpt,
            Status = status,
            OpenedAt = Now - quietFor - TimeSpan.FromDays(400),
            LastMessageAt = Now - quietFor,
        };
    }

    [DockerFact]
    public async Task A_signup_nobody_decided_and_the_receipt_of_one_refused_go_each_in_its_time()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var db = ContextOf(postgres);
        var options = new SignupOptions();
        db.SignupRequests.AddRange(
            Signup("esquecido", SignupStatus.Pending, options.PendingKept + Minute), Signup("esperando", SignupStatus.Pending, options.PendingKept - Minute),
            Signup("recusado", SignupStatus.Refused, options.RefusedKept + Minute), Signup("recusado há pouco", SignupStatus.Refused, options.RefusedKept - Minute),
            // who came in is a person of the company: the record of how stays
            Signup("aprovado", SignupStatus.Approved, options.PendingKept + options.RefusedKept));
        await db.SaveChangesAsync();

        Assert.Equal(2, await new SignupRetention(db, Options.Create(options)).PurgeAsync(Now, default));

        Assert.Equal(["aprovado", "esperando", "recusado há pouco"],
            (await db.SignupRequests.AsNoTracking().Select(item => item.Name).ToListAsync()).Order(StringComparer.Ordinal));

        static SignupRequestEntity Signup(string name, SignupStatus status, TimeSpan age) => new()
        {
            Id = Guid.NewGuid(),
            TenantId = Company,
            LinkName = "Entrada",
            Status = status,
            Name = name,
            NameKey = name,
            Login = name,
            NormalizedLogin = name,
            ReceiptHash = name,
            // the refused one counts from the refusal, not from when it was asked
            CreatedAt = status == SignupStatus.Pending ? Now - age : Now.AddYears(-1),
            DecidedAt = status == SignupStatus.Pending ? null : Now - age,
        };
    }

    [DockerFact]
    public async Task The_old_playback_sessions_go_all_of_them_a_batch_at_a_time()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var db = ContextOf(postgres);
        var options = new PlaybackOptions();
        const int old = 5_001;
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO learning."PlaybackGrants" ("Id", "ParticipantId", "LessonId", "VideoId", "DurationMilliseconds", "StartedAt", "ExpiresAt", "WatchedRangesJson")
            SELECT gen_random_uuid(), {Person}, {Company}, {Company}, 60000, {Now}, {Now - options.OldSessionsKeptFor - Minute}, '[]' FROM generate_series(1, {old})
            """);
        var recent = new PlaybackGrantEntity { Id = Guid.NewGuid(), ParticipantId = Person, StartedAt = Now, ExpiresAt = Now - options.OldSessionsKeptFor + Minute };
        db.PlaybackGrants.Add(recent);
        await db.SaveChangesAsync();

        Assert.Equal(old, await new PlaybackRetention(db, options).PurgeAsync(Now, default));

        Assert.Equal([recent.Id], await db.PlaybackGrants.AsNoTracking().Select(grant => grant.Id).ToListAsync());
    }

    private static PlatformDbContext ContextOf(TestDatabase postgres) =>
        new(new DbContextOptionsBuilder<PlatformDbContext>().UseNpgsql(postgres.ConnectionString).Options);
}
