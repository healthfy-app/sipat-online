namespace SipatOnline.BuildingBlocks.Domain;

/// <summary>
/// The steps of a use case chained on results: each runs only when the one before succeeded, and the first refusal
/// goes on as it came. Nothing here changes what a result is; it only saves the <c>if (!x.IsSuccess) return ...</c>.
/// </summary>
public static class ResultCombinators
{
    /// <summary>The value turned into another; a refusal passes on.</summary>
    public static Result<TOut> Map<TIn, TOut>(this Result<TIn> result, Func<TIn, TOut> map)
        where TIn : notnull
        where TOut : notnull =>
        result.IsSuccess ? Result<TOut>.Success(map(result.Value)) : result.Error;

    /// <summary>The next step, which may refuse too; a refusal of this one passes on.</summary>
    public static Result<TOut> Bind<TIn, TOut>(this Result<TIn> result, Func<TIn, Result<TOut>> next)
        where TIn : notnull
        where TOut : notnull =>
        result.IsSuccess ? next(result.Value) : result.Error;

    /// <summary>The next step, asynchronous; a refusal of this one passes on without running it.</summary>
    public static async Task<Result<TOut>> BindAsync<TIn, TOut>(this Result<TIn> result, Func<TIn, Task<Result<TOut>>> next)
        where TIn : notnull
        where TOut : notnull =>
        result.IsSuccess ? await next(result.Value) : result.Error;

    /// <summary>The next step after a step still running; a refusal of the first passes on without running the second.</summary>
    public static async Task<Result<TOut>> Then<TIn, TOut>(this Task<Result<TIn>> pending, Func<TIn, Task<Result<TOut>>> next)
        where TIn : notnull
        where TOut : notnull =>
        await (await pending).BindAsync(next);

    /// <summary>The value turned into another after a step still running; a refusal passes on.</summary>
    public static async Task<Result<TOut>> MapAsync<TIn, TOut>(this Task<Result<TIn>> pending, Func<TIn, TOut> map)
        where TIn : notnull
        where TOut : notnull =>
        (await pending).Map(map);

    /// <summary>Only whether it was done: the value is dropped, a refusal passes on.</summary>
    public static Result<Done> AsDone<T>(this Result<T> result)
        where T : notnull =>
        result.IsSuccess ? Done.Success : result.Error;
}
