using System.Text.Json;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Distribution;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Tests.Learning;

namespace SipatOnline.Domain.UnitTests.Learning.Distribution;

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

    [Fact]
    public void Its_questions_and_cards_say_no_number_while_each_is_in_the_place_it_was_made_in()
    {
        var content = new LearningContentSnapshot(true,
            [
                new GameModule(DayScene.Quiz, "Capacetes", GamificationGameType.Quiz, [new GameQuestion("Qual?", ["Azul", "Verde"], 1)], DateTimeOffset.UnixEpoch),
                new GameModule(DayScene.Quiz, "Cartas", GamificationGameType.SafeOrRisky, [], DateTimeOffset.UnixEpoch,
                    new GameContent(null, null, null, null, Cards: [new GameCard("Piso molhado", false)])),
            ], [], []);

        const string made = "\"createdAt\":\"1970-01-01T00:00:00+00:00\"";
        const string rest = "\"tenantId\":null,\"countsForRanking\":false,\"difficulty\":1,\"createdBy\":null,\"isReady\":true";
        Assert.Equal(
            $"{{\"gamificationEnabled\":true,\"modules\":[" +
            $"{{\"id\":\"{DayScene.Quiz}\",\"title\":\"Capacetes\",\"gameType\":0,\"questions\":[{{\"text\":\"Qual?\",\"options\":[\"Azul\",\"Verde\"],\"correctIndex\":1}}],{made},\"content\":null,{rest}}}," +
            $"{{\"id\":\"{DayScene.Quiz}\",\"title\":\"Cartas\",\"gameType\":6,\"questions\":[],{made}," +
            "\"content\":{\"imageUrl\":null,\"items\":null,\"pairs\":null,\"risks\":null,\"columns\":2,\"cards\":[{\"text\":\"Piso molhado\",\"safe\":false,\"explanation\":null}]}," +
            $"{rest}}}],\"placements\":[],\"videos\":[]}}",
            JsonSerializer.Serialize(content, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
    }
}
