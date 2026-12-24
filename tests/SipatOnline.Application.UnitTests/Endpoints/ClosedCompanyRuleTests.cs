using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using SipatOnline.BuildingBlocks.Endpoints;

namespace SipatOnline.Application.UnitTests.Endpoints;

/// <summary>
/// Who still gets through the door of a closed company, by what the route says of itself (the operation never reaches the
/// rule). Which route says what is in the route contract, and ClosedCompanyTests knocks on every one of them.
/// </summary>
public sealed class ClosedCompanyRuleTests
{
    public enum Who { Visitor, Collaborator, Administrator }

    [Theory]
    [InlineData(Who.Visitor)]
    [InlineData(Who.Collaborator)]
    [InlineData(Who.Administrator)]
    public void The_pages_outside_the_api_always_load(Who who)
    {
        Assert.True(Lets(who, "GET", path: "/"));
        Assert.True(Lets(who, "GET", path: "/learning"));
        Assert.True(Lets(who, "POST", path: "/assets/x.js"));
        Assert.True(Lets(who, "GET", StillAnswers.NoOne, path: "/apis"));
    }

    [Theory]
    [InlineData(Who.Visitor, "GET", true)]
    [InlineData(Who.Visitor, "POST", true)]
    [InlineData(Who.Collaborator, "GET", false)]
    [InlineData(Who.Collaborator, "PUT", false)]
    [InlineData(Who.Administrator, "GET", true)]
    [InlineData(Who.Administrator, "HEAD", true)]
    [InlineData(Who.Administrator, "OPTIONS", true)]
    [InlineData(Who.Administrator, "POST", false)]
    [InlineData(Who.Administrator, "PUT", false)]
    [InlineData(Who.Administrator, "PATCH", false)]
    [InlineData(Who.Administrator, "DELETE", false)]
    public void A_route_that_says_nothing_only_lets_an_administrator_read_and_a_visitor_be_refused_by_it(Who who, string method, bool passes)
    {
        Assert.Equal(passes, Lets(who, method));
        Assert.Equal(passes, Lets(who, method, path: "/API/admin/users/"));
    }

    [Theory]
    [InlineData(StillAnswers.Everyone, true, true, true)]
    [InlineData(StillAnswers.Collaborators, true, true, false)]
    [InlineData(StillAnswers.Administrators, true, false, true)]
    [InlineData(StillAnswers.NoOne, true, false, false)]
    public void A_route_says_who_it_still_answers(StillAnswers still, bool visitor, bool collaborator, bool administrator)
    {
        foreach (var method in new[] { "GET", "POST" })
        {
            // who is not signed in gets the refusal of the route itself, a 401
            Assert.Equal(visitor, Lets(Who.Visitor, method, still));
            Assert.Equal(collaborator, Lets(Who.Collaborator, method, still));
            Assert.Equal(administrator, Lets(Who.Administrator, method, still));
        }
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData(StillAnswers.Everyone, true)]
    [InlineData(StillAnswers.NoOne, false)]
    public void An_open_route_closes_to_a_visitor_only_when_it_closes_with_the_company(StillAnswers? still, bool passes) =>
        Assert.Equal(passes, Lets(Who.Visitor, "POST", still, open: true));

    [Fact]
    public void An_address_no_route_answers_follows_the_same_rule()
    {
        Assert.False(ClosedCompany.Lets(Request(Who.Collaborator, "GET", "/api/nada"), administrator: false));
        Assert.True(ClosedCompany.Lets(Request(Who.Administrator, "GET", "/api/nada"), administrator: true));
        Assert.False(ClosedCompany.Lets(Request(Who.Administrator, "POST", "/api/nada"), administrator: true));
    }

    [Fact]
    public void The_refusal_says_the_code_the_date_and_the_company()
    {
        var refusal = Assert.IsType<ProblemHttpResult>(ClosedCompany.Refused(new DateOnly(2027, 1, 15), "Empresa Aurora"));

        Assert.Equal(403, refusal.StatusCode);
        Assert.Equal("sipat.company_closed", refusal.ProblemDetails.Title);
        Assert.Equal("A SIPAT da Empresa Aurora terminou em 15/01/2027.", refusal.ProblemDetails.Detail);
        Assert.Equal("sipat.company_closed", refusal.ProblemDetails.Extensions["code"]);
        Assert.Equal("2027-01-15", refusal.ProblemDetails.Extensions["accessUntil"]);
        Assert.Equal("Empresa Aurora", refusal.ProblemDetails.Extensions["company"]);
    }

    [Theory]
    [InlineData("GET", false)]
    [InlineData("HEAD", false)]
    [InlineData("OPTIONS", false)]
    [InlineData("TRACE", false)]
    [InlineData("POST", true)]
    [InlineData("PUT", true)]
    [InlineData("PATCH", true)]
    [InlineData("DELETE", true)]
    public void A_write_is_every_method_but_the_reads(string method, bool write) => Assert.Equal(write, HttpWrites.IsWrite(method));

    private static bool Lets(Who who, string method, StillAnswers? still = null, bool open = false, string path = "/api/admin/users")
    {
        var context = Request(who, method, path);
        List<object> says = [];
        if (still is { } answers) says.Add(new AnswersWhenClosed(answers));
        if (open) says.Add(new AllowAnonymousAttribute());
        context.SetEndpoint(new Endpoint(null, new EndpointMetadataCollection(says), "route"));
        return ClosedCompany.Lets(context, administrator: who == Who.Administrator);
    }

    private static DefaultHttpContext Request(Who who, string method, string path)
    {
        var context = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(authenticationType: who == Who.Visitor ? null : "cookie")) };
        (context.Request.Method, context.Request.Path) = (method, path);
        return context;
    }
}
