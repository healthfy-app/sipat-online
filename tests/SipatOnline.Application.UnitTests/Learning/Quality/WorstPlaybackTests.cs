using SipatOnline.Learning.Application.Quality;
using SipatOnline.Learning.Domain.Quality;

namespace SipatOnline.Application.UnitTests.Learning.Quality;

/// <summary>Which videos and which people the panel shows first when the delivery failed, and by what name.</summary>
public sealed class WorstPlaybackTests
{
    private static readonly QualityFilter Training = new(Guid.NewGuid(), Guid.NewGuid(), Day: 2);

    private readonly Sessions sessions = new();

    private WorstPlayback Worst => new(sessions);

    [Fact]
    public async Task The_ten_videos_that_stalled_the_most_come_from_the_worst_and_only_they_are_named()
    {
        foreach (var percent in new[] { 5, 12, 1, 8, 3, 10, 2, 7, 11, 4, 9, 6 }) sessions.Video($"{percent}%", Played(stalled: percent));

        var worst = await Worst.VideosAsync(Training, default);

        Assert.Equal(["12%", "11%", "10%", "9%", "8%", "7%", "6%", "5%", "4%", "3%"], worst.Select(video => video.Title));
        Assert.Equal(12, worst[0].Indicators.StalledTimePercent.Value);
        Assert.Equal(10, sessions.Named);
        Assert.Equal((Training, 3), (sessions.Asked, sessions.MinimumSessions));
    }

    [Fact]
    public async Task As_stalled_as_another_the_video_more_people_played_comes_first()
    {
        sessions.Video("Pouco visto", Played(stalled: 5, sessions: 3));
        sessions.Video("Muito visto", Played(stalled: 5, sessions: 90));

        Assert.Equal(["Muito visto", "Pouco visto"], (await Worst.VideosAsync(Training, default)).Select(video => video.Title));
    }

    [Fact]
    public async Task A_video_no_longer_in_the_library_keeps_its_name_and_has_no_page_to_open()
    {
        var kept = sessions.Video("Altura", Played(stalled: 9));
        sessions.Video("Dia 1 · Vídeo 2", Played(stalled: 5), inLibrary: false);

        Assert.Equal([(kept, "Altura"), (null, "Dia 1 · Vídeo 2")], (await Worst.VideosAsync(Training, default)).Select(video => (video.VideoId, video.Title)));
    }

    [Fact]
    public async Task The_people_a_video_never_started_for_come_before_the_ones_who_only_waited()
    {
        sessions.Person("Ana", Played(stalled: 50));
        sessions.Person("Bia", Played(stalled: 0, neverStarted: 1));
        sessions.Person("Caio", Played(stalled: 20, neverStarted: 1));
        sessions.Person("Davi", Played(stalled: 0, neverStarted: 2));

        var worst = await Worst.PeopleAsync(Training, default);

        Assert.Equal(["Davi", "Caio", "Bia", "Ana"], worst.Select(person => person.DisplayName));
        Assert.Equal(("ana", 4, 0, 50d), (worst[3].LoginIdentifier, worst[3].Sessions, worst[3].NeverStarted, worst[3].StalledTimePercent));
        // over a tenth of the time waiting is trouble
        Assert.Equal((Training, 0.10), (sessions.Asked, sessions.StalledShare));
    }

    [Fact]
    public async Task Fifty_people_are_shown_at_most_and_only_they_are_named()
    {
        for (var person = 0; person < 60; person++) sessions.Person($"Pessoa {person}", Played(stalled: person));

        var worst = await Worst.PeopleAsync(Training, default);

        Assert.Equal((50, "Pessoa 59", "Pessoa 10"), (worst.Count, worst[0].DisplayName, worst[^1].DisplayName));
        Assert.Equal(50, sessions.Named);
    }

    /// <param name="stalled">How much of the time was spent waiting, in percent.</param>
    private static QualityTotals Played(int stalled, int sessions = 4, int neverStarted = 0) =>
        new(sessions, neverStarted, StalledSessions: 1, StallMilliseconds: stalled * 1000, WatchedMilliseconds: (100 - stalled) * 1000, AverageStartupMilliseconds: 800);

    /// <summary>The sessions of the training, by video and by person, and what was asked of them.</summary>
    private sealed class Sessions : IWorstPlaybackStore
    {
        private readonly List<QualityGroup> videos = [];
        private readonly List<QualityGroup> people = [];
        private readonly Dictionary<Guid, PlayedTitle> titles = [];
        private readonly Dictionary<Guid, ViewerName> names = [];

        public QualityFilter? Asked { get; private set; }

        public int MinimumSessions { get; private set; }

        public double StalledShare { get; private set; }

        /// <summary>How many names were read.</summary>
        public int Named { get; private set; }

        public Guid Video(string title, QualityTotals totals, bool inLibrary = true)
        {
            var group = new QualityGroup(Guid.NewGuid(), totals);
            videos.Add(group);
            titles[group.Key] = new PlayedTitle(title, inLibrary);
            return group.Key;
        }

        public void Person(string name, QualityTotals totals)
        {
            var group = new QualityGroup(Guid.NewGuid(), totals);
            people.Add(group);
            names[group.Key] = new ViewerName(name, name.ToLowerInvariant());
        }

        public Task<IReadOnlyList<QualityGroup>> VideosAsync(QualityFilter filter, int minimumSessions, CancellationToken cancellationToken)
        {
            (Asked, MinimumSessions) = (filter, minimumSessions);
            return Task.FromResult<IReadOnlyList<QualityGroup>>(videos);
        }

        public Task<IReadOnlyList<QualityGroup>> PeopleAsync(QualityFilter filter, double stalledShare, CancellationToken cancellationToken)
        {
            (Asked, StalledShare) = (filter, stalledShare);
            return Task.FromResult<IReadOnlyList<QualityGroup>>(people);
        }

        public Task<IReadOnlyDictionary<Guid, PlayedTitle>> TitlesAsync(IReadOnlyCollection<Guid> videoIds, CancellationToken cancellationToken)
        {
            Named = videoIds.Count;
            return Task.FromResult<IReadOnlyDictionary<Guid, PlayedTitle>>(videoIds.ToDictionary(id => id, id => titles[id]));
        }

        public Task<IReadOnlyDictionary<Guid, ViewerName>> NamesAsync(IReadOnlyCollection<Guid> personIds, CancellationToken cancellationToken)
        {
            Named = personIds.Count;
            return Task.FromResult<IReadOnlyDictionary<Guid, ViewerName>>(personIds.ToDictionary(id => id, id => names[id]));
        }
    }
}
