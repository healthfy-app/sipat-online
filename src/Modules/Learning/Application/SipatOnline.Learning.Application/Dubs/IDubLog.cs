using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Dubs;

/// <summary>What the dubs report as they are made.</summary>
public interface IDubLog
{
    void Dubbed(Guid videoId, string language, int characters);

    void NotDubbed(Guid videoId, string language, Exception exception);
}
