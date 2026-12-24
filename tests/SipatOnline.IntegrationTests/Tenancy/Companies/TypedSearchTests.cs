using System.Text.RegularExpressions;
using SipatOnline.Tenancy.Infrastructure.Persistence;

namespace SipatOnline.IntegrationTests.Tenancy.Companies;

/// <summary>What the operation types in a search box and what the database is told to look for. The same expression is read here and there.</summary>
public sealed class TypedSearchTests
{
    [Theory]
    [InlineData("aurora", "Aurora Móveis")]
    [InlineData("moveis", "Aurora Móveis")]
    [InlineData("MÓVEIS", "aurora moveis")]
    [InlineData("construcao", "CONSTRUÇÃO & CIA")]
    [InlineData("a.b", "Loja A.B")]
    [InlineData(" (sul) ", "Boreal (Sul)")]
    [InlineData("ana_s@example.com", "ana_s@example.com")]
    public void The_words_are_found_with_accents_or_without_them_and_in_any_case(string typed, string text) =>
        Assert.Matches(new Regex(TypedSearch.Of(typed)!.Words, RegexOptions.IgnoreCase), text);

    [Theory]
    [InlineData("a.b", "Loja AxB")]
    [InlineData(".*", "Aurora")]
    [InlineData("[a-z]", "Aurora")]
    public void Nothing_typed_is_a_command(string typed, string text) =>
        Assert.DoesNotMatch(new Regex(TypedSearch.Of(typed)!.Words, RegexOptions.IgnoreCase), text);

    [Theory]
    [InlineData("98.765.432/0001-98", "98765432000198", null)]
    [InlineData("(11) 99999-0000", "11999990000", null)]
    [InlineData("20261212-7F3A9C01", null, "7f3a9c01")]
    [InlineData("7F3A", null, "7f3a")]
    [InlineData("12345678", "12345678", "12345678")]
    [InlineData("Aurora", null, null)]
    [InlineData("...", null, null)]
    public void A_number_is_found_by_its_digits_and_an_order_by_the_end_of_its_number(string typed, string? digits, string? end) =>
        Assert.Equal((digits, end), (TypedSearch.Of(typed)!.Digits, TypedSearch.Of(typed)!.OrderEnd));

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public void With_nothing_typed_nothing_is_looked_for(string? typed) => Assert.Null(TypedSearch.Of(typed));
}
