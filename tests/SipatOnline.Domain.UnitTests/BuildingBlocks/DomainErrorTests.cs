using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Domain.UnitTests.BuildingBlocks;

public sealed class DomainErrorTests
{
    [Fact]
    public void An_error_is_a_validation_error_unless_it_says_otherwise()
    {
        Assert.Equal(ErrorKind.Validation, new DomainError("a", "b").Kind);
        Assert.Equal(ErrorKind.NotFound, new DomainError("a", "b", ErrorKind.NotFound).Kind);
    }
}
