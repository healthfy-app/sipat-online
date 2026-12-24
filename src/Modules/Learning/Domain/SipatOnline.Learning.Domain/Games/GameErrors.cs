using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Domain.Games;

/// <summary>The refusals of the game library, and of putting a game in a training or in the middle of a video.</summary>
public static class GameErrors
{
    public static DomainError ModuleNotFound { get; } =
        new("learning.game_module.not_found", "O módulo de jogo não foi encontrado.", ErrorKind.NotFound);

    /// <summary>Said to the operation, which sees every game; a company never hears of another one's.</summary>
    public static DomainError OfACompany(string game) =>
        new("learning.game_module.of_a_company", $"O jogo \"{game}\" é de uma empresa e só entra nos treinamentos dela.");

    /// <summary>The kind is one of the training's too: the same refusal answers for both.</summary>
    public static DomainError TypeInvalid { get; } =
        new("learning.platform_course.game_type_invalid", "O tipo de jogo informado é inválido.");

    public static DomainError SelectionInvalid { get; } = new("learning.game_module.selection_invalid", $"Escolha de 1 a {GameLimits.MaximumMarked} jogos.");

    public static DomainError PlacementInvalid { get; } =
        new("learning.game_module.placement_invalid", "Cada jogo deve ficar entre o início e o último vídeo do treinamento.");

    public static DomainError VideoNotInTraining { get; } =
        new("learning.platform_course.video_not_found", "O vídeo não está neste treinamento.", ErrorKind.NotFound);

    public static DomainError ExternalNoCheckpoints { get; } =
        new("learning.catalog.external_no_checkpoints", "Vídeo externo não recebe jogos no meio.", ErrorKind.Conflict);

    public static DomainError CheckpointInvalid { get; } =
        new("learning.game_module.checkpoint_invalid", "Cada parada deve estar entre o início e o fim do vídeo.");

    public static DomainError TitleInvalid { get; } =
        new("learning.game_module.title_invalid", $"O nome do módulo deve ter entre 1 e {GameLimits.MaximumTitleLength} caracteres.");

    public static DomainError QuestionInvalid { get; } =
        new("learning.game_module.question_invalid",
            $"Cada pergunta precisa de texto, de {GameLimits.MinimumOptions} a {GameLimits.MaximumOptions} alternativas e uma resposta correta válida.");

    public static DomainError QuestionsInvalid { get; } =
        new("learning.game_module.questions_invalid", $"Um Quiz precisa de 1 a {GameLimits.MaximumQuestions} perguntas.");

    public static DomainError ContentInvalid { get; } =
        new("learning.game_module.content_invalid",
            "Preencha o conteúdo do jogo: imagem e riscos, imagem e grade, pares, "
            + $"sequência de {GameLimits.MinimumPieces} a {GameLimits.MaximumPieces} itens ou de {GameLimits.MinimumCards} a {GameLimits.MaximumCards} cartas.");

    public static DomainError ImageSizeInvalid { get; } =
        new("game.image_size_invalid", $"Escolha uma imagem de até {SizeWords.Of(CoverImageRules.MaximumSizeBytes)}.");

    public static DomainError ImageContentInvalid { get; } = new("game.image_content_invalid", "Envie uma imagem PNG, JPEG ou WebP.");

    public static DomainError ImageNotFound { get; } = new("game.image_not_found", "A imagem do jogo não foi encontrada.", ErrorKind.NotFound);
}
