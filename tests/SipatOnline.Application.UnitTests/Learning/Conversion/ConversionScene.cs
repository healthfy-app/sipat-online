using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.Application.UnitTests.Learning.Fakes.Videos;
using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.Learning.Application.Conversion;

namespace SipatOnline.Application.UnitTests.Learning.Conversion;

/// <summary>The worker of the conversion, at night, with its bench, its queue and its lease in memory.</summary>
internal sealed class ConversionScene
{
    /// <summary>1h30 in Brasília.</summary>
    public static readonly DateTimeOffset Night = new(2026, 12, 22, 4, 30, 0, TimeSpan.Zero);

    public static readonly ConversionSettings Settings = new(
        Enabled: true, Lease: TimeSpan.FromMinutes(2), RenewEvery: TimeSpan.FromSeconds(30), LookEvery: TimeSpan.FromSeconds(30));

    public ConversionScene()
    {
        (Bench, Library) = (new FakeConversionBench(Journal), new FakeConversionLibrary(Journal));
        var work = new FakeUnitOfWork(Journal);
        var sources = new ConversionSources(Library, Log);
        var failure = new ConversionFailure(work, Library, Library, sources, Log, Clock);
        var queue = new ConversionQueue(Library, failure, Library, Settings, Log, Clock);
        Run = new ConversionRun(Bench, new ConversionResults(work, Library, Library, new FakeVideoStorage(journal: Journal), sources, Clock));
        Processor = new VideoConversionProcessor(queue, failure, Run, new ConversionLeases(Renewal, Settings, Renewal, Clock), Activity, Log);
        Turn = new ConversionTurn(Processor, queue, new TriedTonight(Clock));
    }

    public List<string> Journal { get; } = [];

    public RingingClock Clock { get; } = new(Night);

    public FakeConversionBench Bench { get; }

    public FakeConversionLibrary Library { get; }

    public FakeConversionLog Log { get; } = new();

    public FakeLeaseRenewal Renewal { get; } = new();

    public VideoConversionActivity Activity { get; } = new();

    public ConversionRun Run { get; }

    public VideoConversionProcessor Processor { get; }

    public ConversionTurn Turn { get; }

    public ConversionLease Lease(Guid jobId) => ConversionLease.Start(jobId, Renewal, Settings, Renewal, Clock);

    /// <summary>Another worker takes the job, and the next renewal finds it out.</summary>
    public async Task TakeOverAsync(ConversionLease lease)
    {
        Renewal.Answer = _ => Task.FromResult(false);
        await Clock.PassAsync(Settings.RenewEvery);
        await LostAsync(lease);
    }

    /// <summary>The conversion is told the job is no longer its own; never told, the test fails instead of waiting.</summary>
    public static Task LostAsync(ConversionLease lease) =>
        Assert.ThrowsAsync<TaskCanceledException>(() => Task.Delay(TimeSpan.FromSeconds(10), lease.Lost));
}
