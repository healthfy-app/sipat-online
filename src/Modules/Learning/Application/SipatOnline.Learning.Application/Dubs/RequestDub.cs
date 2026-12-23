using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Captions;

namespace SipatOnline.Learning.Application.Dubs;

/// <summary>
/// Puts the dub of one video in the queue (again, when it has one: the old sound stays until the new one). It is spoken
/// from the subtitles of the video in that language.
/// </summary>
public sealed class RequestDub(IDubJobs jobs, IVideoCaptionReads captions, TimeProvider clock) : IUseCase<RequestDubCommand, VideoCaptionState>
{
    public async Task<Result<VideoCaptionState>> HandleAsync(RequestDubCommand command, CancellationToken cancellationToken)
    {
        if (DubLanguages.RenditionOf(command.Language) is null || !await jobs.HasSubtitlesAsync(command.VideoId, command.Language, cancellationToken))
            return DubErrors.NothingToSpeak;
        var dub = await jobs.FindAsync(command.VideoId, command.Language, cancellationToken);
        if (dub is null)
        {
            dub = new VideoDub(command.VideoId, command.Language);
            jobs.Add(dub);
        }

        dub.Request(command.Voice, clock.GetUtcNow());
        await jobs.SaveAsync(cancellationToken);
        return Result<VideoCaptionState>.Success(await captions.StateAsync(command.VideoId, cancellationToken));
    }
}
