using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Infrastructure.Captions;

/// <summary>
/// One video: <paramref name="Status"/> is None, Queued, Running, Ready, Disabled (made, turned off), Empty (no speech) or Failed;
/// <paramref name="HasCaptions"/> says whether there are subtitles to show (old ones stay while new ones are made).
/// </summary>
public sealed record VideoCaptionState(
    string Status, bool HasCaptions, string? Error, DateTimeOffset? UpdatedAt, bool Configured,
    IReadOnlyList<VideoCaptionTranslation> Translations,
    IReadOnlyList<VideoDubState> Dubs);
