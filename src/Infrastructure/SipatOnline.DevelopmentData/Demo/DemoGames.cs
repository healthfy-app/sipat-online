using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.DevelopmentData.Demo;

/// <summary>The games of the demonstration.</summary>
public static class DemoGames
{
    public static IReadOnlyList<DemoGame> All { get; } =
    [
        new(GamificationGameType.Quiz, "Quiz: proteção no trabalho",
            [new("Qual atitude ajuda a prevenir acidentes?", ["Identificar e comunicar riscos", "Ignorar a sinalização"], 0)]),
        new(GamificationGameType.Scenario, "Cenário: risco no caminho",
            [new("Você percebe um cabo atravessando a passagem. O que fazer?", ["Continuar sem avisar", "Sinalizar e comunicar o responsável"], 1)]),
        new(GamificationGameType.Memory, "Memória: equipamentos e funções", [],
            new(null, null, [new("Capacete", "Proteção da cabeça"), new("Óculos", "Proteção dos olhos"), new("Protetor auricular", "Proteção da audição")], null)),
        new(GamificationGameType.Ordering, "Ordenação: antes de começar", [],
            new(null, ["Identificar os riscos", "Planejar a tarefa", "Usar a proteção adequada", "Executar com atenção"], null, null)),
        new(GamificationGameType.Puzzle, "Quebra-cabeça: cuidado e bem-estar", [], new("/course-covers/wellbeing.jpg", null, null, null)),
        new(GamificationGameType.SafeOrRisky, "Seguro ou arriscado: rotina na fábrica", [],
            new(null, null, null, null, Cards: [
                new("Subir na escada com um degrau quebrado só para pegar uma caixa leve", false, "Escada danificada deve ser retirada de uso, mesmo para tarefas rápidas."),
                new("Isolar e sinalizar o piso molhado antes de limpar", true, "Sinalizar evita escorregões de quem passa pelo local."),
                new("Deixar o extintor atrás das caixas porque ele atrapalha a passagem", false, "O extintor precisa estar visível e com acesso livre."),
                new("Desligar e bloquear a máquina antes da manutenção", true, "O bloqueio impede que alguém ligue o equipamento por engano."),
                new("Tirar o protetor auricular por alguns minutos no setor barulhento", false, "Mesmo pouco tempo de exposição a ruído alto causa perda auditiva.")]))
    ];
}
