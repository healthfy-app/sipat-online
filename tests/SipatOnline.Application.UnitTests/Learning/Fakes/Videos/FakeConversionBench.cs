using SipatOnline.Learning.Application.Conversion;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Application.UnitTests.Learning.Fakes.Videos;

/// <summary>The bench of the conversion: opened, what is made, what is stored and left again go to the journal.</summary>
internal sealed class FakeConversionBench(List<string> journal) : IConversionBench, IConversionWork
{
    public bool HasOriginal { get; set; } = true;

    /// <summary>How many lines tall the original is.</summary>
    public int? Lines { get; set; } = 1080;

    /// <summary>What the 720p made here is like.</summary>
    public MadeVideo Made { get; set; } = new(9_000, 60_000, [1]);

    /// <summary>The version the converter refuses to make.</summary>
    public VideoRendition? Refused { get; set; }

    /// <summary>What happens while a version is stored, told when the conversion is to stop.</summary>
    public Func<CancellationToken, Task> Meanwhile { get; set; } = _ => Task.CompletedTask;

    public IConversionWork Open(ClaimedConversionJob job)
    {
        journal.Add("open");
        return this;
    }

    public Task<bool> BringOriginalAsync(CancellationToken cancellationToken) => Task.FromResult(HasOriginal);

    public Task<int?> OriginalLinesAsync(CancellationToken cancellationToken) => Task.FromResult(Lines);

    public Task<ConversionError?> MakeAsync(VideoRendition rendition, CancellationToken cancellationToken)
    {
        if (rendition == Refused) return Task.FromResult<ConversionError?>(ConversionErrors.TookTooLong);
        journal.Add($"make {rendition}");
        return Task.FromResult<ConversionError?>(null);
    }

    public Task<MadeVideo> InspectAsync(CancellationToken cancellationToken) => Task.FromResult(Made);

    public Task StoreAsync(VideoRendition rendition, CancellationToken cancellationToken)
    {
        journal.Add($"store {rendition}");
        return Meanwhile(cancellationToken);
    }

    public void Dispose() => journal.Add("leave");
}
