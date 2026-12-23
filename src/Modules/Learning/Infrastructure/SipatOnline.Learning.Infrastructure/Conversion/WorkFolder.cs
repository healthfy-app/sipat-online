using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Learning;
using SipatOnline.Infrastructure.Tenancy;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Infrastructure.Conversion;

/// <summary>A folder for the files of one piece of work; leaving it removes the folder with everything in it.</summary>
internal sealed class WorkFolder : IDisposable
{
    private WorkFolder(string path) => Path = path;

    public string Path { get; }

    public static WorkFolder Create(string path)
    {
        Directory.CreateDirectory(path);
        return new WorkFolder(path);
    }

    public void Dispose()
    {
        try
        {
            ConversionWorkspace.DeleteFolder(Path);
        }
        catch (IOException)
        {
            // a file still held by a process that is ending: the next piece of work with this folder writes over it
        }
    }
}
