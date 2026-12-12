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

/// <summary>How far the library is: every video of ours, and how many already have subtitles.</summary>
/// <paramref name="Waiting"/> counts every video still without subtitles; <paramref name="Asked"/> only those asked for
/// by hand (with <paramref name="AutoCaption"/> off, the only ones the queue will caption).
/// <summary>One video in the breakdown of the subtitles queue; <paramref name="Status"/> as in <see cref="VideoCaptionState"/>.</summary>
public sealed record VideoCaptionItem(
    Guid VideoId,
    string Title,
    long DurationMilliseconds,
    string Status,
    string? Error,
    int Attempts,
    DateTimeOffset? UpdatedAt);
