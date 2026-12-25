using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Domain.UnitTests.Learning.Games;

/// <summary>The answers of a game are kept by the number of their question: what changes in the game must not give them to another.</summary>
public sealed class QuestionNumbersTests
{
    private static readonly GameQuestion Helmet = new("Quando usar o capacete?", ["Sempre", "Nunca"], 0);
    private static readonly GameQuestion Boot = new("Quando usar a bota?", ["Na obra", "Em casa"], 0);
    private static readonly GameQuestion Glove = new("Quando usar a luva?", ["No corte", "No almoço"], 0);

    private static readonly GameModule Kept = Game(Helmet, Boot).AsNew();

    [Fact]
    public void A_question_that_changes_place_takes_its_number_with_it()
    {
        var numbered = Kept.Numbered();
        var after = (Kept with { Questions = [Glove, numbered.Questions[1], numbered.Questions[0]] }).After(Kept);
        Assert.Equal([(50, "Quando usar a luva?"), (1, "Quando usar a bota?"), (0, "Quando usar o capacete?")], after.Asks().Select(asked => (asked.Number, asked.Text)));
        Assert.Equal(51, after.NextNumber);
        // in the place it was made in, nothing is written: the days already delivered are the same
        Assert.Equal([50, null, 0], after.Questions.Select(question => question.Number));
    }

    [Fact]
    public void A_number_left_behind_is_never_given_again()
    {
        var without = (Kept with { Questions = [Helmet with { Number = 0 }] }).After(Kept);
        var after = (without with { Questions = [Helmet with { Number = 0 }, Glove] }).After(without);
        Assert.Equal([0, 50], after.Asks().Select(asked => asked.Number));
        Assert.Equal([0, 50, 51], (after with { Questions = [.. after.Numbered().Questions, Boot] }).After(after).Asks().Select(asked => asked.Number));
    }

    [Fact]
    public void A_question_with_its_words_corrected_is_the_same_and_another_one_in_its_place_is_new()
    {
        int First(GameQuestion question) => (Kept with { Questions = [question with { Number = 0 }, Boot with { Number = 1 }] }).After(Kept).Asks()[0].Number;
        Assert.Equal(0, First(Helmet with { Text = "Quando usar o Capacéte" }));
        Assert.Equal(0, First(Helmet with { Options = ["Sempre", "Nunca", "Só na chuva"] }));
        Assert.Equal(50, First(Glove));
        Assert.Equal(50, First(Helmet with { CorrectIndex = 1 }));
        Assert.Equal(50, First(Helmet with { Options = ["Nunca", "Sempre"] }));
    }

    [Fact]
    public void A_page_from_before_the_numbers_keeps_the_ones_of_the_questions_it_repeats()
    {
        var after = (Kept with { Questions = [Boot, Helmet, Glove] }).After(Kept);
        Assert.Equal([1, 0, 50], after.Asks().Select(asked => asked.Number));
    }

    [Fact]
    public void Two_questions_never_have_the_same_number()
    {
        var after = (Kept with { Questions = [Helmet with { Number = 0 }, Helmet with { Number = 0 }] }).After(Kept);
        Assert.Equal([0, 50], after.Asks().Select(asked => asked.Number));
    }

    [Fact]
    public void The_cards_have_numbers_as_the_questions_do_and_a_copy_starts_over()
    {
        GameCard wet = new("Piso molhado", false), gloves = new("Luvas postas", true);
        var cards = new GameModule(Guid.NewGuid(), "Cartas", GamificationGameType.SafeOrRisky, [], DateTimeOffset.UnixEpoch, Content(wet, gloves)).AsNew();
        var after = (cards with { Content = Content(gloves with { Number = 1 }, wet with { Number = 0 }) }).After(cards);
        Assert.Equal([1, 0], after.Asks().Select(asked => asked.Number));
        Assert.Equal([(int?)null, null], after.AsNew().Content!.Cards!.Select(card => card.Number));
    }

    [Theory]
    [InlineData("Pode andar a 2 metros?", "Pode andar a 3 metros?", false)]
    [InlineData("Sim", "Fim", false)]
    [InlineData("É legal", "É ilegal", false)]
    [InlineData("Usar o capacte sempre", "Usar o capacete sempre", true)]
    [InlineData("porta-voz", "portavoz", true)]
    [InlineData("?", "!", false)]
    public void A_correction_is_not_another_text(string before, string now, bool same)
    {
        var asked = Game(new GameQuestion(before, ["Certo", "Errado"], 0)).AsNew();
        var after = (asked with { Questions = [new GameQuestion(now, ["Certo", "Errado"], 0, 0)] }).After(asked);
        Assert.Equal(same ? 0 : 50, after.Asks()[0].Number);
    }

    private static GameModule Game(params GameQuestion[] questions) => new(Guid.NewGuid(), "EPIs", GamificationGameType.Quiz, questions, DateTimeOffset.UnixEpoch);

    private static GameContent Content(params GameCard[] cards) => new(null, null, null, null, Cards: cards);
}
