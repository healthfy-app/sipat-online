using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.Application.UnitTests.Users;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Comments;
using SipatOnline.Engagement.Application.Comments.Likes;
using SipatOnline.Engagement.Application.Comments.Likes.Lists;
using SipatOnline.Engagement.Domain.Comments.Likes;
using SipatOnline.Learning.Contracts;
using SipatOnline.Sipats.Application.Window;

namespace SipatOnline.Application.UnitTests.Engagement;

/// <summary>Someone asks who is behind the numbers of the likes: from inside a company, or from a page of many companies.</summary>
/// <param name="reach">How far they reach inside <see cref="Company"/>.</param>
/// <param name="companies">The companies they read on a page of many; null when the page is not theirs.</param>
internal sealed class LikeListsScene(CompanyReach reach, CompanyScope? companies = null) : ICompanyAudience, IVideoCards, IVideoLikeLists
{
    public const string Gone = "catalog:gone";

    private static readonly DateTimeOffset Now = new(2026, 12, 31, 15, 0, 0, TimeSpan.Zero);

    public static Guid Company { get; } = Guid.NewGuid();

    /// <summary>What was read, in order: of which companies, and which likes.</summary>
    public List<(CompanyScope Scope, LikesAsked? Which)> Read { get; } = [];

    /// <summary>The videos whose names were asked for, one time each.</summary>
    public List<string> Named { get; } = [];

    private LikeReach Reach => new(AccessOf(reach), this);

    private LikePeriods Periods { get; } = new(new CommentOptions(), new FixedClock(Now));

    public Task<Result<Page<GivenLike>>> LikesAsync(VideoLikesQuery query) =>
        new ListVideoLikes(Reach, Periods, this, new LikedVideoTitles(this)).HandleAsync(query, CancellationToken.None);

    public Task<Result<Page<LikedComment>>> CommentsAsync(LikedCommentsQuery query) =>
        new ListLikedComments(Reach, Periods, this, new LikedVideoTitles(this)).HandleAsync(query, CancellationToken.None);

    /// <summary>Every list, asked by the same person of the same companies: what each one was refused for, or null.</summary>
    public async Task<IReadOnlyList<DomainError?>> EachAsync(LikesOf whose)
    {
        var list = ListAsked.Of(null, null, null, null, null);
        return
        [
            Refusal(await LikesAsync(new(whose, list))),
            Refusal(await CommentsAsync(new(whose, list))),
            Refusal(await new ListVideoLikers(Reach, Periods, this).HandleAsync(new(whose, list), CancellationToken.None)),
            Refusal(await new ListCommentLikers(Reach, Periods, this).HandleAsync(new(whose, list, 7), CancellationToken.None)),
            Refusal(await new ListVideoWatchers(Reach, this).HandleAsync(new(whose, list, "catalog:x"), CancellationToken.None)),
        ];
    }

    private static DomainError? Refusal<T>(Result<T> result) where T : notnull => result.IsSuccess ? null : result.Error;

    private static CommentAccess AccessOf(CompanyReach reach)
    {
        var actor = new FakeCurrentActor(PlatformRoles.ClientAdmin, Guid.NewGuid().ToString("D"));
        var directory = new FakeCommentDirectory(new CommentMember("Vera", null, true, Company, Muted: false, Enabled: true));
        return new CommentAccess(new FakeTenantContext(Company), actor, new FakeCompanyReach(reach), directory, new ObservedCommentsScene.FakeComments(),
            new CommentWindow(directory, new TrainingWindow(new FakeCompanyAccess(), actor, new FixedClock(Now))));
    }

    Task<CompanyScope?> ICompanyAudience.ScopeAsync(CancellationToken cancellationToken) => Task.FromResult(companies);

    Task<IReadOnlyDictionary<string, VideoCard>> IVideoCards.OfAsync(IReadOnlyCollection<string> references, IReadOnlyCollection<Guid>? companyIds, CancellationToken cancellationToken)
    {
        Named.AddRange(references);
        return Task.FromResult<IReadOnlyDictionary<string, VideoCard>>(references.Where(reference => reference != Gone)
            .ToDictionary(reference => reference, reference => new VideoCard($"Vídeo {reference}", "Sipat", null, null)));
    }

    Task<IReadOnlyDictionary<string, int>> IVideoCards.WatchersAsync(IReadOnlyCollection<Guid>? companyIds, CancellationToken cancellationToken) => throw new NotSupportedException();

    Task<Page<GivenLike>> IVideoLikeLists.LikesAsync(CompanyScope scope, LikesAsked which, ListAsked list, CancellationToken cancellationToken) =>
        Answer(scope, which, list, One("catalog:luvas"), One("catalog:luvas"), One(Gone));

    Task<Page<Liker>> IVideoLikeLists.PeopleAsync(CompanyScope scope, VideoLikePeriod period, ListAsked list, CancellationToken cancellationToken) =>
        Answer<Liker>(scope, new LikesAsked(period), list);

    Task<Page<LikedComment>> IVideoLikeLists.CommentsAsync(CompanyScope scope, VideoLikePeriod period, bool onlyLiked, ListAsked list, CancellationToken cancellationToken) =>
        Answer(scope, new LikesAsked(period), list, new LikedComment(1, false, Guid.NewGuid(), "Ana", false, Company, "Empresa", Gone, "Boa!", Now, 2));

    Task<Page<CommentLiker>> IVideoLikeLists.OfCommentAsync(CompanyScope scope, long commentId, VideoLikePeriod period, ListAsked list, CancellationToken cancellationToken) =>
        Answer<CommentLiker>(scope, new LikesAsked(period), list);

    Task<Page<VideoWatcher>> IVideoLikeLists.WatchersAsync(CompanyScope scope, string video, ListAsked list, CancellationToken cancellationToken) =>
        Answer<VideoWatcher>(scope, null, list);

    private Task<Page<T>> Answer<T>(CompanyScope scope, LikesAsked? which, ListAsked list, params T[] rows)
    {
        Read.Add((scope, which));
        return Task.FromResult(list.Page.Of(rows, rows.Length));
    }

    private static GivenLike One(string video) => new(Guid.NewGuid(), "Ana", "ana", Company, "Empresa", video, Now, null);
}
