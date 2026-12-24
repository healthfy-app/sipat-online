using SipatOnline.Learning.Domain.Dubs;

namespace SipatOnline.Domain.UnitTests.Learning.Dubs;

public sealed class SpeakingTurnTests
{
    [Fact]
    public void What_a_person_says_without_a_pause_is_one_turn() =>
        Assert.Equal(
            [new SpeakingTurn(0, 1.5, 0), new SpeakingTurn(1.6, 2, 1), new SpeakingTurn(2.1, 3, 0), new SpeakingTurn(4.5, 5, 0)],
            SpeakingTurn.Join(
            [
                new SpeakingTurn(0, 0.5, 0), new SpeakingTurn(0.6, 1.5, 0), new SpeakingTurn(1.6, 2, 1),
                new SpeakingTurn(2.1, 3, 0), new SpeakingTurn(4.5, 5, 0)
            ]));

    [Theory]
    [InlineData(0, 5, 2)]
    [InlineData(3.5, 10, 0.5)]
    [InlineData(4, 10, 0)]
    public void Only_what_falls_between_two_moments_counts(double start, double end, double seconds) =>
        Assert.Equal(seconds, new SpeakingTurn(2, 4, 0).Within(start, end));
}
