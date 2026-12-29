using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Domain.UnitTests.Learning.Games;

/// <summary>What a game needs to be kept, and the name of its copy.</summary>
public sealed class GameRulesTests
{
    private static readonly GameQuestion Question = new("Qual capacete?", ["Azul", "Amarelo"], 1);
    private static readonly GameContent Content = new(null, ["Use o [capacete]", "Avise o [líder]"], [new("Óculos", "Protege os olhos"), new("Cinto", "Segura a queda")], null,
        Cards: [new("Correr na escada", false), new("Isolar o piso molhado", true), new("Pular o bloqueio", false)],
        Groups: [new("Mãos", ["Luva", "Creme"]), new("Pés", ["Botina"])]);

    private static bool IsKept(GamificationGameType kind, GameContent content) => GameRules.Clean(new GameDefinition("Jogo", kind, null, content)).IsSuccess;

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

    [Theory]
    [InlineData(GamificationGameType.Sorting)]
    [InlineData(GamificationGameType.FillGap)]
    [InlineData(GamificationGameType.WordSearch)]
    [InlineData(GamificationGameType.SecretWord)]
    [InlineData(GamificationGameType.RiskCut)]
    public void A_game_made_of_the_content_of_a_training_is_kept(GamificationGameType kind) => Assert.True(IsKept(kind, Content));

    [Fact]
    public void A_sentence_has_one_word_missing_and_not_the_same_in_all_of_them()
    {
        foreach (var sentence in new[] { "Use o capacete", "Use [] na obra", "[Capacete]", "Use [capacete] e [luva]", "Use ]capacete[" })
            Assert.False(IsKept(GamificationGameType.FillGap, Content with { Items = [sentence, "Avise o [líder]"] }), sentence);
        Assert.False(IsKept(GamificationGameType.FillGap, Content with { Items = ["Use o [capacete]", "Guarde o [Capacete]"] }));
    }

    [Fact]
    public void A_word_fits_on_the_board_and_is_not_written_twice()
    {
        foreach (var word in new[] { "NR 35", "Eletricidade estática", "ÓCULOS" })
            Assert.False(IsKept(GamificationGameType.WordSearch, Content with { Pairs = [new("Óculos", "Protege os olhos"), new(word, "Outra dica")] }), word);
    }

    [Fact]
    public void A_pair_of_the_memory_game_may_show_a_picture_of_ours_or_of_the_internet()
    {
        GameContent With(string picture) => Content with { Pairs = [new("Óculos", "Protege os olhos", picture), new("Cinto", "Segura a queda")] };

        Assert.True(IsKept(GamificationGameType.Memory, With("/api/game-images/3f0c4a52-93f4-4a4b-8f0c-6f2f8f7a1b11")));
        Assert.True(IsKept(GamificationGameType.Memory, With("https://exemplo.com.br/oculos.jpg")));
        foreach (var picture in new[] { "", "oculos.jpg", "//exemplo.com.br/oculos.jpg", "http://exemplo.com.br/oculos.jpg", "javascript:alert(1)" })
            Assert.False(IsKept(GamificationGameType.Memory, With(picture)), picture);
    }

    [Fact]
    public void A_card_to_sort_belongs_to_one_group_only()
    {
        Assert.False(IsKept(GamificationGameType.Sorting, Content with { Groups = [new("Mãos", ["Luva", "Creme"]), new("Pés", ["luva "])] }));
        Assert.False(IsKept(GamificationGameType.Sorting, Content with { Groups = [new("Mãos", ["Luva", "Creme"]), new("mãos", ["Botina"])] }));
        Assert.False(IsKept(GamificationGameType.Sorting, Content with { Groups = [new("Mãos", ["Luva", "Creme", "Dedeira"]), new("Pés", [])] }));
    }

    [Fact]
    public void To_cut_the_risks_there_is_something_safe_to_let_go() =>
        Assert.False(IsKept(GamificationGameType.RiskCut, Content with { Cards = [.. Content.Cards!.Select(card => card with { Safe = false })] }));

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
