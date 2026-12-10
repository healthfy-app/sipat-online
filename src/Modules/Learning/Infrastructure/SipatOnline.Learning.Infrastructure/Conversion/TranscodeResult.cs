using System.Diagnostics;
using System.Globalization;
using System.Text;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Infrastructure.Conversion;

public sealed record TranscodeResult(bool Succeeded, string? Error, bool Canceled = false);
