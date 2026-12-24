using SipatOnline.Learning.Domain.Dubs;

namespace SipatOnline.Domain.UnitTests.Learning.Dubs;

public sealed class DubVoicesTests
{
    [Theory]
    [InlineData(null, "each", "female", "female")]
    [InlineData(" MALE ", "male", "male", "male")]
    [InlineData("female", "female", "female", "female")]
    [InlineData("each", "each", "each", "female")]
    [InlineData("robot", "each", "each", "female")]
    public void What_is_asked_for_is_a_voice_for_each_person_unless_it_says_one(string? voice, string asked, string kept, string person) =>
        Assert.Equal((asked, kept, person), (DubVoices.Asked(voice), DubVoices.Kept(voice), DubVoices.OfPerson(voice)));

    [Theory]
    [InlineData(120, "male")]
    [InlineData(210, "female")]
    [InlineData(null, "female")]
    public void The_pitch_tells_a_man_from_a_woman(int? pitch, string voice) => Assert.Equal(voice, DubVoices.OfPitch(pitch));
}
