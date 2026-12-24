using System.Net;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Identity;

/// <summary>Who may touch whose account in a company: nobody acts on an account of their own level or above.</summary>
public sealed class CompanyLevelsApiTests
{
    [DockerFact]
    public async Task An_administrator_does_not_take_the_access_of_another_and_corrects_their_record()
    {
        await using var company = await LevelsScenario.StartAsync();

        Assert.Equal(HttpStatusCode.Forbidden, await company.StatusOf(company.Admin, HttpMethod.Put, $"/api/admin/users/{company.OtherAdminId}/status", new { isActive = false }));
        Assert.Equal(HttpStatusCode.Forbidden, await company.StatusOf(company.Admin, HttpMethod.Put, $"/api/admin/users/{company.OtherAdminId}/password", new { newPassword = "OutraSenha123" }));
        Assert.Equal(HttpStatusCode.Forbidden, await company.StatusOf(company.Admin, HttpMethod.Put, $"/api/admin/users/{company.OtherAdminId}/login", new { loginIdentifier = "outro-login" }));
        // the record of another one is theirs to correct
        Assert.Equal(HttpStatusCode.OK, await company.StatusOf(company.Admin, HttpMethod.Put, $"/api/admin/users/{company.OtherAdminId}/display-name", new { displayName = "Bruno Lima Neto" }));
        // not their own access, which would lock them out; their own name is
        Assert.Equal(HttpStatusCode.Conflict, await company.StatusOf(company.Admin, HttpMethod.Put, $"/api/admin/users/{company.AdminId}/status", new { isActive = false }));
        Assert.Equal(HttpStatusCode.OK, await company.StatusOf(company.Admin, HttpMethod.Put, $"/api/admin/users/{company.AdminId}/display-name", new { displayName = "Ana Souza" }));
        // a collaborator's is theirs to change
        Assert.Equal(HttpStatusCode.OK, await company.StatusOf(company.Admin, HttpMethod.Put, $"/api/admin/users/{company.PersonId}/status", new { isActive = false }));

        var other = await company.AccountAsync(company.OtherAdminId);
        Assert.True(other.IsActive);
        Assert.Equal("Bruno Lima Neto", other.DisplayName);
        Assert.True((await company.AccountAsync(company.AdminId)).IsActive);
        Assert.False((await company.AccountAsync(company.PersonId)).IsActive);
    }

    [DockerFact]
    public async Task The_operation_never_leaves_a_company_without_an_active_administrator()
    {
        await using var company = await LevelsScenario.StartAsync();

        // both at the same time: one of them stays
        var answers = await Task.WhenAll(
            company.StatusOf(company.Operator, HttpMethod.Put, $"/api/admin/users/{company.AdminId}/status", new { isActive = false }),
            company.StatusOf(company.Operator, HttpMethod.Put, $"/api/admin/users/{company.OtherAdminId}/status", new { isActive = false }));
        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.Conflict], answers.Order());

        var left = (await company.AccountAsync(company.AdminId)).IsActive ? company.AdminId : company.OtherAdminId;
        var gone = left == company.AdminId ? company.OtherAdminId : company.AdminId;
        Assert.Equal(HttpStatusCode.Conflict, await company.StatusOf(company.Operator, HttpMethod.Put, $"/api/admin/users/{left}/status", new { isActive = false }));
        Assert.True((await company.AccountAsync(left)).IsActive);

        // nor by any other of the ways an administrator leaves
        Assert.Equal(HttpStatusCode.Conflict, await company.StatusOf(company.Operator, HttpMethod.Post, "/api/admin/users/delete", new { userIds = new[] { left } }));
        Assert.Equal(HttpStatusCode.Conflict, await company.StatusOf(company.Operator, HttpMethod.Delete, $"/api/admin/users/{left}/administrator", new { }));
        Assert.Equal(HttpStatusCode.Conflict, await company.StatusOf(company.Operator, HttpMethod.Put, $"/api/platform/companies/{company.CompanyId}/employees/status", new { userIds = new[] { left }, isActive = false }, inside: false));
        Assert.True((await company.AccountAsync(left)).IsActive);

        // the one taken out can come back, and then the other may go
        Assert.Equal(HttpStatusCode.OK, await company.StatusOf(company.Operator, HttpMethod.Put, $"/api/admin/users/{gone}/status", new { isActive = true }));
        Assert.Equal(HttpStatusCode.OK, await company.StatusOf(company.Operator, HttpMethod.Put, $"/api/admin/users/{left}/status", new { isActive = false }));
    }
}
