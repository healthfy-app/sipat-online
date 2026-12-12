using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Assignments;
using SipatOnline.Learning.Domain.Tracks;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.Infrastructure.Learning;

/// <summary>What a change of place or of audience did: days given, days taken back, and the trainings someone received.</summary>
public sealed record AssignmentSync(int Added, int Removed, IReadOnlyList<string> ReceivedTrainings)
{
    public static AssignmentSync Nothing { get; } = new(0, 0, []);
}
