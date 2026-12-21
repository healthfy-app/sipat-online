namespace SipatOnline.BuildingBlocks.Domain;

/// <summary>
/// The value of a result that has none: it only says the thing was done. <c>Result&lt;Done&gt;</c> is what a use case
/// answers when there is nothing to give back, instead of a <c>bool</c> that the reader has to open the code to understand.
/// </summary>
public readonly record struct Done
{
    /// <summary>Done, with nothing to give back.</summary>
    public static Result<Done> Success { get; } = Result<Done>.Success(default(Done));
}
