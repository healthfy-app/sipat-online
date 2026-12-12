using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace SipatOnline.Learning.Infrastructure.Captions;

/// <summary>Who translates the sentences. One engine today; another (the Claude API, say) plugs in here.</summary>
public interface ITextTranslator
{
    /// <summary>Stored with each translation, so it is known what made it.</summary>
    string Engine { get; }

    /// <summary>The same sentences, in the same order, in <paramref name="language"/>.</summary>
    Task<IReadOnlyList<string>> TranslateAsync(IReadOnlyList<string> sentences, string language, CancellationToken cancellationToken);
}
