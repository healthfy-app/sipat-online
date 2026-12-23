using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Domain.UnitTests.Tenants;

public sealed class CnpjTests
{
    [Theory]
    [InlineData("11.222.333/0001-81", "11222333000181")]
    [InlineData("15556212000127", "15556212000127")]
    [InlineData("12.abc.345/01de-35", "12ABC34501DE35")]
    public void It_is_kept_without_its_punctuation(string typed, string kept) => Assert.Equal(kept, Cnpj.Normalize(typed));

    [Theory]
    [InlineData(null)]
    [InlineData("11.222.333/0001-82")]
    [InlineData("11111111111111")]
    [InlineData("1122233300018")]
    [InlineData("12ABC34501DEAB")]
    public void One_that_does_not_add_up_is_refused(string? typed) => Assert.Null(Cnpj.Normalize(typed));
}
