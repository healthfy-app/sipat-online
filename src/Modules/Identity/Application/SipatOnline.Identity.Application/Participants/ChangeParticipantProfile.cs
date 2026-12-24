using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Accounts;
using SipatOnline.Identity.Application.People;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Identity.Domain.Participants;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Participants;

/// <summary>
/// The registration, contact, unit and sector of one participant, when whoever asks takes care of their record. A new
/// unit or sector brings the trainings that are for it, and takes back the untouched ones that are not.
/// </summary>
public sealed class ChangeParticipantProfile(
    CompanyPeopleAccess people,
    IParticipantRecordStore store,
    ParticipantPlacement placement,
    AuditedChange audited,
    AuditLines lines) : IUseCase<ChangeParticipantProfileCommand, ParticipantProfile>
{
    public async Task<Result<ParticipantProfile>> HandleAsync(ChangeParticipantProfileCommand command, CancellationToken cancellationToken)
    {
        var manager = await people.ManagerAsync(cancellationToken);
        if (!manager.IsSuccess) return Result<ParticipantProfile>.Failure(manager.Error);
        var (tenant, reach, _) = manager.Value;
        var found = await people.FindAsync(manager.Value, command.UserId, AccountPower.Record, cancellationToken);
        if (!found.IsSuccess) return Result<ParticipantProfile>.Failure(found.Error);
        var record = await store.FindAsync(tenant, command.UserId, cancellationToken);
        if (record is null) return Result<ParticipantProfile>.Failure(IdentityErrors.CollaboratorNotFound);

        var registration = ProfileText.RegistrationNumber(command.RegistrationNumber);
        if (!registration.IsSuccess) return Result<ParticipantProfile>.Failure(registration.Error);
        var phone = ProfileText.Phone(command.Phone);
        if (!phone.IsSuccess) return Result<ParticipantProfile>.Failure(phone.Error);
        var email = ProfileText.Email(command.Email);
        if (!email.IsSuccess) return Result<ParticipantProfile>.Failure(email.Error);
        if (registration.Value.Value is { } number && await store.RegistrationTakenAsync(tenant, record.Id, number, cancellationToken))
            return Result<ParticipantProfile>.Failure(ParticipantErrors.RegistrationTaken(reach));
        var before = new PlacementMove(record.Id, record.UnitId, record.SectorId);
        if (await placement.RefusalAsync(tenant, reach, before, new PlacementMove(record.Id, command.UnitId, command.SectorId), cancellationToken) is { } refusal)
            return Result<ParticipantProfile>.Failure(refusal);

        var changed = new ParticipantProfile(
            record.Id, registration.Value.Value, email.Value.Value, phone.Value.Value, command.UnitId, command.SectorId);
        // the record and its trainings in one transaction: a delivery that fails leaves the person where they were
        var saved = await audited.RunAsync(
            async token =>
            {
                await store.ChangeAsync(tenant, changed, token);
                // a new unit or sector brings the trainings that are for it, and takes back the untouched ones that are not
                if (before.UnitId != changed.UnitId || before.SectorId != changed.SectorId)
                    await placement.FollowAsync(tenant, [before], token);
                return Done.Success;
            },
            _ => lines.Account(tenant, UserAuditActions.ProfileChanged, record.Id),
            cancellationToken);
        if (!saved.IsSuccess) return Result<ParticipantProfile>.Failure(saved.Error);

        return Result<ParticipantProfile>.Success(before.UnitId == changed.UnitId ? changed : changed with
        {
            Moved = (await placement.CoordinatingElsewhereAsync(tenant, [record.Id], cancellationToken)).FirstOrDefault()
        });
    }
}
