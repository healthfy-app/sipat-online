using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.DevelopmentData.Demo;

/// <summary>
/// The games of the demonstration made with the photos the web app ships in <c>public/game-photos</c>: memory games that pair a
/// photo with its text, and puzzles. The first of each list is also the one the trainings of the demonstration have.
/// </summary>
public static class DemoPhotoGames
{
    public static IReadOnlyList<DemoGame> Memories { get; } =
    [
        Memory("o que cada EPI protege",
            ("capacete", "Capacete", "Protege a cabeça"), ("oculos-de-protecao", "Óculos de proteção", "Protegem os olhos"),
            ("protetor-auricular", "Protetor auricular", "Protege os ouvidos"), ("luvas-de-couro", "Luvas", "Protegem as mãos"),
            ("botina", "Botina de segurança", "Protege os pés"), ("mascara-pff2", "Máscara PFF2", "Protege a respiração")),
        Memory("o EPI de cada trabalho",
            ("cinto-de-seguranca", "Cinto de segurança", "Trabalho em altura"), ("mascara-de-solda", "Máscara de solda", "Solda"),
            ("respirador", "Respirador", "Pintura e produto químico"), ("colete-refletivo", "Colete refletivo", "Onde passam veículos"),
            ("bota-de-borracha", "Bota de borracha", "Piso molhado e lama"), ("protetor-facial", "Protetor facial", "Faíscas e respingos")),
        Memory("para que serve",
            ("luva-de-borracha", "Luva emborrachada", "Para pegar peças e ferramentas"), ("luva-descartavel", "Luva descartável", "Usa uma vez e joga fora"),
            ("protetor-de-plugue", "Protetor de plugue", "Vai dentro do ouvido"), ("macacao", "Macacão de proteção", "Cobre o corpo inteiro"),
            ("roupa-refletiva", "Roupa refletiva", "Para ser visto de longe"), ("mosquetao", "Mosquetão", "Prende o cinto de segurança")),
        Memory("contra o fogo",
            ("extintor", "Extintor", "Apaga o fogo no começo"), ("alarme-de-incendio", "Alarme de incêndio", "Aperte para avisar a todos"),
            ("detector-de-fumaca", "Detector de fumaça", "Percebe a fumaça sozinho"), ("hidrante", "Hidrante", "Dá água para os bombeiros"),
            ("mangueira-de-incendio", "Mangueira de incêndio", "Leva a água até o fogo"), ("saida-de-emergencia", "Saída de emergência", "Mostra por onde sair")),
        Memory("sinalização",
            ("cone", "Cone", "Não passe: área isolada"), ("faixa-zebrada", "Faixa amarela e preta", "Cuidado: obstáculo ou degrau"),
            ("piso-molhado", "Placa de piso molhado", "Piso molhado: escorrega"), ("placa-produto-toxico", "Placa de caveira", "Produto tóxico: veneno"),
            ("placa-atencao", "Placa de atenção", "Atenção: perigo por perto"), ("placa-proibido", "Placa de proibido", "Proibido entrar")),
        Memory("máquinas e altura",
            ("empilhadeira", "Empilhadeira", "Só dirige quem é habilitado"), ("esmerilhadeira", "Esmerilhadeira", "Solta faíscas: proteja o rosto"),
            ("andaime", "Andaime", "Cinto preso e piso firme"), ("escada", "Escada", "Bem apoiada antes de subir"),
            ("painel-eletrico", "Painel elétrico", "Risco de choque: não abra"), ("cadeado", "Cadeado de bloqueio", "Trava a máquina no conserto")),
        Memory("atenção no dia a dia",
            ("corrimao", "Corrimão", "Segure ao subir e descer"), ("cinto-do-carro", "Cinto do carro", "Afivele antes de sair"),
            ("lavar-as-maos", "Lavar as mãos", "Sempre antes de comer"), ("primeiros-socorros", "Kit de primeiros socorros", "Para cuidar de um machucado"),
            ("tambores", "Tambores de produto", "Leia o rótulo antes de usar"), ("brigada", "Brigada de incêndio", "Treinada para a emergência"))
    ];

    /// <summary>In nine pieces, or in four where the picture has a lot of sky, of mist or of ground that looks the same.</summary>
    public static IReadOnlyList<DemoGame> Puzzles { get; } =
    [
        Puzzle("capacetes e coletes", "capacetes-e-coletes"), Puzzle("capacete", "capacete", 2), Puzzle("equipe na obra", "equipe-na-obra"),
        Puzzle("equipe unida", "equipe-reunida"), Puzzle("solda com proteção", "solda"), Puzzle("trabalho em altura", "trabalho-em-altura"),
        Puzzle("rede elétrica", "rede-eletrica", 2), Puzzle("galpão organizado", "galpao"), Puzzle("combate ao fogo", "combate-ao-fogo", 2),
        Puzzle("extintores", "extintores", 2), Puzzle("andaime", "andaime"), Puzzle("botina de segurança", "botina", 2)
    ];

    /// <summary>The ones only the library has: the trainings of the demonstration already have the first of each list.</summary>
    public static IEnumerable<DemoGame> OnlyInLibrary => Memories.Skip(1).Concat(Puzzles.Skip(1));

    private static DemoGame Memory(string about, params (string Photo, string Shows, string Text)[] pairs) =>
        new(GamificationGameType.Memory, $"Memória com fotos: {about}", [],
            new(null, null, [.. pairs.Select(pair => new GamePair(pair.Shows, pair.Text, Address(pair.Photo)))], null));

    private static DemoGame Puzzle(string about, string scene, int columns = 3) =>
        new(GamificationGameType.Puzzle, $"Quebra-cabeça: {about}", [], new(Address($"cena-{scene}"), null, null, null, columns));

    private static string Address(string photo) => $"/game-photos/{photo}.jpg";
}
