using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Letters;
using SipatOnline.Tenancy.Domain.Letters;

namespace SipatOnline.Application.UnitTests.Tenancy.Letters;

/// <summary>A letter goes to a company the platform knows, by the name it has there: the screen only says which one.</summary>
public sealed class SendCompanyLetterTests
{
    private static readonly Guid Client = Guid.CreateVersion7();
    private static readonly Guid Market = Guid.CreateVersion7();

    private readonly CompanyScene scene = CompanyScene.OperationWithoutCompanies();
    private readonly FakeSiteMailOutbox mails;
    private readonly FakeCompanyLetterStore letters;

    public SendCompanyLetterTests()
    {
        mails = new FakeSiteMailOutbox(scene.Journal, scene.Clock);
        letters = new FakeCompanyLetterStore(scene.Journal, new Dictionary<Guid, LetterCompany>
        {
            [Client] = new("Aurora", true),
            [Market] = new("Metalúrgica Alfa", false),
        });
    }

    [Fact]
    public async Task The_name_and_whether_it_is_a_client_come_from_the_platform()
    {
        Assert.True((await Send(Client)).IsSuccess);
        Assert.True((await Send(Market)).IsSuccess);

        Assert.Equal([("Aurora", true), ("Metalúrgica Alfa", false)], letters.Kept.Select(letter => (letter.CompanyName, letter.IsClient)));
        Assert.Equal(["begin", "letter", "mail:CompanyLetter", "commit"], scene.Journal[..4]);
    }

    [Fact]
    public async Task A_company_that_is_not_there_gets_no_letter()
    {
        Refused.With(await Send(Guid.CreateVersion7()), "letter.company.not_found", ErrorKind.NotFound);
        Assert.Empty(scene.Journal);
    }

    private Task<Result<LastLetter>> Send(Guid company) =>
        new SendCompanyLetter(scene.Actor, scene.TenantContext, letters, new CompanyLetterOutbox(letters, mails, new JoiningUnitOfWork(scene.Journal)), new FakeMailPost(), scene.Clock)
            .HandleAsync(new SendCompanyLetterCommand(new CompanyLetterDraft(company, "email", "contato@empresa.com.br", "Assunto", "Mensagem", null)), CancellationToken.None);
}
