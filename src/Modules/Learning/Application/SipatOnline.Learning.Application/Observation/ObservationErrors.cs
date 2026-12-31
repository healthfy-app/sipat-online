using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Observation;

/// <summary>What the operation is told when what it wants to see is not there.</summary>
public static class ObservationErrors
{
    /// <summary>It never was the company's, or it left the participants' lists.</summary>
    public static DomainError DayNotFound { get; } =
        new("learning.track_not_found", "Este dia não está na lista dos colaboradores.", ErrorKind.NotFound);
}
