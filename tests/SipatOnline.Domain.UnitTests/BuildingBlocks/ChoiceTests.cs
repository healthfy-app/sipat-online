using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Domain.Plans;

namespace SipatOnline.Domain.UnitTests.BuildingBlocks;

/// <summary>A word of a request is one of the choices only by its name.</summary>
public sealed class ChoiceTests
{
    [Theory]
    [InlineData("Ouro", CompanyPlan.Ouro)]
    [InlineData(" ouro ", CompanyPlan.Ouro)]
    [InlineData("Platina", null)]
    // .NET alone takes each of these for a plan
    [InlineData("2", null)]
    [InlineData("99", null)]
    [InlineData("Bronze,Ouro", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void A_choice_is_its_name_whatever_the_case(string? word, CompanyPlan? choice) => Assert.Equal(choice, Choice.Of<CompanyPlan>(word));
}
