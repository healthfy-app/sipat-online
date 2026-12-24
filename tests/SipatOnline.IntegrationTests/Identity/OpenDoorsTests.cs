using System.Net;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Identity;

/// <summary>
/// What answers to someone who was not let in: whoever found the address of the company, or has a signup link, or waits
/// for someone to approve them. A new address for them is a decision, and it is written down here.
/// </summary>
public sealed class OpenDoorsTests
{
    private static readonly string[] Open =
    [
        // the machine's own pulse
        "ANY /health",
        "GET /health/conversion",
        // the same pulse with the database checked: healthy or not, nothing about the data comes out
        "ANY /health/ready",
        // an error of the page goes in, nothing comes out; a link to a training answers only the name in the company's address
        "POST /api/client-errors",
        // what the content policy would block goes in, sent by the browser itself, nothing comes out
        "POST /api/client-errors/csp",
        // the page's speed on the device goes in as numbers, nothing comes out
        "POST /api/client-vitals",
        // a quote of the public site goes in, with who asked for it; only its number comes out (RAFA-0004)
        "POST /api/site/quote-requests",
        // who asks on the site to be a partner goes in: a portal and its manager are made, both closed until the operation
        // approves; only the new partner's id comes out, and nobody gets in with it
        "POST /api/site/partner-requests",
        // a purchase of the public site: an order goes in, and only its signed ticket opens it again; the gateway's notice
        // carries the secret agreed with it. A card is typed on the gateway's own page and never comes here
        "GET /api/site/payments",
        "POST /api/site/orders",
        "POST /api/site/orders/status",
        "POST /api/site/orders/method",
        "POST /api/site/orders/activate",
        // the boleto of the order as a PDF, for who has its ticket
        "POST /api/site/orders/boleto",
        // the checkout of another SIPAT, for who has the signed ticket of two hours the company's administrator asked for in the
        // panel: only the company's name, its address and the last buyer's CNPJ, name and e-mail come out, to fill it in
        "POST /api/site/orders/renewal",
        // the checkout of a partner's new company, for who has the signed ticket of two hours the partner's manager asked for in
        // the partner's panel: only the partner's name and the resale table come out
        "POST /api/site/orders/partner",
        // the common checkout asks whether the CNPJ typed bought before, to warn a customer that "Fazer outra SIPAT" is in the
        // panel: only yes or no comes out, never the company's name nor its address, at the limit of the purchases
        "POST /api/site/orders/known-company",
        "POST /api/site/payments/asaas",
        "GET /api/training-links/{sipatId:guid}",
        "GET /api/identity/antiforgery",
        "GET /api/signup/available",
        // the only pictures anyone sees: the company's own logo and the cover of its login page
        "GET /api/tenant/banner/{key}",
        "GET /api/tenant/logo/{key}",
        "GET /api/tenant/branding",
        "POST /api/identity/login",
        // "Esqueci minha senha": asking answers the same whether the login exists or not, with a few asks a minute for each
        // login; the new password needs the key of the link sent to the person's e-mail, which opens once
        "POST /api/identity/password/forgot",
        "POST /api/identity/password/new",
        "POST /api/platform/identity/login",
        "POST /api/signup/open",
        "POST /api/signup/register",
        "POST /api/signup/status",
    ];

    [DockerFact]
    public async Task WhoWasNotLetIn_FindsOnlyTheseAddresses()
    {
        await using var scenario = await TrainingAudienceScenario.StartAsync();
        var found = new List<string>();
        foreach (var endpoint in scenario.Factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>())
        {
            var open = endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null || endpoint.Metadata.GetMetadata<IAuthorizeData>() is null;
            if (!open) continue;
            foreach (var method in endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods ?? ["ANY"])
                found.Add($"{method} /{endpoint.RoutePattern.RawText?.TrimStart('/')}");
        }

        var unknown = found.Distinct().Except(Open).Order(StringComparer.Ordinal).ToArray();
        if (unknown.Length > 0) Assert.Fail("Open to anyone, and not on the list:\n" + string.Join('\n', unknown));
        Assert.Empty(Open.Except(found));
    }

    /// <summary>Every address that can be asked for, asked for without signing in: nothing comes, and least of all a picture.</summary>
    [DockerFact]
    public async Task NothingIsDelivered_WithoutSigningIn()
    {
        await using var scenario = await TrainingAudienceScenario.StartAsync();
        using var visitor = scenario.Factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://integration-test.localhost"), AllowAutoRedirect = false });
        var asked = 0;
        foreach (var endpoint in scenario.Factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>())
        {
            var pattern = "/" + endpoint.RoutePattern.RawText?.TrimStart('/');
            if (endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods.Contains("GET") != true || Open.Contains("GET " + pattern)) continue;
            foreach (var parameter in endpoint.RoutePattern.Parameters)
                pattern = pattern.Replace($"{{{Text(parameter)}}}", parameter.ParameterPolicies.Any(policy => policy.Content is "int" or "long") ? "1" : Guid.NewGuid().ToString("D"));

            using var answer = await visitor.GetAsync(pattern);
            // the operation's own addresses do not exist at a company's: there is nothing there to be refused
            Assert.True(answer.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden or HttpStatusCode.NotFound, $"{pattern} answered {answer.StatusCode}");
            Assert.DoesNotContain("image/", answer.Content.Headers.ContentType?.MediaType ?? string.Empty);
            asked++;
        }

        Assert.True(asked > 100, $"only {asked} addresses were asked for");

        static string Text(Microsoft.AspNetCore.Routing.Patterns.RoutePatternParameterPart part) =>
            part.Name + string.Concat(part.ParameterPolicies.Select(policy => ":" + policy.Content));
    }
}
