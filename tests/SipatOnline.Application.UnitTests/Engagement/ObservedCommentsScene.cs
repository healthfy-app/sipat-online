using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.Application.UnitTests.Users;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Comments;
using SipatOnline.Engagement.Application.Comments.Likes;
using SipatOnline.Engagement.Application.Comments.Moderation;
using SipatOnline.Engagement.Application.Comments.Observation;
using SipatOnline.Engagement.Domain.Comments;
using SipatOnline.Sipats.Application.Window;
using SipatOnline.Sipats.Contracts;

namespace SipatOnline.Application.UnitTests.Engagement;

/// <summary>A company with one video open under a published training, liked by three people and with one comment; someone looks at it.</summary>
internal sealed class ObservedCommentsScene
{
    private static readonly Guid Company = Guid.NewGuid();
    private static readonly Guid Training = Guid.NewGuid();
    private readonly FakeRest rest;

    public ObservedCommentsScene(string role = PlatformRoles.PlatformOperator, bool switchedOn = true, bool published = true)
    {
        var actor = new FakeCurrentActor(role, Me.ToString("D"));
        var clock = new FixedClock(DateTimeOffset.UnixEpoch);
        rest = new FakeRest(new CommentMember("Ana", "/foto", true, Company, Muted: false, switchedOn));
        Access = new CommentAccess(new FakeTenantContext(Company), actor, new FakeCompanyReach(role), rest, Comments,
            new CommentWindow(rest, new TrainingWindow(new FakeCompanyAccess(), actor, clock)));
        Videos = new ObservedVideos(Access, rest, new FakeTrainings(published));
    }

    public static Guid Me { get; } = Guid.NewGuid();

    public static Guid Track { get; } = Guid.NewGuid();

    public static Guid Lesson { get; } = Guid.NewGuid();

    public FakeComments Comments { get; } = new();

    /// <summary>Everyone who was shown the likes or the comments, as they were shown them.</summary>
    public List<CommentViewer> Shown { get; } = [];

    private CommentAccess Access { get; }

    private ObservedVideos Videos { get; }

    public Task<Result<VideoLike>> LikeAsync(Guid? lesson = null) =>
        new GetObservedLike(Videos, new FakeLikes(Shown)).HandleAsync(new(Track, lesson ?? Lesson), CancellationToken.None);

    public Task<Result<VideoCommentPage>> CommentsAsync() =>
        new ListObservedComments(Videos, new FakeReads(Shown)).HandleAsync(new(Track, Lesson, null), CancellationToken.None);

    public Task<Result<IReadOnlyList<VideoComment>>> RepliesAsync(long commentId) =>
        new ListObservedReplies(Access, new FakeReads(Shown)).HandleAsync(new(commentId, null), CancellationToken.None);

    /// <summary>The comments kept in the company.</summary>
    internal sealed class FakeComments : ICommentStore
    {
        private readonly Dictionary<long, CommentEntry> kept = [];

        public long Say(long? parent = null, bool removed = false)
        {
            var id = kept.Count + 1;
            kept[id] = new CommentEntry(id, new CommentVoice(Company, Guid.NewGuid(), false, false), new CommentPlace(Training, "catalog:x", "Vídeo"),
                parent, "Boa!", DateTimeOffset.UnixEpoch, CommentModeration.None with { RemovedAt = removed ? DateTimeOffset.UnixEpoch : null });
            return id;
        }

        public Task<CommentEntry?> FindAsync(long id, CancellationToken cancellationToken) => Task.FromResult(kept.GetValueOrDefault(id));

        public Task<bool> InSightAsync(long id, CancellationToken cancellationToken) => Task.FromResult(kept.GetValueOrDefault(id) is { InSight: true });

        public Task<CommentEntry?> FindModeratedAsync(CommentViewer viewer, long id, bool ownToo, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task HoldAsync(long id, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<CommentEntry?> RepeatedAsync(CommentEntry draft, DateTimeOffset since, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task AddAsync(CommentEntry entry, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task UpdateAsync(CommentEntry entry, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    /// <summary>The account of who asks, and the one video open; nobody asks here whose the day is.</summary>
    private sealed class FakeRest(CommentMember member) : ICommentDirectory, IOpenVideos
    {
        public Task<CommentMember?> MemberAsync(Guid user, Guid tenant, CancellationToken cancellationToken) => Task.FromResult<CommentMember?>(member);

        public Task<CommentPlace?> FindAsync(Guid trackId, Guid lessonId, CancellationToken cancellationToken) =>
            Task.FromResult((trackId, lessonId) == (Track, Lesson) ? new CommentPlace(Training, "catalog:x", "Vídeo") : null);

        public Task<CommentPlace?> PlaceAsync(CommentViewer viewer, Guid trackId, Guid lessonId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<bool> HasTrainingAsync(CommentViewer viewer, Guid trainingId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<DateTimeOffset?> TrainingEndAsync(Guid trainingId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<bool> SwitchAsync(Guid tenant, bool off, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    private sealed class FakeTrainings(bool published) : IPublishedTrainings
    {
        public Task<IReadOnlyList<PublishedTraining>> OfAsync(IReadOnlyCollection<Guid> companyIds, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<PublishedTraining>>(published && companyIds.Contains(Company)
                ? [new(Training, Company, "SIPAT 2027", DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch.AddDays(5))] : []);
    }

    private sealed class FakeLikes(List<CommentViewer> shown) : IVideoLikeQueries
    {
        public Task<VideoLike> StateAsync(CommentViewer viewer, CommentPlace place, CancellationToken cancellationToken)
        {
            shown.Add(viewer);
            return Task.FromResult(new VideoLike(false, 3, null));
        }

        public Task<IReadOnlyList<MyVideoReaction>> MineAsync(CommentViewer viewer, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    private sealed class FakeReads(List<CommentViewer> shown) : ICommentQueries
    {
        private static readonly VideoComment One = new(1, "Vera", null, false, false, false, "Boa!", DateTimeOffset.UnixEpoch, 0, []);

        public Task<VideoCommentPage> PageAsync(CommentViewer viewer, CommentPlace place, long? before, CancellationToken cancellationToken)
        {
            shown.Add(viewer);
            return Task.FromResult(new VideoCommentPage(true, viewer.Muted, viewer.Moderates, viewer.Name, viewer.Picture, 1, [One], false));
        }

        public Task<IReadOnlyList<VideoComment>> RepliesAsync(CommentViewer viewer, long commentId, long? after, CancellationToken cancellationToken)
        {
            shown.Add(viewer);
            return Task.FromResult<IReadOnlyList<VideoComment>>([One]);
        }

        public Task<CommentDesk> DeskAsync(CommentViewer viewer, CommentDeskFilter filter, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<CommentAttention> AttentionAsync(CommentViewer viewer, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<IReadOnlyList<CommentMuted>> MutedAsync(CommentViewer viewer, CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}
