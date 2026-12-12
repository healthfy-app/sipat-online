using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Infrastructure.Conversion;

/// <summary>A job this instance has just claimed; <see cref="Attempts"/> already counts this run.</summary>
public sealed record ClaimedConversionJob(Guid JobId, Guid VideoId, int Attempts);
