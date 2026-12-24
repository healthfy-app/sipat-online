using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.Sipats.Application.Sipats;

/// <summary>The company's trainings whoever asks sees, a page at a time, in the order they start.</summary>
public sealed class ListSipatEvents(SipatEventAccess access, ISipatEventStore store) : IUseCase<ListSipatEventsRequest, Page<SipatEvent>>
{
    public async Task<Result<Page<SipatEvent>>> HandleAsync(ListSipatEventsRequest request, CancellationToken cancellationToken)
    {
        var manages = await access.ManagesAsync(cancellationToken);
        if (!manages.IsSuccess) return manages.Error;

        var page = new PageRequest(request.Offset, request.Limit);
        if (!page.IsValid) return SipatsErrors.InvalidPage;

        var company = access.Company();
        if (!company.IsSuccess) return company.Error;

        return Result<Page<SipatEvent>>.Success(await store.ListAsync(page, cancellationToken));
    }
}
