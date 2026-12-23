using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Captions;

/// <summary>Who translates the sentences. One engine for each kind of language; another plugs in here.</summary>
public interface ITextTranslator
{
    /// <summary>Stored with each translation, so it is known what made it.</summary>
    string Engine { get; }

    /// <summary>The same sentences, in the same order, in <paramref name="language"/>.</summary>
    Task<IReadOnlyList<string>> TranslateAsync(IReadOnlyList<string> sentences, string language, CancellationToken cancellationToken);
}
