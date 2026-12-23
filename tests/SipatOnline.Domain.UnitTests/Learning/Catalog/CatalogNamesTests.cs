using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Domain.UnitTests.Learning.Catalog;

/// <summary>The names the operation gives in the catalog, as they are kept.</summary>
public sealed class CatalogNamesTests
{
    [Theory]
    [InlineData("  Trabalho   em  altura ", "Trabalho em altura")]
    [InlineData("   ", "")]
    [InlineData(null, "")]
    public void An_assunto_keeps_its_words_with_one_space_between(string? written, string kept) => Assert.Equal(kept, SubjectName.Of(written));

    [Theory]
    [InlineData(" Postura ", "Postura")]
    [InlineData("  ", null)]
    [InlineData(null, null)]
    public void A_category_has_a_name(string? written, string? kept) => Assert.Equal(kept, CategoryName.Of(written));

    [Fact]
    public void A_category_name_is_cut_where_it_no_longer_fits() =>
        Assert.Equal(new string('c', CategoryName.MaximumLength), CategoryName.Of(new string('c', CategoryName.MaximumLength + 1)));

    [Fact]
    public void A_training_name_has_from_1_to_200_letters()
    {
        Assert.Equal("Altura", CourseTitle.Of(" Altura "));
        Assert.Equal(CourseTitle.MaximumLength, CourseTitle.Of(new string('a', CourseTitle.MaximumLength))!.Length);
        Assert.Null(CourseTitle.Of(new string('a', CourseTitle.MaximumLength + 1)));
        Assert.Null(CourseTitle.Of("  "));
        Assert.Null(CourseTitle.Of(null));
    }

    [Fact]
    public void The_name_of_a_copy_says_so_and_still_fits()
    {
        Assert.Equal("Altura (cópia)", CourseTitle.OfCopy("Altura"));
        var longest = CourseTitle.OfCopy(new string('a', CourseTitle.MaximumLength));
        Assert.Equal(CourseTitle.MaximumLength, longest.Length);
        Assert.EndsWith("a (cópia)", longest, StringComparison.Ordinal);
    }

    [Fact]
    public void A_description_may_be_missing_and_has_a_limit()
    {
        Assert.Null(CourseDescription.Of("  "));
        Assert.Equal("Dois dias.", CourseDescription.Of(" Dois dias. "));
        Assert.True(CourseDescription.Fits(null));
        Assert.True(CourseDescription.Fits(new string('a', CourseDescription.MaximumLength)));
        Assert.False(CourseDescription.Fits(new string('a', CourseDescription.MaximumLength + 1)));
    }
}
