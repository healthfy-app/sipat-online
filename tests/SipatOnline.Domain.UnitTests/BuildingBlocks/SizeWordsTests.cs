using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Domain.UnitTests.BuildingBlocks;

/// <summary>The size of a file as the refusals say it: a round number that always fits.</summary>
public sealed class SizeWordsTests
{
    [Theory]
    [InlineData(256 * 1024, "256 KB")]
    [InlineData(1_000_000, "1 MB")]
    [InlineData(2 * 1024 * 1024, "2 MB")]
    [InlineData(2L * 1024 * 1024 * 1024, "2 GB")]
    public void A_size_is_said_in_its_largest_unit_rounded_down(long bytes, string words) => Assert.Equal(words, SizeWords.Of(bytes));
}
