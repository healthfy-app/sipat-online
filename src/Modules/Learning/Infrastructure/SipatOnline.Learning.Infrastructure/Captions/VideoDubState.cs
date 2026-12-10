using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.Extensions.Logging;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Infrastructure.Captions;

/// <summary>The dub of one video in one language; <paramref name="HasAudio"/>: there is sound to play (old, while a new one is made).</summary>
public sealed record VideoDubState(string Language, string Label, string Status, bool HasAudio, string? Error, string? Speaker, string Voice);
