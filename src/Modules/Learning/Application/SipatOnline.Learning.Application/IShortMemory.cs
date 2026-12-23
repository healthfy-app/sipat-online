namespace SipatOnline.Learning.Application;

/// <summary>
/// A short memory for what a whole company asks at the same moment (everyone watching the same draw, or opening the ranking):
/// the first one reads, and the others get what it read until it is as old as <c>life</c> says, in milliseconds. Nothing here is
/// written down: it goes with the process, and is read again.
/// </summary>
public interface IShortMemory
{
    Task<T?> KeptAsync<T>(string key, Func<T?, int> life, Func<CancellationToken, Task<T?>> read, CancellationToken cancellationToken)
        where T : class;
}
