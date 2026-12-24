using System.Text.RegularExpressions;
using SipatOnline.ArchitectureTests.Scoreboard;
using SipatOnline.Engagement.Domain.Help;

namespace SipatOnline.ArchitectureTests;

/// <summary>Who answers a request for help reads where it came from, so every page of the portal of a company has a name there.</summary>
public sealed partial class HelpPlacesTests
{
    /// <summary>The addresses that only lead to another page, and where to.</summary>
    private static readonly string[] OnlyLead = ["/admin/sipats", "/admin/sipats/:sipatId", "/admin/chat", "/admin/certificate"];

    [Fact]
    public void Every_page_of_a_company_has_a_name()
    {
        var pages = Address().Matches(RepositoryFiles.Read("src/Web/SipatOnline.Web/src/app/portalPages.tsx")).Select(match => match.Groups[1].Value)
            .Distinct().Except(OnlyLead).ToList();
        var unnamed = pages.Where(page => HelpPlace.Of(Parameter().Replace(page, Guid.NewGuid().ToString())) == HelpPlace.Nowhere).ToList();

        Assert.NotEmpty(pages);
        Assert.True(unnamed.Count == 0, $"Dê um nome em {nameof(HelpPlaceNames)} a: {string.Join(", ", unnamed)}");
    }

    [Fact]
    public void The_page_of_a_training_says_which_one()
    {
        var training = Guid.NewGuid();
        Assert.Equal(training, HelpPlace.Of($"/learning/treinamentos/{training}").Training);
        Assert.Equal("Meus treinamentos", HelpPlace.Of("/learning/treinamentos/semana-da-seguranca").Name);
    }

    [GeneratedRegex("path=\"(/(?:admin|learning|perfil)[^\"]*)\"")]
    private static partial Regex Address();

    [GeneratedRegex(":[A-Za-z]+")]
    private static partial Regex Parameter();
}
