using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Distribution;

namespace SipatOnline.Learning.Application.Audiences;

/// <summary>
/// Changes who a training is for. A live one follows its new audience at once: newcomers receive it, and those left out
/// who never opened it lose it. The delivery comes after the groups are kept, so it never holds their save.
/// </summary>
public sealed class SaveTrainingAudience(AudienceSaving saving, AssignmentDelivery delivery) : IUseCase<SaveTrainingAudienceCommand, AudienceView>
{
    public async Task<Result<AudienceView>> HandleAsync(SaveTrainingAudienceCommand command, CancellationToken cancellationToken)
    {
        var saved = await saving.SaveAsync(command.SipatId, command.Targets, cancellationToken);
        if (!saved.IsSuccess) return saved.Error;

        await delivery.AudienceChangedAsync(saved.Value.TenantId, command.SipatId, saved.Value.Before, cancellationToken);
        return Result<AudienceView>.Success(saved.Value.Saved);
    }
}
