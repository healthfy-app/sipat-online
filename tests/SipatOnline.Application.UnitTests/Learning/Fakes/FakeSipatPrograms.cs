using SipatOnline.Learning.Application.SipatPrograms;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>The ready programs in memory; every change goes to the journal.</summary>
internal sealed class FakeSipatPrograms(List<string> journal) : ISipatProgramStore
{
    public Dictionary<Guid, SipatProgram> Kept { get; } = [];

    public Task<IReadOnlyList<SipatProgram>> ListAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<SipatProgram>>([.. Kept.Values]);

    public Task<SipatProgram?> FindAsync(Guid programId, CancellationToken cancellationToken) => Task.FromResult(Kept.GetValueOrDefault(programId));

    public Task AddAsync(SipatProgram program, CancellationToken cancellationToken)
    {
        journal.Add("program:add");
        Kept.Add(program.Id, program);
        return Task.CompletedTask;
    }

    public Task<bool> UpdateAsync(SipatProgram program, CancellationToken cancellationToken)
    {
        journal.Add("program:update");
        Kept[program.Id] = program;
        return Task.FromResult(true);
    }

    public Task<bool> DeleteAsync(Guid programId, CancellationToken cancellationToken)
    {
        journal.Add("program:delete");
        return Task.FromResult(Kept.Remove(programId));
    }
}
