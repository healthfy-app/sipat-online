using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Captions;

namespace SipatOnline.Learning.Application.Dubs;

/// <summary>
/// Gives one person of the video another voice and puts the dub in the queue again, a voice for each person: how high someone
/// speaks does not always tell a man from a woman.
/// </summary>
public sealed class RecastPerson(IVideoCasts casts, IDubJobs jobs, CaptionChanges changes, TimeProvider clock)
    : IUseCase<RecastPersonCommand, VideoCaptionState>
{
    public async Task<Result<VideoCaptionState>> HandleAsync(RecastPersonCommand command, CancellationToken cancellationToken)
    {
        var dub = await jobs.FindAsync(command.VideoId, command.Language, cancellationToken);
        var cast = await casts.FindAsync(command.VideoId, cancellationToken);
        if (dub is null || cast is null || !cast.Recast(command.Person, command.Voice)) return DubErrors.PersonNotFound;

        dub.Request(DubVoices.Each, clock.GetUtcNow());
        return await changes.SaveAsync(
            command.VideoId,
            command.Language,
            "learning.video_dub.recast",
            async token =>
            {
                await casts.KeepAsync(cast, token);
                await jobs.SaveAsync(token);
            },
            cancellationToken);
    }
}
