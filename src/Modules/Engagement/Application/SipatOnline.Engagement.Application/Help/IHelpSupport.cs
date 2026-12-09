using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Engagement.Application.Help;

/// <summary>The administration of a company asking the operation for support; the operation inside the company answers it.</summary>
public interface IHelpSupport
{
    Task<Result<HelpSupport>> ListAsync(string? view, int offset, CancellationToken token);

    Task<Result<HelpThread>> AskAsync(HelpAsk ask, CancellationToken token);

    Task<Result<HelpThread>> GetAsync(long id, CancellationToken token);

    Task<Result<HelpThread>> WriteAsync(long id, string? text, CancellationToken token);

    Task<Result<bool>> ReadAsync(long id, long lastId, CancellationToken token);

    Task<Result<HelpThread>> CloseAsync(long id, CancellationToken token);
}
