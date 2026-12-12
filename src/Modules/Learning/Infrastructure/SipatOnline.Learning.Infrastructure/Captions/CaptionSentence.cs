using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace SipatOnline.Learning.Infrastructure.Captions;

/// <summary>One whole sentence of the speech, with the time it takes: what is translated (and, later, dubbed).</summary>
public sealed record CaptionSentence(double Start, double End, string Text);
