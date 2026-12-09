using Microsoft.AspNetCore.Http;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Identity.Application;

namespace SipatOnline.Identity.Endpoints.Sessions;

/// <summary>
/// The login's refusals answer as they always have: a heading of their own as the title and the catalog's message as the
/// detail, with no code. The pages show the detail.
/// </summary>
internal static class SignInProblems
{
    private static readonly Dictionary<DomainError, string> Titles = new()
    {
        [IdentityErrors.TooManySignIns] = "Muitas tentativas.",
        [IdentityErrors.SignupWaiting] = "Cadastro aguardando liberação.",
        [IdentityErrors.SignInRefused] = "Não foi possível autenticar.",
    };

    public static IResult Of(DomainError error) => Titles.TryGetValue(error, out var title)
        ? Results.Problem(statusCode: ErrorResults.StatusOf(error.Kind), title: title, detail: error.Message)
        : ErrorResults.Problem(error);
}
