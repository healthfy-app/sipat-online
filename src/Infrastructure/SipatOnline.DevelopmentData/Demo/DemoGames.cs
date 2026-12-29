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
                new("Tirar o protetor auricular por alguns minutos no setor barulhento", false, "Mesmo pouco tempo de exposição a ruído alto causa perda auditiva.")])),
        new(GamificationGameType.Sorting, "Separa certo: o que protege o quê", [],
            new(null, null, null, null, Groups: [
                new("Cabeça e rosto", ["Capacete", "Óculos de proteção", "Protetor facial"]),
                new("Mãos", ["Luva de raspa", "Luva nitrílica", "Creme de proteção"]),
                new("Pés", ["Botina de segurança", "Bota de borracha"])])),
        new(GamificationGameType.FillGap, "Complete a frase: antes de subir", [],
            new(null, ["Acima de 2 metros é obrigatório usar o [cinto de segurança]", "Antes de subir, faça a [análise de risco] da tarefa",
                "A área embaixo precisa estar [isolada] e sinalizada", "Quem sobe precisa de [treinamento] em dia"], null, null)),
        new(GamificationGameType.WordSearch, "Caça-palavras: equipamentos", [], new(null, null, [
            new("Capacete", "Protege a cabeça de impactos"), new("Óculos", "Protege os olhos de partículas"), new("Luva", "Protege as mãos"),
            new("Botina", "Protege os pés"), new("Cinto", "Segura quem trabalha em altura")], null)),
        new(GamificationGameType.SecretWord, "Palavra secreta: prevenção", [], new(null, null, [
            new("Extintor", "Apaga o fogo no começo"), new("Bloqueio", "Impede que a máquina ligue sozinha"), new("Ergonomia", "Adapta o trabalho a quem trabalha")], null)),
        new(GamificationGameType.RiskCut, "Corta o risco: rotina na fábrica", [], new(null, null, null, null, Cards: [
            new("Operar a máquina sem a proteção", false, "A proteção existe para a mão não chegar onde machuca."),
            new("Usar a luva certa para o produto", true, "Cada produto pede uma luva."),
            new("Correr no corredor da empilhadeira", false, "O operador demora para ver e para parar."),
            new("Avisar sobre o fio desencapado", true, "Quem avisa evita o próximo acidente."),
            new("Guardar material na frente da saída", false, "A rota de fuga fica livre o tempo todo.")]))
    ];
}
