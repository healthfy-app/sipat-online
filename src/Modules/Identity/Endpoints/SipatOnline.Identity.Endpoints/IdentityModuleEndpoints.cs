using Microsoft.AspNetCore.Routing;
using SipatOnline.Identity.Endpoints.Import;
using SipatOnline.Identity.Endpoints.Participants;
using SipatOnline.Identity.Endpoints.Passwords;
using SipatOnline.Identity.Endpoints.Platform;
using SipatOnline.Identity.Endpoints.Profile;
using SipatOnline.Identity.Endpoints.Registry;
using SipatOnline.Identity.Endpoints.Sessions;
using SipatOnline.Identity.Endpoints.Signup;
using SipatOnline.Identity.Endpoints.UserManagement;

namespace SipatOnline.Identity.Endpoints;

/// <summary>Every route of the people's accounts: who signs in, who is of each company, and how someone comes in.</summary>
public static class IdentityModuleEndpoints
{
    public static IEndpointRouteBuilder MapIdentityModuleEndpoints(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapSessionEndpoints()
            .MapPasswordRecoveryEndpoints()
            .MapOperatorSessionEndpoints()
            .MapUserAccountEndpoints()
            .MapTeamEndpoints()
            .MapParticipantProfileEndpoints()
            .MapProfileEndpoints()
            .MapImportEndpoints()
            .MapPublicSignupEndpoints()
            .MapSignupLinkEndpoints()
            .MapSignupDeskEndpoints()
            .MapSignupRosterEndpoints()
            .MapCompanyRegistryEndpoints()
            .MapPlatformDirectoryEndpoints()
            .MapPlatformOperatorEndpoints();
}
