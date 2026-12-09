using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Application.UnitTests.Tenancy.Companies.Fakes;

/// <summary>A refusal, by its code and the kind of answer it gets.</summary>
internal static class Refused
{
    public static void With<T>(Result<T> result, string code, ErrorKind kind)
        where T : notnull
    {
        Assert.False(result.IsSuccess);
        Assert.Equal((code, kind), (result.Error.Code, result.Error.Kind));
    }
}
