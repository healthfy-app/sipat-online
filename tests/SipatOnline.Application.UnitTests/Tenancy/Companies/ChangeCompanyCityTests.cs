using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Companies;

namespace SipatOnline.Application.UnitTests.Tenancy.Companies;

public sealed class ChangeCompanyCityTests
{
    private const int City = 3550308;

    [Theory]
    [InlineData(PlaceText.ContactLength + 1, 0)]
    [InlineData(0, PlaceText.AddressLength + 1)]
    public async Task A_contact_or_an_address_that_does_not_fit_is_told_what_does(int contact, int address)
    {
        var scene = CompanyScene.Operation();
        var command = new ChangeCompanyCityCommand(CompanyScene.CompanyId, City, new string('a', contact), new string('a', address));

        var result = await new ChangeCompanyCity(scene.Desk).HandleAsync(command, CancellationToken.None);

        Refused.With(result, "tenant.city.text_too_long", ErrorKind.Validation);
        Assert.Equal("O contato pode ter até 200 caracteres e o endereço até 300.", result.Error.Message);
        Assert.Empty(scene.Journal);
    }
}
