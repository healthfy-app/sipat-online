using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Domain.UnitTests.BuildingBlocks;

/// <summary>A text cut to fit is still text.</summary>
public sealed class FittingTextTests
{
    [Theory]
    [InlineData("Capacete", 20, "Capacete")]
    [InlineData("Capacete", 8, "Capacete")]
    [InlineData("Capacete", 4, "Capa")]
    [InlineData("Capacete", 0, "")]
    // the emoji takes two places: with room for one of them, it stays out whole
    [InlineData("Oba 😀 !", 5, "Oba ")]
    [InlineData("Oba 😀 !", 6, "Oba 😀")]
    public void What_does_not_fit_is_left_out_without_splitting_a_character(string text, int length, string kept) => Assert.Equal(kept, text.UpTo(length));
}
