using SipatOnline.Engagement.Domain.Text;

namespace SipatOnline.Application.UnitTests.Engagement;

public sealed class WordFilterTests
{
    [Theory]
    [InlineData("corno", "Você é C0RNO!", true)]
    [InlineData("corno", "seus cornos", true)]
    [InlineData("corno", "c.o.r.n.o", true)]
    [InlineData("corno", "a cor no cartaz", false)]
    [InlineData("anta", "a manta azul", false)]
    [InlineData("filho da mãe", "Esse FILHOOO  da mae sumiu", true)]
    [InlineData("filho da mãe", "filhodamae", true)]
    [InlineData("filho da mãe", "o filho veio da casa da mãe", false)]
    [InlineData("filho da mãe", "o filho da", false)]
    public void A_phrase_blocks_by_its_words_in_a_row_and_loose_words_never_make_one(string blocked, string text, bool found) =>
        Assert.Equal(found, WordFilter.Find(text, [WordFilter.Key(blocked)]) is not null);
}
