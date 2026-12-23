using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.SipatPrograms;

/// <summary>The ready programs of the operation: days with their videos and games, to be given to a company whole.</summary>
public interface ISipatProgramStore
{
    /// <summary>Every program, by name.</summary>
    Task<IReadOnlyList<SipatProgram>> ListAsync(CancellationToken cancellationToken);

    Task<SipatProgram?> FindAsync(Guid programId, CancellationToken cancellationToken);

    Task AddAsync(SipatProgram program, CancellationToken cancellationToken);

    /// <summary>False when there is no such program.</summary>
    Task<bool> UpdateAsync(SipatProgram program, CancellationToken cancellationToken);

    /// <summary>False when there is no such program.</summary>
    Task<bool> DeleteAsync(Guid programId, CancellationToken cancellationToken);
}
