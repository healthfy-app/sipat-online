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

/// <summary>An item put at the front of the queue, and when: the first one put there goes first.</summary>
public sealed record FrontJob(CaptionJob Job, DateTimeOffset At);
