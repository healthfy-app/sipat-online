using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Engagement.Application.Help;

/// <summary>A person of the company asking its administration: the help home, the requests and their conversation.</summary>
public interface IHelpRequests
{
    Task<Result<HelpHome>> HomeAsync(CancellationToken token);

    Task<Result<HelpThread>> OpenAsync(HelpAsk ask, CancellationToken token);

    Task<Result<HelpThread>> GetAsync(long id, CancellationToken token);

    Task<Result<HelpThread>> WriteAsync(long id, string? text, CancellationToken token);

    Task<Result<bool>> ReadAsync(long id, long lastId, CancellationToken token);

    Task<Result<HelpThread>> CloseAsync(long id, CancellationToken token);
}
