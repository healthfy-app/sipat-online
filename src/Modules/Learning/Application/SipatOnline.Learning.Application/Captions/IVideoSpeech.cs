using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Captions;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Captions;

/// <summary>Who listens to the videos and writes down what is said.</summary>
public interface IVideoSpeech
{
    /// <summary>What is said in a video, from its stored file. The work files go away after.</summary>
    Task<HeardSpeech> ListenAsync(Guid videoId, CancellationToken cancellationToken);
}
