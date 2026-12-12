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

public sealed record VideoCaptionProgress(
    bool Configured,
    bool AutoCaption,
    bool Paused,
    int Total,
    int Captioned,
    int WithoutSpeech,
    int Failed,
    int Waiting,
    int Asked,
    Guid? CurrentVideoId,
    string? CurrentTitle,
    DateTimeOffset? CurrentSince,
    string? CurrentLanguage,
    IReadOnlyList<CaptionTranslationProgress> Translations,
    // Workers AI said "not now": the queue waits until then; daily: the free allocation of the day is used up
    DateTimeOffset? HeldUntil = null,
    bool HeldDaily = false);
