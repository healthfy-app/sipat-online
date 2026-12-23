using System.Text.Json;
using SipatOnline.Learning.Application.Distribution;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Application.UnitTests.Learning.Distribution;

/// <summary>
/// What is frozen with a day is compared, word for word, with what would be frozen now: another field in it would make every
/// day already delivered look changed.
/// </summary>
public sealed class SnapshotTextTests
{
    [Fact]
    public void A_game_of_a_delivered_day_is_written_as_it_always_was()
    {
        var content = DayScene.Content([], new CourseModulePlacement(DayScene.Quiz, 1, Guid.NewGuid())).Content;

        Assert.Equal(
            $$"""{"gamificationEnabled":true,"modules":[],"placements":[{"moduleId":"{{DayScene.Quiz}}","afterVideoCount":1}],"videos":[]}""",
            JsonSerializer.Serialize(content, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
    }
}
