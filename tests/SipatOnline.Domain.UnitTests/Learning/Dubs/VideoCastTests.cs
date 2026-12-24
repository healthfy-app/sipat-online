using SipatOnline.Learning.Domain.Captions;
using SipatOnline.Learning.Domain.Dubs;

namespace SipatOnline.Domain.UnitTests.Learning.Dubs;

/// <summary>The people of a video, each one dubbed in a voice of their own.</summary>
public sealed class VideoCastTests
{
    private static readonly Guid Video = Guid.NewGuid();

    [Fact]
    public void Two_women_get_two_voices_and_whoever_speaks_the_most_gets_the_usual_one()
    {
        var cast = Cast([new(0, 5, 7), new(5, 20, 3)], (7, 220), (3, 205));

        Assert.Equal([new CastMember(1, new DubRole("female", 1)), new CastMember(2, new DubRole("female", 0))], cast.People);
        Assert.Equal([new SpeakingTurn(0, 5, 1), new SpeakingTurn(5, 20, 2)], cast.Turns);
        Assert.Equal((0, 5), (cast.FirstHeard(1), cast.FirstHeard(2)));
    }

    [Fact]
    public void A_man_and_a_woman_each_get_the_usual_voice_of_their_kind() =>
        Assert.Equal(
            [DubRole.First("male"), DubRole.First("female")],
            Cast([new(0, 5, 0), new(5, 20, 1)], (0, 115), (1, 205)).People.Select(person => person.Role));

    [Fact]
    public void Someone_heard_for_a_moment_is_not_one_more_person()
    {
        var cast = Cast([new(0, 9, 0), new(9, 10, 5), new(10, 15, 0)], (0, 205), (5, 110));

        Assert.Equal([new CastMember(1, DubRole.First("female"))], cast.People);
        // what was said there stays with whoever was speaking
        Assert.Equal([DubRole.First("female")], cast.LinesOf([new CaptionCue(9, 10, "Um engano.")]).Select(line => line.Role));
    }

    [Fact]
    public void In_a_very_short_video_whoever_says_the_most_is_who_speaks() =>
        Assert.Equal([new CastMember(1, DubRole.First("male"))], Cast([new(0, 0.5, 0), new(0.5, 1.5, 1)], (1, 110)).People);

    [Fact]
    public void Each_sentence_is_of_one_person_even_when_the_subtitles_go_on_without_a_stop()
    {
        var cast = Cast([new(0, 4, 0), new(4, 8, 1), new(12, 16, 0)], (0, 205), (1, 210));

        var lines = cast.LinesOf(
        [
            new CaptionCue(0, 2, "Lave as mãos"), new CaptionCue(2, 4.2, "antes de começar"), new CaptionCue(4.2, 8, "e use a touca."),
            new CaptionCue(8, 12, "[ninguém]"), new CaptionCue(12, 16, "Sempre.")
        ]);

        Assert.Equal(
            [("Lave as mãos antes de começar", 0), ("e use a touca.", 1), ("[ninguém]", 1), ("Sempre.", 0)],
            lines.Select(line => (line.Sentence.Text, line.Role.Place)));
        Assert.Equal((0, 4.2), (lines[0].Sentence.Start, lines[0].Sentence.End));
    }

    [Fact]
    public void A_person_recast_gets_a_voice_nobody_has_and_the_others_keep_theirs()
    {
        var cast = Cast([new(0, 9, 0), new(9, 15, 1), new(15, 20, 2)], (0, 205), (1, 210), (2, 110));

        Assert.True(cast.Recast(2, "male"));

        Assert.Equal([new DubRole("female", 0), new DubRole("male", 1), new DubRole("male", 0)], cast.People.Select(person => person.Role));
        Assert.True(cast.Recast(2, "female"));
        Assert.Equal(new DubRole("female", 1), cast.People[1].Role);
        // the voice there was: nothing changes
        Assert.True(cast.Recast(1, "female"));
        Assert.Equal(new DubRole("female", 0), cast.People[0].Role);
        Assert.False(cast.Recast(4, "male"));
    }

    private static VideoCast Cast(SpeakingTurn[] turns, params (int Person, double Pitch)[] pitches) =>
        VideoCast.Of(Video, new HeardPeople(turns, pitches.ToDictionary(voice => voice.Person, voice => voice.Pitch)));
}
