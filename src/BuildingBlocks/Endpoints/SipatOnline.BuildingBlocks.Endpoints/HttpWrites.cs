using Microsoft.AspNetCore.Http;

namespace SipatOnline.BuildingBlocks.Endpoints;

/// <summary>
/// What counts as a write: every method but the reads (GET, HEAD, OPTIONS and TRACE). The antiforgery check and the door of
/// a closed company use this one test, so they never disagree on it.
/// </summary>
public static class HttpWrites
{
    public static bool IsWrite(string method) =>
        !(HttpMethods.IsGet(method) || HttpMethods.IsHead(method) || HttpMethods.IsOptions(method) || HttpMethods.IsTrace(method));
}
