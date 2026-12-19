using Microsoft.AspNetCore.Http.HttpResults;
using SipatOnline.BuildingBlocks.Endpoints;

namespace SipatOnline.Application.UnitTests.Endpoints;

/// <summary>Who still gets through the door of a closed company, by the request alone (the operation never reaches the rule).</summary>
public sealed class ClosedCompanyRuleTests
{
    public enum Who { Visitor, Collaborator, Administrator }

    private static bool Lets(Who who, string method, string path) =>
        ClosedCompany.Lets(method, path, signedIn: who != Who.Visitor, administrator: who == Who.Administrator);

    [Theory]
    [InlineData(Who.Visitor)]
    [InlineData(Who.Collaborator)]
    [InlineData(Who.Administrator)]
    public void The_pages_outside_the_api_always_load(Who who)
    {
        Assert.True(Lets(who, "GET", "/"));
        Assert.True(Lets(who, "GET", "/learning"));
        Assert.True(Lets(who, "POST", "/assets/x.js"));
    }

    [Theory]
    [InlineData(Who.Visitor, "GET", "/api/tenant/branding")]
    [InlineData(Who.Collaborator, "GET", "/api/tenant/branding")]
    [InlineData(Who.Administrator, "GET", "/api/tenant/branding")]
    [InlineData(Who.Collaborator, "GET", "/api/tenant/logo/aurora")]
    [InlineData(Who.Collaborator, "GET", "/api/tenant/banner/aurora")]
    [InlineData(Who.Collaborator, "POST", "/api/client-errors")]
    [InlineData(Who.Collaborator, "POST", "/api/client-vitals")]
    [InlineData(Who.Administrator, "POST", "/api/client-errors")]
    [InlineData(Who.Administrator, "POST", "/api/client-vitals")]
    public void The_look_of_the_login_and_the_page_reports_answer_anyone(Who who, string method, string path) =>
        Assert.True(Lets(who, method, path));

    [Theory]
    [InlineData("PUT", "/api/tenant/branding")]
    [InlineData("GET", "/api/tenant/logo")]
    [InlineData("GET", "/api/tenant/logo/aurora/extra")]
    [InlineData("GET", "/api/client-errors")]
    public void Only_those_addresses_answer_a_collaborator(string method, string path) => Assert.False(Lets(Who.Collaborator, method, path));

    [Theory]
    [InlineData("GET", "/api/signup/available")]
    [InlineData("POST", "/api/signup/open")]
    [InlineData("POST", "/api/signup/register")]
    [InlineData("post", "/API/Signup/Register/")]
    public void A_visitor_can_no_longer_sign_up(string method, string path) => Assert.False(Lets(Who.Visitor, method, path));

    [Theory]
    [InlineData("POST", "/api/identity/login")]
    [InlineData("GET", "/api/identity/antiforgery")]
    [InlineData("GET", "/api/tenant/branding")]
    [InlineData("POST", "/api/signup/status")]
    public void A_visitor_reaches_the_login(string method, string path) => Assert.True(Lets(Who.Visitor, method, path));

    [Theory]
    [InlineData("GET", "/api/identity/session")]
    [InlineData("POST", "/api/identity/logout")]
    [InlineData("GET", "/api/identity/antiforgery")]
    [InlineData("GET", "/api/learning/certificates")]
    [InlineData("GET", "/api/learning/certificates/1/pdf")]
    [InlineData("POST", "/api/learning/sipats/1/certificate")]
    public void A_collaborator_comes_in_for_their_certificates_and_leaves(string method, string path) => Assert.True(Lets(Who.Collaborator, method, path));

    [Theory]
    [InlineData("GET", "/api/learning/home")]
    [InlineData("GET", "/api/learning/tracks")]
    [InlineData("GET", "/api/learning/ranking")]
    [InlineData("GET", "/api/admin/learning/certificates")]
    [InlineData("GET", "/api/admin/learning/certificates/zip")]
    [InlineData("DELETE", "/api/learning/certificates/1/pdf")]
    [InlineData("PUT", "/api/learning/tracks/1/lessons/2/position")]
    [InlineData("POST", "/api/chat/messages")]
    [InlineData("GET", "/api/admin/capabilities")]
    [InlineData("GET", "/api/profile")]
    public void A_collaborator_or_coordinator_is_refused_the_rest(string method, string path) =>
        Assert.False(Lets(Who.Collaborator, method, path));

    [Theory]
    [InlineData("GET", "/api/identity/session")]
    [InlineData("GET", "/api/admin/capabilities")]
    [InlineData("GET", "/api/admin/learning/participation")]
    [InlineData("GET", "/api/admin/learning/tracks")]
    [InlineData("GET", "/api/admin/learning/certificates/zip")]
    [InlineData("GET", "/api/learning/certificates/1/pdf")]
    [InlineData("GET", "/api/learning/ranking")]
    [InlineData("HEAD", "/api/admin/users")]
    [InlineData("OPTIONS", "/api/admin/sipats")]
    public void An_administrator_reads_the_panel(string method, string path) => Assert.True(Lets(Who.Administrator, method, path));

    [Theory]
    [InlineData("GET", "/api/learning/tracks")]
    [InlineData("GET", "/api/learning/tracks/1")]
    [InlineData("GET", "/api/learning/home")]
    [InlineData("GET", "/api/learning/lessons/1/media")]
    [InlineData("POST", "/api/learning/tracks/1/lessons/2/playback")]
    public void The_participant_side_of_an_administrator_closes(string method, string path) =>
        Assert.False(Lets(Who.Administrator, method, path));

    [Theory]
    [InlineData("POST", "/api/admin/sipats")]
    [InlineData("PUT", "/api/admin/sipats/1/plan")]
    [InlineData("DELETE", "/api/admin/users/1")]
    [InlineData("PATCH", "/api/admin/users/1")]
    [InlineData("POST", "/api/signup/register")]
    [InlineData("PUT", "/api/profile/picture")]
    [InlineData("POST", "/api/chat/messages/1/remove")]
    [InlineData("POST", "/api/chat/messages/1/report")]
    [InlineData("PUT", "/api/chat/messages")]
    [InlineData("POST", "/api/admin/help/requests/12/messages")]
    [InlineData("POST", "/api/admin/help/support/12")]
    [InlineData("POST", "/api/admin/help/support//messages")]
    [InlineData("POST", "/api/help/requests")]
    public void An_administrator_writes_nothing(string method, string path) => Assert.False(Lets(Who.Administrator, method, path));

    [Theory]
    [InlineData("POST", "/api/identity/logout")]
    [InlineData("POST", "/api/chat/messages")]
    [InlineData("POST", "/api/chat/read")]
    [InlineData("POST", "/api/chat/accept")]
    [InlineData("POST", "/api/admin/renewals")]
    [InlineData("post", "/API/Chat/Messages/")]
    [InlineData("POST", "/api/admin/help/support")]
    [InlineData("POST", "/api/admin/help/support/12/messages")]
    [InlineData("POST", "/api/admin/help/support/12/read")]
    [InlineData("POST", "/api/admin/help/support/12/close")]
    public void An_administrator_still_leaves_talks_and_renews(string method, string path) =>
        Assert.True(Lets(Who.Administrator, method, path));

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
}
