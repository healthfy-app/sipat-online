using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Distribution;

/// <summary>The refusals of the distribution, with the codes the routes already answer.</summary>
internal static class DistributionErrors
{
    public static Result<T> Failure<T>(string code, string message) where T : notnull =>
        Result<T>.Failure(new DomainError(code, message));
}
