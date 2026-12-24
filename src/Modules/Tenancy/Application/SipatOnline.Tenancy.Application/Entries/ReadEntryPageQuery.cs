using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Tenancy.Application.Entries;

/// <summary>A page of the companies that asked to come in before the payment.</summary>
public sealed record ReadEntryPageQuery(EntryFilter Filter, PageRequest Page);
