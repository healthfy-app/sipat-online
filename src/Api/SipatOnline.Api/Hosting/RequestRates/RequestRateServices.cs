using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using SipatOnline.Api.Endpoints.ClientError;
using SipatOnline.Api.Endpoints.WebVitals;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Endpoints.Sessions;
using SipatOnline.Identity.Endpoints.Signup;
using SipatOnline.Identity.Infrastructure.Security;
using SipatOnline.Sipats.Endpoints.TrainingLinks;
using SipatOnline.Tenancy.Endpoints.Orders;
using SipatOnline.Tenancy.Endpoints.Partners;
using SipatOnline.Tenancy.Endpoints.Quotes;

namespace SipatOnline.Api.Hosting.RequestRates;

/// <summary>
/// The flood guards of the open doors, by the name of the policy each route asks for: so many requests per network address
/// and window (<see cref="RequestRateOptions"/>), and the next one is answered 429.
/// </summary>
internal static class RequestRateServices
{
    public static IServiceCollection AddRequestRates(this IServiceCollection services)
    {
        services.AddOptions<RequestRateOptions>().BindConfiguration(RequestRateOptions.SectionName)
            .Validate(options => options.IsValid, $"{RequestRateOptions.SectionName}: the window and every limit must be greater than zero.")
            .ValidateOnStart();
        services.AddOptions<RateLimiterOptions>()
            .Configure<IOptions<RequestRateOptions>, IOptions<LoginRateLimitOptions>>((limiter, rates, login) => AddPolicies(limiter, rates.Value, login.Value));
        return services.AddRateLimiter(limiter => limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests);
    }

    private static void AddPolicies(RateLimiterOptions limiter, RequestRateOptions rates, LoginRateLimitOptions login)
    {
        // per address only as a flood guard: a whole factory signs in through one NAT address (see LoginAttemptLimiter)
        Add(SessionEndpoints.SignInPolicy, login.PerAddressPerMinute);
        Add(ClientErrorEndpoints.RateLimitPolicy, rates.ClientErrors);
        Add(TrainingLinkEndpoints.RateLimitPolicy, rates.TrainingLinks);
        Add(WebVitalsEndpoints.RateLimitPolicy, rates.ClientVitals);
        Add(PublicSignupEndpoints.OpenPolicy, rates.SignupOpen);
        Add(PublicSignupEndpoints.RegisterPolicy, rates.SignupRegister);
        Add(PublicSignupEndpoints.StatusPolicy, rates.SignupStatus);
        Add(QuoteRequestEndpoints.RateLimitPolicy, rates.Quotes);
        Add(PartnerApplicationEndpoints.RateLimitPolicy, rates.PartnerApplications);
        Add(SiteOrderEndpoints.WritePolicy, rates.OrderWrites);
        Add(SiteOrderEndpoints.ReadPolicy, rates.OrderReads);
        Add(SiteOrderEndpoints.NoticePolicy, rates.OrderNotices);

        void Add(string policy, int limit) => limiter.AddPolicy(policy, context => RateLimitPartition.GetFixedWindowLimiter(
            AddressOwner.Of(context.Connection.RemoteIpAddress?.ToString() ?? "unknown"),
            _ => new FixedWindowRateLimiterOptions { PermitLimit = limit, Window = rates.Window, QueueLimit = 0 }));
    }
}
