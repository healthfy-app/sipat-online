using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Programs.Launching;

/// <summary>
/// Puts a training out with its days, both or neither: a day that cannot be delivered leaves the training as it was. Two
/// people doing it at the same moment go one after the other, and so does who is saving its days: what goes out is what the
/// last one left. The other published trainings of the company stay as they are.
/// </summary>
public sealed class ProgramRelease(IProgramTrainings trainings, ProgramChange change, IProgramDelivery delivery)
{
    /// <param name="training">The training, theirs to change.</param>
    /// <param name="read">What goes out, asked for once the training is held: nobody changes it until it is out.</param>
    public Task<Result<ProgramApplication>> ReleaseAsync(
        ProgramTraining training, Func<CancellationToken, Task<Result<ProgramLaunch>>> read, CancellationToken cancellationToken) =>
        change.OnTrainingAsync(training,
            async token =>
            {
                var found = await read(token);
                if (!found.IsSuccess) return found.Error;
                var (held, days) = found.Value;
                // one already out has nothing to publish: only its days are delivered
                if (!held.Published && await PublishAsync(held, token) is { } refused) return refused;
                return await delivery.DeliverAsync(held, days, token);
            },
            made => new ProgramAct("learning.sipat.launched", ProgramWords.Of(made)), cancellationToken);

    private async Task<DomainError?> PublishAsync(ProgramTraining training, CancellationToken cancellationToken)
    {
        var published = await change.OnTrainingAsync(training,
            async token => await trainings.PublishAsync(training.Id, token) is { } refused ? refused : Done.Success,
            _ => new ProgramAct("sipat.published"), cancellationToken);
        return published.IsSuccess ? null : published.Error;
    }
}
