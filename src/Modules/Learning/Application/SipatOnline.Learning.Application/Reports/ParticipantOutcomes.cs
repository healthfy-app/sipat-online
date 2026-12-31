using SipatOnline.Learning.Domain.Activities;

namespace SipatOnline.Learning.Application.Reports;

/// <summary>What a person made of the games of their trainings, the last one first, and the certificates they have.</summary>
public sealed record ParticipantOutcomes(IReadOnlyList<OutcomeGame> Games, IReadOnlyList<OutcomeCertificate> Certificates)
{
    public int CompletedActivities => Games.Count(game => game.Outcome == ActivityOutcomes.Completed);

    public int SkippedActivities => Games.Count(game => game.Outcome == ActivityOutcomes.Skipped);
}
