using FluentValidation;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Sipats.Contracts;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.Sipats.Application.Sipats;

/// <summary>
/// An administrator, or a coordinator for their own units, creates a training as a draft. Who it is for, its content and
/// its record in the audit are saved with it; a refused audience saves nothing.
/// </summary>
public sealed class CreateSipatEvent(
    SipatEventAccess access,
    IValidator<SipatEventDataRequest> validator,
    SipatEventCreation creation,
    SipatEventJournal journal,
    ITrainingWindow window,
    TimeProvider clock) : IUseCase<SipatEventDataRequest, SipatEvent>
{
    public async Task<Result<SipatEvent>> HandleAsync(SipatEventDataRequest request, CancellationToken cancellationToken)
    {
        var manages = await access.ManagesAsync(cancellationToken);
        if (!manages.IsSuccess) return manages.Error;

        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid) return SipatsErrors.Invalid(validation);

        var company = access.Company();
        if (!company.IsSuccess) return company.Error;

        var actor = access.Actor();
        if (!actor.IsSuccess) return actor.Error;

        // none ends after the company's last day
        if (await window.RefuseEndAsync(request.EndsAt, cancellationToken) is { } late) return late;

        var created = SipatEvent.Create(company.Value, request.Title, request.Description, request.StartsAt, request.EndsAt, clock.GetUtcNow());
        if (!created.IsSuccess) return created;

        var audience = new SipatEventAudience(request.Targets, request.AudienceFrom);
        return await journal.SaveAsync(actor.Value, "sipat.created",
            async token => (await creation.AddAsync(created.Value, audience, token)).Map(_ => created.Value), cancellationToken);
    }
}
