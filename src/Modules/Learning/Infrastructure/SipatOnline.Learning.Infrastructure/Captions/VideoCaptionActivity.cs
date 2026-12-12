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

/// <summary>The video this instance is captioning right now, for the progress the library shows.</summary>
public sealed class VideoCaptionActivity
{
    private readonly Lock gate = new();
    private (Guid VideoId, DateTimeOffset StartedAt, string Language)? current;

    public (Guid VideoId, DateTimeOffset StartedAt, string Language)? Current
    {
        get { lock (gate) return current; }
    }

    public void Start(Guid videoId, DateTimeOffset at, string language = PlatformVideoCaptionEntity.Portuguese)
    {
        lock (gate) current = (videoId, at, language);
    }

    public void Stop(Guid videoId)
    {
        lock (gate)
        {
            if (current?.VideoId == videoId) current = null;
        }
    }

    private (DateTimeOffset ResumeAt, bool Daily)? held;

    /// <summary>Workers AI said "not now": the whole queue waits until <c>ResumeAt</c>; <c>Daily</c>: the free allocation of the day is used up.</summary>
    public (DateTimeOffset ResumeAt, bool Daily)? Held
    {
        get { lock (gate) return held; }
    }

    public void Hold(DateTimeOffset resumeAt, bool daily)
    {
        lock (gate) held = (resumeAt, daily);
    }

    public void Release()
    {
        lock (gate) held = null;
    }
}
