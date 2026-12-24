namespace SipatOnline.Learning.Application.Subjects;

/// <summary>Which assuntos each game of the library is in, from the same list as the videos.</summary>
public interface IGameSubjectStore
{
    /// <summary>Every game that is in some assunto, with the ones it is in.</summary>
    Task<IReadOnlyList<GameSubjects>> ListAsync(CancellationToken cancellationToken);

    /// <summary>Puts the game in these assuntos and in no other.</summary>
    Task SetAsync(GameSubjects subjects, CancellationToken cancellationToken);
}
