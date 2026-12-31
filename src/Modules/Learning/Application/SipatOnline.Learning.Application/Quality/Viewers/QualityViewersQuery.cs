using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Learning.Application.Quality.Viewers;

/// <param name="SipatId">The training the page is on; none is the one it opens on.</param>
public sealed record QualityViewersQuery(Guid CompanyId, Guid? SipatId, int? Day, SessionCut Cut, ListAsked List);
