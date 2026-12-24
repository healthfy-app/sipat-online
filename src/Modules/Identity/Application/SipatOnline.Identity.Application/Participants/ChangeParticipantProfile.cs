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
/// unit or sector brings the trainings that are for it, and takes back the untouched ones that are not. The e-mail of an
/// administrator is only of who takes care of their account, or of themselves (<see cref="RecordEmail"/>).
/// </summary>
public sealed class ChangeParticipantProfile(
    CompanyPeopleAccess people,
    IAdministrationGuard guard,
    IParticipantRecordStore store,
    ParticipantPlacement placement,
    AuditedChange audited,
    AuditLines lines) : IUseCase<ChangeParticipantProfileCommand, ParticipantProfile>
{
    public async Task<Result<ParticipantProfile>> HandleAsync(ChangeParticipantProfileCommand command, CancellationToken cancellationToken)
    {
        var manager = await people.ManagerAsync(cancellationToken);
        if (!manager.IsSuccess) return Result<ParticipantProfile>.Failure(manager.Error);
        var typed = Tidied(command);
        if (!typed.IsSuccess) return typed;
        var (tenant, record) = (manager.Value.Tenant, typed.Value);

        // the record and its trainings in one transaction: a delivery that fails leaves the person where they were
        var left = await audited.RunAsync(
            token => ChangeAsync(manager.Value, record, token),
            _ => lines.Account(tenant, UserAuditActions.ProfileChanged, record.Id),
            cancellationToken);
        if (!left.IsSuccess) return Result<ParticipantProfile>.Failure(left.Error);

        return Result<ParticipantProfile>.Success(left.Value.UnitId == record.UnitId ? record : record with
        {
            Moved = (await placement.CoordinatingElsewhereAsync(tenant, [record.Id], cancellationToken)).FirstOrDefault()
        });
    }

    /// <summary>Puts the record in the person, with the trainings of where they are now. Answers with the place they left.</summary>
    private async Task<Result<PlacementMove>> ChangeAsync(CompanyManager manager, ParticipantProfile record, CancellationToken cancellationToken)
    {
        var (tenant, reach, me) = manager;
        // held, and only then read: a sheet, or somebody else with the same person or the same registration, comes before or
        // after this and never in the middle, so what is taken back is of the place they really leave
        await guard.LockCompanyAsync(tenant, cancellationToken);
        await store.HoldAsync(tenant, reach.Narrow(PeopleScope.Everyone), [record.Id], cancellationToken);
        var found = await people.FindAsync(manager, record.Id, AccountPower.Record, cancellationToken);
        if (!found.IsSuccess) return found.Error;
        if (await store.FindAsync(tenant, record.Id, cancellationToken) is not { } current) return IdentityErrors.CollaboratorNotFound;

        if (record.RegistrationNumber is { } number && await store.RegistrationTakenAsync(tenant, record.Id, number, cancellationToken))
            return ParticipantErrors.RegistrationTaken(reach);
        if (!string.Equals(record.Email ?? string.Empty, current.Email ?? string.Empty, StringComparison.OrdinalIgnoreCase)
            && !RecordEmail.IsTheirsToChange(reach, found.Value.Level, found.Value.UnitId, me == record.Id))
            return ParticipantErrors.AdministratorEmail;
        var (from, to) = (new PlacementMove(record.Id, current.UnitId, current.SectorId), new PlacementMove(record.Id, record.UnitId, record.SectorId));
        if (await placement.RefusalAsync(tenant, reach, from, to, cancellationToken) is { } refusal) return refusal;

        await store.ChangeAsync(tenant, record, cancellationToken);
        if (to != from) await placement.FollowAsync(tenant, [from], cancellationToken);
        return Result<PlacementMove>.Success(from);
    }

    /// <summary>The record as it is kept, out of what was typed, or why one of the fields cannot be.</summary>
    private static Result<ParticipantProfile> Tidied(ChangeParticipantProfileCommand command)
    {
        var registration = ProfileText.RegistrationNumber(command.RegistrationNumber);
        if (!registration.IsSuccess) return Result<ParticipantProfile>.Failure(registration.Error);
        var phone = ProfileText.Phone(command.Phone);
        if (!phone.IsSuccess) return Result<ParticipantProfile>.Failure(phone.Error);
        var email = ProfileText.Email(command.Email);
        if (!email.IsSuccess) return Result<ParticipantProfile>.Failure(email.Error);
        return Result<ParticipantProfile>.Success(new ParticipantProfile(
            command.UserId, registration.Value.Value, email.Value.Value, phone.Value.Value, command.UnitId, command.SectorId));
    }
}
