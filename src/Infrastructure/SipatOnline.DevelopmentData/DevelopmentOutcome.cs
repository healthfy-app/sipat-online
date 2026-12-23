using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.DevelopmentData;

/// <summary>The development data is written by us: a refusal of the domain is a mistake in it, and stops the start.</summary>
internal static class DevelopmentOutcome
{
    public static T OrThrow<T>(this Result<T> result) where T : notnull =>
        result.IsSuccess ? result.Value : throw new InvalidOperationException($"Could not initialize the development data: {result.Error.Code}.");
}
