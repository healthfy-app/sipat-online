using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Domain.UnitTests.Learning.Games;

/// <summary>What a game needs to be kept, and the name of its copy.</summary>
public sealed class GameRulesTests
{
    private static readonly GameQuestion Question = new("Qual capacete?", ["Azul", "Amarelo"], 1);

    [Fact]
    public void A_game_is_kept_with_its_kind_and_its_texts_trimmed()
    {
        var kept = GameRules.Clean(new GameDefinition(" Capacetes ", GamificationGameType.Quiz, [Question with { Text = " Qual capacete? " }], null)).Value;

        Assert.Equal(("Capacetes", GamificationGameType.Quiz, "Qual capacete?"), (kept.Title, kept.GameType, Assert.Single(kept.Questions).Text));
    }

    [Fact]
    public void The_kind_is_asked_before_the_name() =>
        Assert.Equal(GameErrors.TypeInvalid, GameRules.Clean(new GameDefinition(" ", null, [Question], null)).Error);

    [Fact]
    public void A_quiz_needs_questions_and_the_other_kinds_their_content()
    {
        Assert.Equal(GameErrors.TitleInvalid, GameRules.Clean(new GameDefinition(" ", GamificationGameType.Quiz, [Question], null)).Error);
        Assert.Equal(GameErrors.QuestionsInvalid, GameRules.Clean(new GameDefinition("Capacetes", GamificationGameType.Quiz, [], null)).Error);
        Assert.Equal(GameErrors.ContentInvalid, GameRules.Clean(new GameDefinition("Capacetes", GamificationGameType.Memory, null, null)).Error);
    }

    [Fact]
    public void A_copy_is_named_after_the_game_and_says_so_however_long_the_name_is()
    {
        Assert.Equal("Capacetes (cópia)", GameRules.CopyTitle("Capacetes"));
        var longest = GameRules.CopyTitle(new string('a', GameLimits.MaximumTitleLength));
        Assert.Equal(GameLimits.MaximumTitleLength, longest.Length);
        Assert.EndsWith("a (cópia)", longest, StringComparison.Ordinal);
    }

    [Fact]
    public void A_game_is_of_who_made_it()
    {
        var author = Guid.NewGuid();
        var game = new GameModule(Guid.NewGuid(), "Capacetes", GamificationGameType.Quiz, [Question], DateTimeOffset.UnixEpoch, CreatedBy: author);

        Assert.True(game.IsBy(author));
        Assert.False(game.IsBy(Guid.NewGuid()));
        Assert.False(game.IsBy(null));
        Assert.False((game with { CreatedBy = null }).IsBy(null));
    }
}
