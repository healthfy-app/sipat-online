using System.Security.Cryptography;

namespace SipatOnline.DevelopmentData.LearningSample;

/// <summary>The tracks of the learning sample.</summary>
public static class SampleTracks
{
    /// <summary>What is the training's own in its id.</summary>
    public static readonly Guid Training = Guid.Parse("a1000000-0000-4000-8000-000000000005");

    public static IReadOnlyList<SampleTrack> All { get; } =
    [
        new(Guid.Parse("a1000000-0000-4000-8000-000000000006"),
            "Ergonomia e atividade física",
            "Práticas para promover conforto e segurança no trabalho.",
            "Demonstrações práticas de princípios ergonômicos",
            "Vídeo público de referência do NIOSH; não é parte do catálogo proprietário da SIPAT Online.",
            "niosh-ergonomic-principles"),
        new(Guid.Parse("a1000000-0000-4000-8000-000000000007"),
            "Alimentação para uma vida saudável",
            "Conteúdo para apoiar escolhas alimentares mais saudáveis.",
            "Lanches saudáveis na comunidade",
            "Vídeo público de referência do CDC; não é parte do catálogo proprietário da SIPAT Online.",
            "cdc-healthy-snacking"),
        new(Guid.Parse("a1000000-0000-4000-8000-000000000008"),
            "Comportamento seguro",
            "Informações sobre riscos e prevenção no ambiente de trabalho.",
            "Contaminantes na pele e em superfícies de trabalho",
            "Vídeo público de referência do NIOSH; não é parte do catálogo proprietário da SIPAT Online.",
            "niosh-workplace-contaminants"),
        new(Guid.Parse("a1000000-0000-4000-8000-000000000009"),
            "Demonstração técnica — vídeo e progresso",
            "Formação separada para testar a reprodução e o salvamento de progresso.",
            "Vídeo público de demonstração — flores (MDN)",
            "Amostra CC0 da MDN usada somente para validar o player e o progresso; não faz parte do catálogo da SIPAT Online.",
            "mdn-flower-demo")
    ];

    /// <summary>The id something of the sample has in a company: the same every time, and another one in another company.</summary>
    public static Guid IdIn(Guid companyId, Guid seed)
    {
        var bytes = seed.ToByteArray();
        SHA256.HashData(companyId.ToByteArray()).AsSpan(0, 12).CopyTo(bytes);
        return new Guid(bytes);
    }
}
