using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace SipatOnline.BuildingBlocks.Endpoints;

/// <summary>What the page of the API says of a route that hands over a file: the type of the answer does not tell which.</summary>
public static class HandedFile
{
    public static RouteHandlerBuilder HandsOver(this RouteHandlerBuilder route, string contentType, params string[] others) =>
        route.Produces<FileContentHttpResult>(StatusCodes.Status200OK, contentType, others);
}
