using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using SipatOnline.Identity.Endpoints.Signup;
using SipatOnline.Tenancy.Endpoints.Orders;
using SipatOnline.Tenancy.Endpoints.Quotes;

namespace SipatOnline.Api.Endpoints;

/// <summary>
/// The signup of a company's people, by its links or at its login page. All its routes are in the module
/// (<see cref="PublicSignupEndpoints"/>); here are only the flood guards, registered with the host until phase 4.
/// </summary>
public static class SignupEndpoints
{
    /// <summary>
    /// Flood guards per address, high on purpose and apart from the login's: a whole factory signs up, and then waits,
    /// behind one address. What keeps people out is not here: it is the key, the list and who approves.
    /// </summary>
    public static void AddPolicies(RateLimiterOptions options)
    {
        Add(PublicSignupEndpoints.OpenPolicy, 3_000);
        Add(PublicSignupEndpoints.RegisterPolicy, 1_200);
        Add(PublicSignupEndpoints.StatusPolicy, 15_000);
        // the quotes of the public site share the guard: one per click, and a few dozen a minute is already a flood
        Add(QuoteRequestEndpoints.RateLimitPolicy, 30);
        // asking to be a partner makes a partner and an account: a handful a minute from one address is already too many
        Add(SipatOnline.Tenancy.Endpoints.Partners.PartnerApplicationEndpoints.RateLimitPolicy, 6);
        // an order's page asks every few seconds while it waits for the payment; Asaas sends its notices from a few addresses
        Add(SiteOrderEndpoints.WritePolicy, 30);
        Add(SiteOrderEndpoints.ReadPolicy, 300);
        Add(SiteOrderEndpoints.NoticePolicy, 600);

        void Add(string policy, int perMinute) => options.AddPolicy(policy, context => RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = perMinute, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    }
}
