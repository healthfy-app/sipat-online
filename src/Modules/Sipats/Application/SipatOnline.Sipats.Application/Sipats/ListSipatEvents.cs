using FluentValidation;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Sipats.Application.Sipats;

/// <summary>The company's trainings whoever asks sees, a page at a time, in the order they start.</summary>
public sealed class ListSipatEvents(SipatEventAccess access, IValidator<ListSipatEventsRequest> validator, ISipatEventStore store)
    : IUseCase<ListSipatEventsRequest, SipatEventPage>
{
    public async Task<Result<SipatEventPage>> HandleAsync(ListSipatEventsRequest request, CancellationToken cancellationToken)
    {
        var manages = await access.ManagesAsync(cancellationToken);
        if (!manages.IsSuccess) return Result<SipatEventPage>.Failure(manages.Error);

        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid) return Result<SipatEventPage>.Failure(SipatsErrors.Invalid(validation));

        var company = access.Company();
        if (!company.IsSuccess) return Result<SipatEventPage>.Failure(company.Error);

        return Result<SipatEventPage>.Success(await store.ListAsync(request.Offset, request.Limit, cancellationToken));
    }
}
