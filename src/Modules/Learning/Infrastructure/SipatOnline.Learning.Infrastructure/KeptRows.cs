using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Infrastructure;

/// <summary>A row the module's rules refuse was not written by them: the request stops instead of going on with it.</summary>
internal static class KeptRows
{
    public static T Kept<T>(this Result<T> read, string what, Guid id) where T : notnull => read.IsSuccess
        ? read.Value
        : throw new InvalidOperationException($"Learning {what} {id:D} has invalid persisted data: {read.Error.Code}.");
}
