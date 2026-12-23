using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Conversion;

/// <summary>How the conversion queue is worked.</summary>
/// <param name="Enabled">False: an upload is kept as it came and is ready at once.</param>
/// <param name="Lease">How long a claimed job stays this instance's without a renewal before another may take it over.</param>
/// <param name="RenewEvery">How often the owner of a running job renews its lease.</param>
/// <param name="LookEvery">With no upload announced, the queue is looked at again after this long.</param>
public sealed record ConversionSettings(bool Enabled, TimeSpan Lease, TimeSpan RenewEvery, TimeSpan LookEvery);
