using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Covers;

/// <summary>The refusals of the covers.</summary>
public static class CoverErrors
{
    /// <summary>The day or the training has no picture of its own: the page shows the usual one.</summary>
    public static DomainError NotSent { get; } = new("learning.cover_not_found", "A capa não foi enviada.", ErrorKind.NotFound);
}
