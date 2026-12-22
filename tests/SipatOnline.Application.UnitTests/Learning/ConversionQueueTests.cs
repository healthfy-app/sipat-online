using SipatOnline.Learning.Application.Conversion;

namespace SipatOnline.Application.UnitTests.Learning;

public sealed class ConversionQueueTests
{
    [Theory]
    [InlineData("2026-12-22T03:59:00Z", false)]
    [InlineData("2026-12-22T04:00:00Z", true)]
    [InlineData("2026-12-22T07:59:00Z", true)]
    [InlineData("2026-12-22T08:00:00Z", false)]
    [InlineData("2026-12-22T17:00:00Z", false)]
    public void The_night_is_from_1h_to_5h_of_Brasilia(string moment, bool night) =>
        Assert.Equal(night, ConversionQueue.IsNight(DateTimeOffset.Parse(moment, System.Globalization.CultureInfo.InvariantCulture)));
}
