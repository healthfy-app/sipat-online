using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Domain.UnitTests;

/// <summary>Names in order and looked for in Portuguese, whatever culture the server runs with.</summary>
public sealed class PortugueseTests
{
    [Fact]
    public void An_accent_or_a_small_letter_sends_nobody_to_the_end_of_the_list() =>
        Assert.Equal(["Álvaro", "ana", "Ângela", "Zélia"], new[] { "Zélia", "Ângela", "ana", "Álvaro" }.Order(Portuguese.ByName));

    [Theory]
    [InlineData("joao")]
    [InlineData("CONCEICAO")]
    [InlineData("ção")]
    public void A_name_is_found_with_or_without_accents(string search) => Assert.True(Portuguese.Finds("João da Conceição", search));

    [Fact]
    public void Another_name_is_not_found() => Assert.False(Portuguese.Finds("João da Conceição", "Joana"));
}
