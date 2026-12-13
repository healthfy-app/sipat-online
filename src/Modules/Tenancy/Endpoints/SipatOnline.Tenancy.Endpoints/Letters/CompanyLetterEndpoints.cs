using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Tenancy.Application.Letters;

namespace SipatOnline.Tenancy.Endpoints.Letters;

/// <summary>The operation writes to the companies of its map, one at a time: it sees the e-mail, sends it, and sees when it last wrote to each.</summary>
public static class CompanyLetterEndpoints
{
    public static IEndpointRouteBuilder MapCompanyLetterEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var letters = endpoints.MapGroup("/api/platform").RequireAuthorization("ManagePlatform").WithTags("Platform operations");

        letters.MapGet("/company-letters", async (IUseCase<ListLastLettersQuery, LetterBook> list, CancellationToken cancellationToken) =>
            (await list.HandleAsync(new ListLastLettersQuery(), cancellationToken)).ToHttp(book => Results.Ok(new { book.ChatAddress, Last = book.Last.Select(Shown) })))
            .WithName("ListLastCompanyLetters");

        letters.MapPost("/company-letters/preview", async (
                CompanyLetterRequest request, IUseCase<PreviewCompanyLetterQuery, CompanyLetterPage> preview, CancellationToken cancellationToken) =>
            (await preview.HandleAsync(new PreviewCompanyLetterQuery(request.Draft()), cancellationToken)).ToHttp(page => Results.Ok(page)))
            .WithName("PreviewCompanyLetter");

        letters.MapPost("/company-letters", async (
                CompanyLetterRequest request, IUseCase<SendCompanyLetterCommand, LastLetter> send, CancellationToken cancellationToken) =>
            (await send.HandleAsync(new SendCompanyLetterCommand(request.Draft()), cancellationToken)).ToHttp(letter => Results.Ok(Shown(letter))))
            .WithName("SendCompanyLetter");

        return endpoints;
    }

    private static object Shown(LastLetter letter) => new { letter.CompanyId, letter.WrittenAt, Channel = letter.Channel.ToString().ToLowerInvariant(), letter.To };
}
