using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Accounts;
using SipatOnline.Identity.Application.People;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Participants;

/// <summary>
/// The registration, contact, unit and sector of one participant, when whoever asks takes care of their record. A new
/// unit or sector brings the trainings that are for it, and takes back the untouched ones that are not.
/// </summary>
public sealed class ChangeParticipantProfile(
    CompanyPeopleAccess people,
    IParticipantRecordStore store,
    IParticipantProfileQueries queries,
    IPlacementSync placement,
    AuditedChange audited,
    AuditLines lines) : IUseCase<ChangeParticipantProfileCommand, ParticipantProfile>
{
    private const int MaximumEmailLength = 256;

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
        if (email.Value.Value is { Length: > MaximumEmailLength }) return Result<ParticipantProfile>.Failure(ParticipantErrors.InvalidEmail);
        if (registration.Value.Value is { } number && await store.RegistrationTakenAsync(tenant, record.Id, number, cancellationToken))
            return Result<ParticipantProfile>.Failure(ParticipantErrors.RegistrationTaken(reach));
        if (await PlaceRefusalAsync(tenant, reach, record, command, cancellationToken) is { } refusal)
            return Result<ParticipantProfile>.Failure(refusal);

        var before = new PlacementMove(record.Id, record.UnitId, record.SectorId);
        var changed = new ParticipantProfile(
            record.Id, registration.Value.Value, email.Value.Value, phone.Value.Value, command.UnitId, command.SectorId);
        // the record and its trainings in one transaction: a delivery that fails leaves the person where they were
        var saved = await audited.RunAsync(
            async token =>
            {
                await store.ChangeAsync(tenant, changed, token);
                // a new unit or sector brings the trainings that are for it, and takes back the untouched ones that are not
                if (before.UnitId != changed.UnitId || before.SectorId != changed.SectorId)
                    await placement.ChangedAsync(tenant, [before], token);
                return Done.Success;
            },
            _ => lines.Account(tenant, UserAuditActions.ProfileChanged, record.Id),
            cancellationToken);
        if (!saved.IsSuccess) return Result<ParticipantProfile>.Failure(saved.Error);

        return Result<ParticipantProfile>.Success(before.UnitId == changed.UnitId ? changed : changed with
        {
            Moved = (await queries.MovedCoordinatorsAsync(tenant, [record.Id], cancellationToken)).FirstOrDefault()
        });
    }

    /// <summary>
    /// Why the unit or the sector cannot be given, or null. A coordinator moves people only among their own units, and only
    /// to the sectors those have; what the person already has stays even if it was put away since.
    /// </summary>
    private async Task<DomainError?> PlaceRefusalAsync(
        TenantId tenant,
        CompanyReach reach,
        ParticipantProfile record,
        ChangeParticipantProfileCommand command,
        CancellationToken cancellationToken)
    {
        if (!reach.Covers(command.UnitId)) return ParticipantErrors.NotYourUnit;
        if (command.UnitId is { } unitId && unitId != record.UnitId && !await store.UnitListedAsync(tenant, unitId, cancellationToken))
            return ParticipantErrors.UnitNotListed;
        if (command.SectorId is { } sectorId && sectorId != record.SectorId &&
            !await store.SectorOfferedAsync(tenant, SectorChoice.Units(reach, command.UnitId), sectorId, cancellationToken))
            return ParticipantErrors.SectorNotListed;
        return null;
    }
}
